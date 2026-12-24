using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Plays the scene's tutorials, one at a time: <see cref="TutorialSequence"/> (spotlight with a bubble) and
    /// <see cref="TutorialPanel"/> (large explanation panel). Lives on the TutorialCanvas prefab.
    /// Keeps the 'seen' ids in memory only: save them from <see cref="SeenChanged"/> and restore them with
    /// <see cref="SetSeen"/> (same pattern as <see cref="AudioManager"/> volumes).
    /// </summary>
    [DisallowMultipleComponent]
    public class TutorialManager : MonoBehaviour
    {
        [Tooltip("Dim layer with the hole, stretched over the tutorial canvas.")]
        [SerializeField] private SpotlightMask spotlightMask;

        [Tooltip("Bubble of the spotlight tutorials. Must be a sibling of the mask (same parent).")]
        [SerializeField] private TutorialPopup bubble;

        [Tooltip("Large panel of the TutorialPanel components.")]
        [SerializeField] private TutorialPopup panel;

        [Tooltip("Distance between the hole and the bubble, in canvas units.")]
        [SerializeField, Min(0f)] private float bubbleSpacing = 16f;

        [Tooltip("Minimum distance between the bubble and the screen edges, in canvas units.")]
        [SerializeField, Min(0f)] private float screenMargin = 24f;

        [Tooltip("Fade-in duration of the bubble once the hole has reached its target, in unscaled seconds. " +
                 "The bubble stays hidden while the hole moves.")]
        [SerializeField, Min(0f)] private float bubbleFadeDuration = 0.15f;

        [Tooltip("Shows a Skip button on the bubble. Skipping marks the tutorial as seen.")]
        [SerializeField] private bool allowSkip = true;

        [Tooltip("Plays each step's voice line automatically instead of waiting for the speaker button.")]
        [SerializeField] private bool autoPlayVoice;

        [Tooltip("Holds every tutorial until SetSeen is called, so an async save (Firebase, server) is restored " +
                 "before a 'first time' tutorial decides to play.")]
        [SerializeField] private bool waitForSeenRestore;

        [Tooltip("Camera projecting world targets. Empty = Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Tooltip("Optional animated tapping hand, shown on the target of the steps that ask for it. " +
                 "Must be a sibling of the mask (same parent); its pivot is the fingertip.")]
        [SerializeField] private RectTransform hand;

        private struct PendingTutorial
        {
            public TutorialSequence Sequence;
            public TutorialPanel Panel;
            public bool Force;
        }

        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly List<PendingTutorial> _queue = new List<PendingTutorial>();
        private bool _isPlaying;
        private string _currentId;
        private MonoBehaviour _owner;
        private CanvasHelper _ownerScreen;
        private TutorialSequence _sequence;
        private TutorialPanel _panel;
        private int _stepIndex;
        private VoiceLineSO _currentVoice;
        private int _voicePlayId = -1;
        private float _bubbleAlpha;
        private Button _listenedButton;
        private bool _seenRestored;
        private TutorialAdvance _tapAdvance;  // TapTarget/TapAnywhere when the step waits for a polled tap, else NextButton
        private bool _tapPressed;             // a valid press (on the target / outside the UI) started during this step
        private bool _pointerDown;            // pointer state seen at the previous poll
        private bool _waitsForTarget;         // TapTarget step, whether its tap is polled or listened to on a Button
        private CanvasHelper _targetScreen;   // screen or popup holding the target, or null
        private bool _targetScreenSeen;       // that screen was shown during this step: it may also open later

        /// <summary>Raised when a tutorial starts, with its id.</summary>
        public event Action<string> TutorialStarted;
        /// <summary>Raised when a spotlight step is shown, with the tutorial id and the step index.</summary>
        public event Action<string, int> StepChanged;
        /// <summary>Raised when a tutorial ends, with its id and whether it was skipped.</summary>
        public event Action<string, bool> TutorialCompleted;
        /// <summary>Raised when the 'seen' list changes (tutorial completed or skipped, reset). Save <see cref="Seen"/> here.</summary>
        public event Action SeenChanged;

        /// <summary>Ids of the tutorials already seen.</summary>
        public IReadOnlyCollection<string> Seen => _seen;

        /// <summary>True while a tutorial is displayed.</summary>
        public bool IsPlaying => _isPlaying;

        private void Awake()
        {
            ServiceLocator.AddService<TutorialManager>(gameObject, true);

            spotlightMask.WorldCamera = worldCamera;
            spotlightMask.HoleClicked += OnHoleClicked;
            bubble.NextClicked += Next;
            bubble.SkipClicked += Skip;
            bubble.CloseClicked += Skip;
            bubble.VoiceClicked += PlayVoice;
            panel.NextClicked += Close;
            panel.SkipClicked += Close;
            panel.CloseClicked += Close;
            panel.VoiceClicked += PlayVoice;

            HideAll();
            MUPLogger.Info("TutorialManager initialized.", this);
        }

        private void OnDestroy()
        {
            ReleaseTargetButton();
            ServiceLocator.RemoveService<TutorialManager>(this);
        }

        private void LateUpdate()
        {
            if (!_isPlaying)
            {
                TryStartNext();
                return;
            }

            // The screen owning the tutorial was closed (disabled, or hidden through its CanvasHelper) or destroyed:
            // stop without marking it as seen.
            if (!TutorialScreen.IsShown(_owner, _ownerScreen))
            {
                Interrupt();
                return;
            }

            // The target to tap was hidden or destroyed (object collected, popup closed): nothing left to tap.
            if (_waitsForTarget && IsTargetGone())
            {
                MUPLogger.Info($"TutorialManager: '{_currentId}' step {_stepIndex} advances, its target is gone.", this);
                Next();
                return;
            }

            if (_sequence != null)
            {
                float deltaTime = Time.unscaledDeltaTime;
                spotlightMask.Tick(deltaTime);
                PlaceBubble();
                FadeInBubble(deltaTime);
                PlaceHand();
                PollTap();
            }
        }

        private bool IsTargetGone()
        {
            if (!IsShown(_sequence.Steps[_stepIndex].Target)) return true;
            if (_targetScreen == null) return false;
            if (!_targetScreen.IsVisible) return _targetScreenSeen;

            _targetScreenSeen = true;
            return false;
        }

        // LateUpdate runs after the EventSystem: the tap has already reached the target (UI Button, world object)
        // or the game before the next step's mask appears.
        private void PollTap()
        {
            if (!ReadPointer(out bool down, out bool pressedThisFrame, out bool releasedThisFrame, out Vector2 position)) return;

            // Down/up transitions seen from frame to frame work whatever the input update mode (dynamic, fixed,
            // manual); the "this frame" flags also catch a tap shorter than a frame.
            bool pressed = (down && !_pointerDown) || pressedThisFrame;
            bool released = (!down && _pointerDown) || releasedThisFrame;
            _pointerDown = down;
            if (_tapAdvance == TutorialAdvance.NextButton) return;

            // Judged where the press lands (where the player aimed, before a following camera moves the hole), but
            // advanced on release so the target still receives its click. Only a tap started during this step
            // counts: the release of the click that showed it must not skip it.
            if (pressed)
            {
                _tapPressed = _tapAdvance == TutorialAdvance.TapTarget
                    ? spotlightMask.ContainsScreenPoint(position, GetUICamera())
                    : !UIPointer.IsOverUI(position);
            }
            if (!released || !_tapPressed) return;
            _tapPressed = false;
            Next();
        }

        private static bool ReadPointer(out bool down, out bool pressedThisFrame, out bool releasedThisFrame, out Vector2 position)
        {
#if MUP_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            // Pointer covers mouse, touch and pen.
            UnityEngine.InputSystem.Pointer pointer = UnityEngine.InputSystem.Pointer.current;
            down = pointer != null && pointer.press.isPressed;
            pressedThisFrame = pointer != null && pointer.press.wasPressedThisFrame;
            releasedThisFrame = pointer != null && pointer.press.wasReleasedThisFrame;
            position = pointer != null ? pointer.position.ReadValue() : default;
            return pointer != null;
#elif ENABLE_LEGACY_INPUT_MANAGER
            // Touches are simulated as mouse button 0 by default.
            down = Input.GetMouseButton(0);
            pressedThisFrame = Input.GetMouseButtonDown(0);
            releasedThisFrame = Input.GetMouseButtonUp(0);
            position = Input.mousePosition;
            return true;
#else
            down = pressedThisFrame = releasedThisFrame = false;
            position = default;
            return false;
#endif
        }

        private Camera GetUICamera()
        {
            Canvas root = spotlightMask.canvas != null ? spotlightMask.canvas.rootCanvas : null;
            return root == null || root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        // Fingertip on the hole's center (plus the step offset), shown once the hole has reached its target.
        private void PlaceHand()
        {
            if (hand == null) return;

            TutorialStep step = _sequence.Steps[_stepIndex];
            bool show = step.ShowHand && !spotlightMask.IsMoving;
            if (hand.gameObject.activeSelf != show) hand.gameObject.SetActive(show);
            if (!show) return;

            var parent = hand.parent as RectTransform;
            if (parent == null) return;

            Vector2 center = spotlightMask.HasHole ? MaskRectToParent(spotlightMask.TargetHole, parent).center : parent.rect.center;
            hand.localPosition = center + step.HandOffset;
        }

        // Hidden while the hole travels, then faded in at its final place: the bubble never slides.
        private void FadeInBubble(float deltaTime)
        {
            if (spotlightMask.IsMoving || _bubbleAlpha >= 1f) return;
            _bubbleAlpha = bubbleFadeDuration > 0f ? Mathf.MoveTowards(_bubbleAlpha, 1f, deltaTime / bubbleFadeDuration) : 1f;
            bubble.SetAlpha(_bubbleAlpha);
        }

        /// <summary>True if the tutorial with this id was completed or skipped.</summary>
        public bool HasSeen(string id) => _seen.Contains(id);

        /// <summary>Replaces the 'seen' list with saved ids (does not raise <see cref="SeenChanged"/>) and releases held tutorials.</summary>
        public void SetSeen(IEnumerable<string> ids)
        {
            _seen.Clear();
            if (ids != null) _seen.UnionWith(ids);
            _seenRestored = true;
            MUPLogger.Info($"TutorialManager: {_seen.Count} seen tutorial(s) restored.", this);
        }

        /// <summary>Forgets every seen tutorial and raises <see cref="SeenChanged"/>.</summary>
        public void ResetSeen()
        {
            _seen.Clear();
            MUPLogger.Info("TutorialManager: seen tutorials reset.", this);
            SeenChanged?.Invoke();
        }

        /// <summary>Queues a spotlight tutorial. Without <paramref name="force"/>, it is dropped if already seen.</summary>
        public void Play(TutorialSequence sequence, bool force = false)
        {
            if (sequence == null || sequence == _sequence || _queue.Exists(p => p.Sequence == sequence)) return;
            _queue.Add(new PendingTutorial { Sequence = sequence, Force = force });
        }

        /// <summary>Queues a panel. Without <paramref name="force"/>, it is dropped if already seen.</summary>
        public void Play(TutorialPanel tutorialPanel, bool force = false)
        {
            if (tutorialPanel == null || tutorialPanel == _panel || _queue.Exists(p => p.Panel == tutorialPanel)) return;
            _queue.Add(new PendingTutorial { Panel = tutorialPanel, Force = force });
        }

        /// <summary>Shows the next spotlight step, or ends the tutorial after the last one. Closes a panel.</summary>
        public void Next()
        {
            if (!_isPlaying) return;
            if (_sequence != null) ShowStep(_stepIndex + 1, false);
            else Complete(false);
        }

        /// <summary>Ends the current tutorial and marks it as seen.</summary>
        public void Skip()
        {
            if (_isPlaying) Complete(true);
        }

        /// <summary>Closes the current tutorial and marks it as seen (not counted as skipped).</summary>
        public void Close()
        {
            if (_isPlaying) Complete(false);
        }

        /// <summary>Plays the voice line of the current step or panel.</summary>
        public void PlayVoice()
        {
            var voiceManager = ServiceLocator.GetService<VoiceManager>();
            if (_currentVoice == null || voiceManager == null) return;
            voiceManager.Play(_currentVoice);
            _voicePlayId = voiceManager.PlayId;
        }

        private void TryStartNext()
        {
            if (waitForSeenRestore && !_seenRestored) return;

            while (_queue.Count > 0)
            {
                PendingTutorial pending = _queue[0];
                _queue.RemoveAt(0);

                // Requested by a screen closed since, or already seen when its turn comes.
                if (pending.Sequence != null)
                {
                    if (!IsOwnerShown(pending.Sequence) || (!pending.Force && HasSeen(pending.Sequence.Id))) continue;
                    StartSequence(pending.Sequence);
                    return;
                }
                if (pending.Panel != null)
                {
                    if (!IsOwnerShown(pending.Panel) || (!pending.Force && HasSeen(pending.Panel.Id))) continue;
                    StartPanel(pending.Panel);
                    return;
                }
            }
        }

        private void StartSequence(TutorialSequence sequence)
        {
            BeginTutorial(sequence, sequence.Id);
            _sequence = sequence;
            MUPLogger.Info($"TutorialManager: start spotlight '{sequence.Id}' ({sequence.Steps.Count} steps).", sequence);
            TutorialStarted?.Invoke(sequence.Id);
            if (_sequence != sequence) return; // ended by a TutorialStarted listener

            spotlightMask.gameObject.SetActive(true);
            ShowStep(0, true);
        }

        private void ShowStep(int index, bool first)
        {
            StopVoice();
            ReleaseTargetButton();

            // Skip the steps whose target is hidden (feature not unlocked, other platform...).
            IReadOnlyList<TutorialStep> steps = _sequence.Steps;
            while (index < steps.Count && !IsPlayable(steps[index]))
            {
                MUPLogger.Warning($"TutorialManager: '{_sequence.Id}' step {index} skipped, target '{steps[index].Target.name}' is inactive.", _sequence);
                index++;
            }
            if (index >= steps.Count)
            {
                Complete(false);
                return;
            }

            _stepIndex = index;
            TutorialStep step = steps[index];

            if (step.Target != null) spotlightMask.SetTarget(step.Target, step.Padding, first);
            else spotlightMask.ClearTarget();
            spotlightMask.Dim = step.DimScreen;

            TutorialAdvance advance = step.AdvanceOn;
            if (advance == TutorialAdvance.TapTarget && step.Target == null)
            {
                MUPLogger.Warning($"TutorialManager: '{_sequence.Id}' step {index} waits for a tap on its target but has none, Next is used instead.", _sequence);
                advance = TutorialAdvance.NextButton;
            }
            if (advance == TutorialAdvance.TapAnywhere && step.DimScreen)
            {
                MUPLogger.Warning($"TutorialManager: '{_sequence.Id}' step {index} waits for a tap anywhere but its dim layer blocks every tap, Next is used instead. Untick Dim Screen.", _sequence);
                advance = TutorialAdvance.NextButton;
            }

            _waitsForTarget = advance == TutorialAdvance.TapTarget;
            _targetScreen = _waitsForTarget ? TutorialScreen.Of(step.Target) : null;
            _targetScreenSeen = _targetScreen != null && _targetScreen.IsVisible;
            // TapTarget: a target Button is listened to, any other target (world object, plain UI) is polled.
            spotlightMask.PassThroughHole = _waitsForTarget;
            bool listensButton = _waitsForTarget && ListenTargetButton(step.Target);
            _tapAdvance = listensButton ? TutorialAdvance.NextButton : advance;
            _tapPressed = false;
            // A finger still down from the previous step is not a new press.
            _pointerDown = ReadPointer(out bool down, out _, out _, out _) && down;

            _currentVoice = step.Voice;
            bubble.SetTexts(null, Localize(step.Text, step.LocalizationTerm));
            bubble.SetButtons(advance == TutorialAdvance.NextButton, allowSkip, false, CanPlayVoice());
            SetStepCounter(steps, index);
            bubble.Show();
            _bubbleAlpha = 0f;
            bubble.SetAlpha(0f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(bubble.RectTransform);
            PlaceBubble();
            PlaceHand();
            if (autoPlayVoice) PlayVoice();

            MUPLogger.Info($"TutorialManager: '{_sequence.Id}' step {index + 1}/{steps.Count}.", _sequence);
            StepChanged?.Invoke(_sequence.Id, index);
        }

        // A step whose target is hidden is skipped (feature not unlocked, other platform...).
        private static bool IsPlayable(TutorialStep step) => step.Target == null || IsShown(step.Target);

        private static bool IsShown(Transform target) => target != null && target.gameObject.activeInHierarchy;

        // "2/5" over the steps that will actually play, so a skipped step does not leave a gap.
        private void SetStepCounter(IReadOnlyList<TutorialStep> steps, int index)
        {
            int total = 0;
            int current = 0;
            for (int i = 0; i < steps.Count; i++)
            {
                if (!IsPlayable(steps[i])) continue;
                total++;
                if (i <= index) current++;
            }
            bubble.SetStepCounter(current, total);
        }

        private void StartPanel(TutorialPanel tutorialPanel)
        {
            BeginTutorial(tutorialPanel, tutorialPanel.Id);
            _panel = tutorialPanel;
            MUPLogger.Info($"TutorialManager: show panel '{tutorialPanel.Id}'.", tutorialPanel);
            TutorialStarted?.Invoke(tutorialPanel.Id);
            if (_panel != tutorialPanel) return; // ended by a TutorialStarted listener

            spotlightMask.ClearTarget();
            spotlightMask.Dim = true;
            spotlightMask.gameObject.SetActive(true);

            _currentVoice = tutorialPanel.Voice;
            panel.SetTexts(Localize(tutorialPanel.Title, tutorialPanel.TitleTerm), Localize(tutorialPanel.Text, tutorialPanel.TextTerm));
            panel.SetButtons(false, false, true, CanPlayVoice());
            panel.SetStepCounter(0, 0);
            panel.Show();
            panel.SetMedia(tutorialPanel.Image, tutorialPanel.Video, tutorialPanel.VideoUrl);
            if (autoPlayVoice) PlayVoice();
        }

        private void BeginTutorial(MonoBehaviour owner, string id)
        {
            _isPlaying = true;
            _owner = owner;
            _ownerScreen = TutorialScreen.Of(owner);
            _currentId = id;
        }

        // Requested by a screen closed since (disabled, or hidden through its CanvasHelper): dropped.
        private static bool IsOwnerShown(MonoBehaviour owner) => TutorialScreen.IsShown(owner, TutorialScreen.Of(owner));

        private void Complete(bool skipped)
        {
            string id = _currentId;
            MUPLogger.Info($"TutorialManager: '{id}' {(skipped ? "skipped" : "completed")}.", this);
            EndCurrent();

            if (_seen.Add(id)) SeenChanged?.Invoke();
            TutorialCompleted?.Invoke(id, skipped);
        }

        private void Interrupt()
        {
            MUPLogger.Info($"TutorialManager: '{_currentId}' interrupted, its screen was closed. Not marked as seen.", this);
            EndCurrent();
        }

        private void EndCurrent()
        {
            StopVoice();
            ReleaseTargetButton();
            _isPlaying = false;
            _owner = null;
            _ownerScreen = null;
            _currentId = null;
            _sequence = null;
            _panel = null;
            _currentVoice = null;
            _tapAdvance = TutorialAdvance.NextButton;
            _tapPressed = false;
            _waitsForTarget = false;
            _targetScreen = null;
            HideAll();
        }

        private void HideAll()
        {
            spotlightMask.ClearTarget();
            spotlightMask.gameObject.SetActive(false);
            bubble.Hide();
            panel.Hide();
            if (hand != null) hand.gameObject.SetActive(false);
        }

        // Bubble next to the hole's destination (not the animated hole, so the side never flips mid-move),
        // in the bubble parent's space (the mask may be offset or scaled differently).
        private void PlaceBubble()
        {
            var parent = bubble.RectTransform.parent as RectTransform;
            if (parent == null) return;

            Rect bounds = parent.rect;
            bounds.xMin += screenMargin;
            bounds.xMax -= screenMargin;
            bounds.yMin += screenMargin;
            bounds.yMax -= screenMargin;

            Vector2 size = bubble.RectTransform.rect.size;
            Vector2 center = bounds.center;
            if (spotlightMask.HasHole)
            {
                Rect hole = MaskRectToParent(spotlightMask.TargetHole, parent);
                center = TutorialLayout.ComputeBubbleCenter(hole, size, bounds, bubbleSpacing, _sequence.Steps[_stepIndex].BubbleSide);
            }

            Vector2 pivotOffset = (bubble.RectTransform.pivot - new Vector2(0.5f, 0.5f)) * size;
            bubble.RectTransform.localPosition = center + pivotOffset;
        }

        private Rect MaskRectToParent(Rect rect, RectTransform parent)
        {
            Transform mask = spotlightMask.rectTransform;
            Vector2 min = parent.InverseTransformPoint(mask.TransformPoint(rect.min));
            Vector2 max = parent.InverseTransformPoint(mask.TransformPoint(rect.max));
            return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
        }

        private void OnHoleClicked()
        {
            if (_sequence != null) Next();
        }

        // A UI Button target advances on its own onClick (only a real click counts, not one on a disabled button).
        private bool ListenTargetButton(Transform target)
        {
            Button button = target.GetComponent<Button>();
            if (button == null) return false;

            _listenedButton = button;
            _listenedButton.onClick.AddListener(Next);
            return true;
        }

        private void ReleaseTargetButton()
        {
            if (_listenedButton != null) _listenedButton.onClick.RemoveListener(Next);
            _listenedButton = null;
        }

        private bool CanPlayVoice() => _currentVoice != null && ServiceLocator.GetService<VoiceManager>() != null;

        // Stops only a voice started by the tutorial, never one played by the game since.
        private void StopVoice()
        {
            if (_voicePlayId < 0) return;
            var voiceManager = ServiceLocator.GetService<VoiceManager>();
            if (voiceManager != null && voiceManager.PlayId == _voicePlayId) voiceManager.Stop();
            _voicePlayId = -1;
        }

        private static string Localize(string text, string term)
        {
            string translation = ToolkitLocalization.Translate(term);
            return string.IsNullOrEmpty(translation) ? text : translation;
        }
    }
}

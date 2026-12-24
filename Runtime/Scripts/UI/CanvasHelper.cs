using System;
using UnityEngine;

namespace MyUnityPackage.Toolkit
{
    /// <summary>
    /// Shows/hides a Canvas without deactivating its GameObject, keeping <see cref="Canvas.enabled"/>
    /// and the sibling <see cref="CanvasGroup"/>'s interactivity/raycast state in sync.
    /// With an <see cref="ICanvasTransition"/> on the same GameObject, the show and hide are animated.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    [RequireComponent(typeof(CanvasGroup))]
    public class CanvasHelper : MonoBehaviour
    {
        [Tooltip("Applied explicitly on Awake so Canvas/CanvasGroup start in sync, regardless of the values authored in the Inspector.")]
        [SerializeField] private bool hideOnStart = true;
        private Canvas canvas;
        private CanvasGroup canvasGroup;
        private ICanvasTransition transition;
        private bool transitionFetched;
        // Hide requested, canvas still enabled until the transition ends.
        private bool isHiding;
        // A Show/Hide came before Awake (from another script's Awake): it wins over hideOnStart.
        private bool stateRequested;

        /// <summary>The managed <see cref="Canvas"/> component.</summary>
        public Canvas Canvas
        {
            get
            {
                if (canvas == null) canvas = GetComponent<Canvas>();
                return canvas;
            }
        }
        /// <summary>The managed <see cref="CanvasGroup"/> component.</summary>
        public CanvasGroup CanvasGroup
        {
            get
            {
                if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
                return canvasGroup;
            }
        }
        /// <summary>
        /// Whether the canvas is currently shown (enabled, interactable, and raycastable).
        /// False as soon as a hide is requested, even while its transition is still playing.
        /// </summary>
        public bool IsVisible => Canvas.enabled && !isHiding;

        private ICanvasTransition Transition
        {
            get
            {
                if (transitionFetched) return transition;
                transitionFetched = true;
                transition = GetComponent<ICanvasTransition>();
                return transition;
            }
        }

        /// <summary>Raised when the canvas goes from hidden to shown.</summary>
        public event Action Shown;
        /// <summary>Raised when the canvas goes from shown to hidden.</summary>
        public event Action Hidden;

        private void Awake()
        {
            if (stateRequested) return;

            // Apply explicitly (not just when hideOnStart is true) so Canvas.enabled and CanvasGroup
            // never start out of sync with each other, even if left inconsistent in the Inspector/prefab.
            Show(!hideOnStart, instant: true);
        }

        /// <summary>Shows the canvas: enables it and makes it interactable/raycastable.</summary>
        public void Show()
        {
            Show(true);
        }

        /// <summary>Hides the canvas: disables it and makes it non-interactable/non-raycastable.</summary>
        public void Hide()
        {
            Show(false);
        }

        private void Show(bool pShow, bool instant = false)
        {
            MUPLogger.Info($"CanvasHelper: {(pShow ? "show" : "hide")} '{name}'.", this);

            if (!stateRequested)
            {
                stateRequested = true;
                // The canvas may be authored enabled: a Show starts from hidden, so it is played and announced.
                if (pShow && !instant) Apply(false, false, true);
                else instant = true;
            }

            bool changed = IsVisible != pShow;
            Apply(pShow, changed, instant);

            // Only real transitions are announced: a second Show() on a shown canvas raises nothing.
            if (!changed) return;
            if (pShow) Shown?.Invoke();
            else Hidden?.Invoke();
        }

        private void Apply(bool pShow, bool changed, bool instant)
        {
            CanvasGroup.interactable = pShow;
            CanvasGroup.blocksRaycasts = pShow;

            if (Transition == null || instant)
            {
                isHiding = false;
                Canvas.enabled = pShow;
                Transition?.SetImmediate(pShow);
            }
            else if (changed)
            {
                isHiding = !pShow;
                if (pShow)
                {
                    Canvas.enabled = true;
                    Transition.PlayShow();
                }
                else
                {
                    Transition.PlayHide(OnHideTransitionEnded);
                }
            }
        }

        private void OnHideTransitionEnded()
        {
            if (!isHiding) return;
            isHiding = false;
            Canvas.enabled = false;
        }
    }
}

using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    /// <summary>Plays tutorials on the real TutorialCanvas prefab, one LateUpdate at a time.</summary>
    public class TutorialManagerTests
    {
        private const string TutorialCanvasGuid = "fe65bbc34ca6416469c07aa46d9b5364";

        private GameObject _canvas;
        private GameObject _owner;
        private GameObject _target;
        private TutorialManager _manager;
        private SpotlightMask _mask;

        [SetUp]
        public void SetUp()
        {
            _canvas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(TutorialCanvasGuid)));
            _manager = _canvas.GetComponentInChildren<TutorialManager>(true);
            _mask = _canvas.GetComponentInChildren<SpotlightMask>(true);
            UnityMessage.Send(_manager, "Awake");

            _owner = new GameObject("owner");
            _target = new GameObject("target", typeof(RectTransform));
            _target.transform.SetParent(_canvas.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.RemoveService<TutorialManager>(_manager);
            Object.DestroyImmediate(_canvas);
            Object.DestroyImmediate(_owner);
        }

        [Test]
        public void SkipFromTutorialStarted_Panel_ShowsNothing()
        {
            _manager.TutorialStarted += _ => _manager.Skip();
            _manager.Play(_owner.AddComponent<TutorialPanel>());
            Tick();

            Assert.IsFalse(_manager.IsPlaying);
            AssertNothingShown();
        }

        [Test]
        public void SkipFromTutorialStarted_Sequence_ShowsNothing()
        {
            _manager.TutorialStarted += _ => _manager.Skip();
            _manager.Play(CreateSequence(TutorialAdvance.NextButton));

            Assert.DoesNotThrow(Tick);
            Assert.IsFalse(_manager.IsPlaying);
            AssertNothingShown();
        }

        [Test]
        public void TapTarget_TargetHiddenDuringTheStep_Advances()
        {
            _manager.Play(CreateSequence(TutorialAdvance.TapTarget));
            Tick();
            Assert.IsTrue(_manager.IsPlaying);

            _target.SetActive(false);
            Tick();
            Assert.IsFalse(_manager.IsPlaying);
        }

        [Test]
        public void TapTarget_ScreenOfTheTargetClosed_Advances()
        {
            CanvasHelper popup = CreatePopupAroundTarget();
            popup.Show();
            _manager.Play(CreateSequence(TutorialAdvance.TapTarget));
            Tick();
            Tick();
            Assert.IsTrue(_manager.IsPlaying);

            popup.Hide();
            Tick();
            Assert.IsFalse(_manager.IsPlaying);
        }

        [Test]
        public void TapTarget_ScreenOfTheTargetNotOpenYet_Waits()
        {
            CanvasHelper popup = CreatePopupAroundTarget();
            popup.Hide();
            _manager.Play(CreateSequence(TutorialAdvance.TapTarget));
            Tick();
            Tick();
            Assert.IsTrue(_manager.IsPlaying);

            popup.Show();
            Tick();
            popup.Hide();
            Tick();
            Assert.IsFalse(_manager.IsPlaying);
        }

        [Test]
        public void NextButton_TargetHiddenDuringTheStep_Waits()
        {
            _manager.Play(CreateSequence(TutorialAdvance.NextButton));
            Tick();
            _target.SetActive(false);
            Tick();

            Assert.IsTrue(_manager.IsPlaying);
        }

        [Test]
        public void TapAnywhere_OnADimmedStep_FallsBackToNext()
        {
            _manager.Play(CreateSequence(TutorialAdvance.TapAnywhere));
            Tick();

            Assert.IsTrue(FindButton("Next").activeInHierarchy);
        }

        private void Tick() => UnityMessage.Send(_manager, "LateUpdate");

        private void AssertNothingShown()
        {
            Assert.IsFalse(_mask.gameObject.activeSelf);
            foreach (TutorialPopup popup in _canvas.GetComponentsInChildren<TutorialPopup>(true))
                Assert.IsFalse(popup.gameObject.activeSelf, popup.name);
        }

        private CanvasHelper CreatePopupAroundTarget()
        {
            var popup = new GameObject("popup", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasHelper));
            popup.transform.SetParent(_canvas.transform, false);
            _target.transform.SetParent(popup.transform, false);
            return popup.GetComponent<CanvasHelper>();
        }

        // One step on _target, dimmed (default).
        private TutorialSequence CreateSequence(TutorialAdvance advance)
        {
            TutorialSequence sequence = _owner.AddComponent<TutorialSequence>();
            var serialized = new SerializedObject(sequence);
            SerializedProperty steps = serialized.FindProperty("steps");
            steps.arraySize = 1;
            SerializedProperty step = steps.GetArrayElementAtIndex(0);
            step.FindPropertyRelative("target").objectReferenceValue = _target.transform;
            step.FindPropertyRelative("advanceOn").intValue = (int)advance;
            step.FindPropertyRelative("dimScreen").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return sequence;
        }

        private GameObject FindButton(string field)
        {
            var bubble = (TutorialPopup)new SerializedObject(_manager).FindProperty("bubble").objectReferenceValue;
            var button = (Component)new SerializedObject(bubble).FindProperty(field.ToLowerInvariant() + "Button").objectReferenceValue;
            return button.gameObject;
        }
    }
}

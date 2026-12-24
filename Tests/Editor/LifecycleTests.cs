using NUnit.Framework;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    /// <summary>Calls received before Awake, and app pauses. Unity messages are called by reflection: they do not run in EditMode.</summary>
    public class LifecycleTests
    {
        private GameObject _root;
        private bool _listenerPause;

        [SetUp]
        public void SetUp()
        {
            _listenerPause = AudioListener.pause;
            AudioListener.pause = false;
        }

        [TearDown]
        public void TearDown()
        {
            AudioListener.pause = _listenerPause;
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void CanvasHelper_ShowBeforeAwake_StaysShown()
        {
            CanvasHelper helper = CreateHelper(canvasEnabled: false);
            helper.Show();
            UnityMessage.Send(helper, "Awake");

            Assert.IsTrue(helper.IsVisible);
            Assert.IsTrue(helper.CanvasGroup.blocksRaycasts);
        }

        [Test]
        public void CanvasHelper_ShowBeforeAwake_OnAnEnabledCanvas_RaisesShownAndDrivesTheTransition()
        {
            CanvasHelper helper = CreateHelper(canvasEnabled: true);
            var transition = _root.AddComponent<FakeTransition>();
            int shown = 0;
            int hidden = 0;
            helper.Shown += () => shown++;
            helper.Hidden += () => hidden++;
            helper.Show();
            UnityMessage.Send(helper, "Awake");

            Assert.IsTrue(helper.IsVisible);
            Assert.IsTrue(transition.isShown);
            Assert.AreEqual(1, shown);
            Assert.AreEqual(0, hidden);
        }

        [Test]
        public void CanvasHelper_HideBeforeAwake_IsNotAnimated()
        {
            CanvasHelper helper = CreateHelper(canvasEnabled: true);
            _root.AddComponent<FakeTransition>();
            helper.Hide();

            Assert.IsFalse(helper.Canvas.enabled);
        }

        [Test]
        public void CanvasHelper_AwakeWithoutRequest_AppliesHideOnStart()
        {
            CanvasHelper helper = CreateHelper(canvasEnabled: true);
            UnityMessage.Send(helper, "Awake");

            Assert.IsFalse(helper.IsVisible);
            Assert.IsFalse(helper.CanvasGroup.blocksRaycasts);
        }

        [Test]
        public void Timer_PlayBeforeAwake_KeepsRunning()
        {
            const float duration = 30f;
            _root = new GameObject("timer", typeof(TimerHandler));
            TimerHandler timer = _root.GetComponent<TimerHandler>();
            timer.SetDuration(duration);
            timer.Play();
            UnityMessage.Send(timer, "Awake");

            Assert.IsTrue(timer.IsRunning);
            Assert.AreEqual(duration, timer.RemainingTime);
        }

        [Test]
        public void AudioFocus_PausedByTheGame_StaysPausedOnReturn()
        {
            AudioFocusHandler handler = CreateFocusHandler();
            AudioListener.pause = true;
            UnityMessage.Send(handler, "OnApplicationPause", true);
            UnityMessage.Send(handler, "OnApplicationPause", false);

            Assert.IsTrue(AudioListener.pause);
        }

        [Test]
        public void AudioFocus_BackgroundRoundTrip_PausesThenResumes()
        {
            AudioFocusHandler handler = CreateFocusHandler();
            UnityMessage.Send(handler, "OnApplicationPause", true);
            Assert.IsTrue(AudioListener.pause);

            UnityMessage.Send(handler, "OnApplicationPause", false);
            Assert.IsFalse(AudioListener.pause);
        }

        private CanvasHelper CreateHelper(bool canvasEnabled)
        {
            _root = new GameObject("screen", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasHelper));
            _root.GetComponent<Canvas>().enabled = canvasEnabled;
            return _root.GetComponent<CanvasHelper>();
        }

        private AudioFocusHandler CreateFocusHandler()
        {
            _root = new GameObject("focus", typeof(AudioFocusHandler));
            return _root.GetComponent<AudioFocusHandler>();
        }

        // The hide never ends, so an animated hide leaves the canvas enabled.
        private class FakeTransition : MonoBehaviour, ICanvasTransition
        {
            public bool isShown;

            public void PlayShow() => isShown = true;
            public void PlayHide(System.Action onHidden) => isShown = false;
            public void SetImmediate(bool shown) => isShown = shown;
        }
    }
}

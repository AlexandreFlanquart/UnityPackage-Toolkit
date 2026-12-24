using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    public class UINavigatorTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private UINavigator _navigator;
        private TestScreen _menu;
        private TestScreen _settings;
        private TestScreen _popup;
        private int _backAtRoot;

        [SetUp]
        public void SetUp()
        {
            _navigator = Create("navigator", typeof(UINavigator)).GetComponent<UINavigator>();
            _navigator.BackAtRoot += () => _backAtRoot++;
            _backAtRoot = 0;
            _menu = CreateScreen("menu");
            _settings = CreateScreen("settings");
            _popup = CreateScreen("popup");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _objects) Object.DestroyImmediate(created);
            _objects.Clear();
        }

        [Test]
        public void Open_HidesThePreviousScreen_BackShowsItAgain()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            AssertShown(_settings);
            Assert.AreSame(_settings, _navigator.Current);

            _navigator.Back();
            AssertShown(_menu);
            Assert.AreSame(_menu, _navigator.Current);
        }

        [Test]
        public void OpenOverlay_KeepsTheScreensBelowShown()
        {
            _navigator.Open(_menu);
            _navigator.OpenOverlay(_popup);
            AssertShown(_menu, _popup);

            _navigator.Back();
            AssertShown(_menu);
        }

        [Test]
        public void Open_OverAnOverlay_HidesBoth_BackShowsBoth()
        {
            _navigator.Open(_menu);
            _navigator.OpenOverlay(_popup);
            _navigator.Open(_settings);
            AssertShown(_settings);

            _navigator.Back();
            AssertShown(_menu, _popup);
        }

        [Test]
        public void Open_AScreenOfTheStack_ReturnsToIt()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            _navigator.OpenOverlay(_popup);
            _navigator.Open(_menu);
            AssertShown(_menu);

            _navigator.Back();
            Assert.AreEqual(1, _backAtRoot);
        }

        [Test]
        public void Back_OnTheRoot_KeepsItAndRaisesTheEvent()
        {
            _navigator.Open(_menu);
            _navigator.Back();

            AssertShown(_menu);
            Assert.AreEqual(1, _backAtRoot);
        }

        [Test]
        public void Back_RefusedByTheScreen_DoesNothing()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            _settings.canGoBack = false;
            _navigator.Back();

            AssertShown(_settings);
        }

        [Test]
        public void ScreenHiddenByItself_LeavesTheStack()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            _settings.Hide();

            AssertShown(_menu);
            Assert.AreSame(_menu, _navigator.Current);
        }

        [Test]
        public void ScreenHiddenLate_StaysInTheStack()
        {
            _navigator.Open(_menu);
            _menu.hidesLate = true;
            _navigator.Open(_settings);
            _menu.EndHide();

            _navigator.Back();
            AssertShown(_menu);
        }

        [Test]
        public void ScreenOpenedWhileAnotherIsShown_EndsOnTop()
        {
            _navigator.Open(_menu);
            _settings.GetComponent<CanvasHelper>().Shown += () => _navigator.OpenOverlay(_popup);
            _navigator.Open(_settings);
            AssertShown(_settings, _popup);

            _navigator.Back();
            AssertShown(_settings);
        }

        [Test]
        public void DestroyedScreen_IsForgotten()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            Object.DestroyImmediate(_settings.gameObject);
            Assert.AreSame(_menu, _navigator.Current);

            _navigator.OpenOverlay(_popup);
            AssertShown(_menu, _popup);
        }

        [Test]
        public void DestroyedTopScreen_ShowsTheOneBelow()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            Object.DestroyImmediate(_settings.gameObject);
            UnityMessage.Send(_navigator, "Update");

            AssertShown(_menu);
        }

        [Test]
        public void Back_AfterTheTopScreenWasDestroyed_ShowsTheOneBelow()
        {
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            Object.DestroyImmediate(_settings.gameObject);
            _navigator.Back();

            AssertShown(_menu);
            Assert.AreEqual(0, _backAtRoot);
        }

        [Test]
        public void BackFromAHiddenListener_DoesNotThrow()
        {
            _navigator.Open(_menu);
            _settings.GetComponent<CanvasHelper>().Hidden += () => _navigator.Back();
            _navigator.Open(_settings);

            Assert.DoesNotThrow(() => _settings.Hide());
            AssertShown(_menu);
        }

        [Test]
        public void ScreenOpenedBeforeItsAwake_StaysInTheStack()
        {
            var late = Create("late", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasHelper), typeof(TestScreen)).GetComponent<TestScreen>();
            _navigator.Open(_menu);
            _navigator.Open(late);

            Assert.IsTrue(late.IsVisible);
            Assert.AreSame(late, _navigator.Current);
        }

        [Test]
        public void ScreenShownAlone_IsNotTouched()
        {
            _popup.Show();
            _navigator.Open(_menu);
            _navigator.Open(_settings);
            _navigator.Back();

            AssertShown(_menu, _popup);
        }

        private void AssertShown(params TestScreen[] expected)
        {
            foreach (TestScreen screen in new[] { _menu, _settings, _popup })
            {
                if (screen == null) continue;
                Assert.AreEqual(System.Array.IndexOf(expected, screen) >= 0, screen.IsVisible, screen.name);
            }
        }

        private TestScreen CreateScreen(string screenName)
        {
            var screen = Create(screenName, typeof(Canvas), typeof(CanvasGroup), typeof(CanvasHelper), typeof(TestScreen)).GetComponent<TestScreen>();
            screen.Hide();
            return screen;
        }

        private GameObject Create(string objectName, params System.Type[] components)
        {
            var created = new GameObject(objectName, components);
            _objects.Add(created);
            return created;
        }

        private class TestScreen : UI_Base
        {
            public bool canGoBack = true;
            public bool hidesLate;

            public override bool CanGoBack => canGoBack;

            public override void Hide()
            {
                if (!hidesLate) base.Hide();
            }

            public void EndHide() => base.Hide();
        }
    }
}

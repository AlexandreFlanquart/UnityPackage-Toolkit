using System;
using NUnit.Framework;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    public class CanvasHelperTests
    {
        private GameObject _root;
        private CanvasHelper _helper;
        private int _shown;
        private int _hidden;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("screen", typeof(Canvas), typeof(CanvasGroup), typeof(CanvasHelper));
            _helper = _root.GetComponent<CanvasHelper>();
            _helper.Hide();
            _shown = 0;
            _hidden = 0;
            _helper.Shown += () => _shown++;
            _helper.Hidden += () => _hidden++;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_root);
        }

        [Test]
        public void Show_FromHidden_RaisesShownOnce()
        {
            _helper.Show();
            _helper.Show();

            Assert.AreEqual(1, _shown);
            Assert.AreEqual(0, _hidden);
            Assert.IsTrue(_helper.IsVisible);
        }

        [Test]
        public void Hide_FromShown_RaisesHiddenOnce()
        {
            _helper.Show();
            _helper.Hide();
            _helper.Hide();

            Assert.AreEqual(1, _hidden);
            Assert.IsFalse(_helper.IsVisible);
        }

        [Test]
        public void Hide_WhenAlreadyHidden_RaisesNothing()
        {
            _helper.Hide();

            Assert.AreEqual(0, _shown);
            Assert.AreEqual(0, _hidden);
        }

        [Test]
        public void Hide_WithTransition_KeepsCanvasEnabledUntilTheEnd()
        {
            FakeTransition transition = CreateAnimatedScreen();
            _helper.Show();
            _helper.Hide();

            Assert.IsTrue(_helper.Canvas.enabled);
            Assert.IsFalse(_helper.IsVisible);
            Assert.IsFalse(_helper.CanvasGroup.blocksRaycasts);
            Assert.AreEqual(1, _hidden);

            transition.EndHide();
            Assert.IsFalse(_helper.Canvas.enabled);
        }

        [Test]
        public void Show_DuringHideTransition_IgnoresTheLateHideEnd()
        {
            FakeTransition transition = CreateAnimatedScreen();
            _helper.Show();
            _helper.Hide();
            _helper.Show();
            transition.EndHide();

            Assert.IsTrue(_helper.Canvas.enabled);
            Assert.IsTrue(_helper.IsVisible);
            Assert.AreEqual(2, _shown);
        }

        [Test]
        public void Hide_Twice_PlaysOneTransition()
        {
            FakeTransition transition = CreateAnimatedScreen();
            _helper.Show();
            _helper.Hide();
            _helper.Hide();

            Assert.AreEqual(1, transition.HideCount);
            Assert.IsTrue(_helper.Canvas.enabled);
        }

        private FakeTransition CreateAnimatedScreen()
        {
            TearDown();
            _root = new GameObject("animated screen", typeof(Canvas), typeof(CanvasGroup), typeof(FakeTransition), typeof(CanvasHelper));
            _root.GetComponent<Canvas>().enabled = false;
            _helper = _root.GetComponent<CanvasHelper>();
            _helper.Shown += () => _shown++;
            _helper.Hidden += () => _hidden++;
            return _root.GetComponent<FakeTransition>();
        }

        private class FakeTransition : MonoBehaviour, ICanvasTransition
        {
            private Action _onHidden;

            public int HideCount { get; private set; }

            public void PlayShow() { }

            public void PlayHide(Action onHidden)
            {
                HideCount++;
                _onHidden = onHidden;
            }

            public void SetImmediate(bool shown) { }

            public void EndHide() => _onHidden?.Invoke();
        }
    }
}

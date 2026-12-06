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
            Object.DestroyImmediate(_root);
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
    }
}

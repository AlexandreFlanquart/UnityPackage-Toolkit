using NUnit.Framework;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    public class SpotlightMaskTests
    {
        private static readonly Vector3 InFront = new Vector3(0f, 0f, 10f);
        private static readonly Vector3 Behind = new Vector3(0f, 0f, -10f);

        private GameObject _canvas;
        private GameObject _camera;
        private GameObject _target;
        private SpotlightMask _mask;

        [SetUp]
        public void SetUp()
        {
            _camera = new GameObject("camera", typeof(Camera));
            _target = new GameObject("target");
            _canvas = new GameObject("canvas", typeof(Canvas));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var maskObject = new GameObject("mask", typeof(RectTransform), typeof(SpotlightMask));
            maskObject.transform.SetParent(_canvas.transform, false);
            _mask = maskObject.GetComponent<SpotlightMask>();
            _mask.WorldCamera = _camera.GetComponent<Camera>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_canvas);
            Object.DestroyImmediate(_camera);
            Object.DestroyImmediate(_target);
        }

        [Test]
        public void TargetBehindTheCamera_GetsItsHoleOnceVisible()
        {
            _target.transform.position = Behind;
            _mask.SetTarget(_target.transform, 0f, true);
            Assert.IsFalse(_mask.HasHole);

            _target.transform.position = InFront;
            _mask.Tick(0f);
            Assert.IsTrue(_mask.HasHole);
            Assert.IsFalse(_mask.IsMoving);
        }

        [Test]
        public void NextTargetBehindTheCamera_DropsThePreviousHole()
        {
            _target.transform.position = InFront;
            _mask.SetTarget(_target.transform, 0f, true);
            Assert.IsTrue(_mask.HasHole);

            _target.transform.position = Behind;
            _mask.SetTarget(_target.transform, 0f, false);
            Assert.IsFalse(_mask.HasHole);
        }
    }
}

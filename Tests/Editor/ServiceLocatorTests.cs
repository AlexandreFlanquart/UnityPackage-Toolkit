using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyUnityPackage.Toolkit.Tests
{
    public class ServiceLocatorTests
    {
        private GameObject _first;
        private GameObject _second;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _first = new GameObject("first", typeof(BoxCollider));
            _second = new GameObject("second", typeof(BoxCollider));
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
            UnityEngine.Object.DestroyImmediate(_first);
            UnityEngine.Object.DestroyImmediate(_second);
        }

        [Test]
        public void AddService_SameInstanceTwice_IsANoOp()
        {
            ServiceLocator.AddService<BoxCollider>(_first);

            Assert.DoesNotThrow(() => ServiceLocator.AddService<BoxCollider>(_first));
            Assert.AreSame(_first.GetComponent<BoxCollider>(), ServiceLocator.GetService<BoxCollider>());
        }

        [Test]
        public void AddService_OtherInstanceWithoutReplace_Throws()
        {
            ServiceLocator.AddService<BoxCollider>(_first);

            LogAssert.Expect(LogType.Error, new Regex("already contains a reference"));
            Assert.Throws<InvalidOperationException>(() => ServiceLocator.AddService<BoxCollider>(_second));
            Assert.AreSame(_first.GetComponent<BoxCollider>(), ServiceLocator.GetService<BoxCollider>());
        }
    }
}

using System;
using NUnit.Framework;
using UnityEngine;

namespace MyUnityPackage.Toolkit.Tests
{
    public class ObjectPoolTests
    {
        private const int MaxActive = 2;

        private GameObject _parent;
        private GameObject _prefab;
        private MUP_ObjectPool<Transform> _pool;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("prefab");
            _pool = CreatePool();
        }

        [TearDown]
        public void TearDown()
        {
            MUP_ObjectPoolLocator.Remove(_pool);
            UnityEngine.Object.DestroyImmediate(_parent);
            UnityEngine.Object.DestroyImmediate(_prefab);
        }

        [Test]
        public void Get_IdleInstanceDestroyed_ReturnsALiveOne()
        {
            Transform instance = _pool.Get();
            _pool.Release(instance);
            UnityEngine.Object.DestroyImmediate(instance.gameObject);

            Assert.IsTrue(_pool.Get() != null);
            Assert.AreEqual(1, _pool.CountActive);
        }

        [Test]
        public void Get_ActiveInstancesDestroyed_FreesTheirSlots()
        {
            for (int i = 0; i < MaxActive; i++) UnityEngine.Object.DestroyImmediate(_pool.Get().gameObject);

            Assert.AreEqual(0, _pool.CountActive);
            Assert.IsTrue(_pool.Get() != null);
        }

        [Test]
        public void Get_MaxActiveReached_ReturnsNull()
        {
            for (int i = 0; i < MaxActive; i++) _pool.Get();

            Assert.IsTrue(_pool.Get() == null);
        }

        [Test]
        public void Clear_IdleInstanceDestroyed_DoesNotThrow()
        {
            Transform instance = _pool.Get();
            _pool.Release(instance);
            UnityEngine.Object.DestroyImmediate(instance.gameObject);

            Assert.DoesNotThrow(() => _pool.Clear());
            Assert.AreEqual(0, _pool.CountAll);
        }

        [Test]
        public void Clear_WithActiveInstances_KeepsCountingThem()
        {
            Transform first = _pool.Get();
            _pool.Get();
            _pool.Clear();

            Assert.AreEqual(2, _pool.CountActive);
            _pool.Release(first);
            Assert.AreEqual(1, _pool.CountActive);
            Assert.AreEqual(1, _pool.CountInactive);
        }

        [Test]
        public void Locator_PoolParentDestroyed_AcceptsANewPool()
        {
            MUP_ObjectPoolLocator.Add(_pool);
            UnityEngine.Object.DestroyImmediate(_parent);

            Assert.IsFalse(MUP_ObjectPoolLocator.Exists<Transform>());
            _pool = CreatePool();
            Assert.DoesNotThrow(() => MUP_ObjectPoolLocator.Add(_pool));
            Assert.AreSame(_pool, MUP_ObjectPoolLocator.Get<Transform>());
        }

        [Test]
        public void Locator_LivePool_RefusesASecondOne()
        {
            MUP_ObjectPoolLocator.Add(_pool);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("already contains a pool"));
            Assert.Throws<InvalidOperationException>(() => MUP_ObjectPoolLocator.Add(new MUP_ObjectPool<Transform>()));
        }

        private MUP_ObjectPool<Transform> CreatePool()
        {
            _parent = new GameObject("parent");
            var pool = new MUP_ObjectPool<Transform>();
            pool.Initialize(0, 5, MaxActive, _parent.transform, _prefab.transform);
            return pool;
        }
    }
}

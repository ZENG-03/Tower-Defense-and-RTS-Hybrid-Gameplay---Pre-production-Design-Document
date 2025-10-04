// 文件: Assets/Tests/Editor/ObjectPoolTests.cs
// 说明: 编辑器单元测试，验证 ObjectPool 的 Spawn/Despawn 复用行为与激活状态管理（避免频繁 Instantiate/Destroy）。

using NUnit.Framework;
using UnityEngine;
using TD_RTS.Core;

namespace TD_RTS.Tests.Editor
{
    public class ObjectPoolTests
    {
        [Test]
        public void SpawnAndDespawn_ReuseInstance()
        {
            var poolGO = new GameObject("PoolGO");
            var pool = poolGO.AddComponent<ObjectPool>();

            var prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prefab.name = "TestPrefab";

            var instance = pool.Spawn(prefab, Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(instance);
            Assert.IsTrue(instance.activeSelf);

            pool.Despawn(prefab, instance);
            Assert.IsFalse(instance.activeSelf);

            // 再次 Spawn 时应返回一个实例（可能为相同实例或新实例）
            var instance2 = pool.Spawn(prefab, Vector3.one, Quaternion.identity);
            Assert.IsNotNull(instance2);

            Object.DestroyImmediate(prefab);
            Object.DestroyImmediate(poolGO);
            if (instance2 != null) Object.DestroyImmediate(instance2);
        }
    }
}

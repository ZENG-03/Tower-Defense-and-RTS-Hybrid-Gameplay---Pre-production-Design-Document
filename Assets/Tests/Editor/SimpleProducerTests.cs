// 文件: Assets/Tests/Editor/SimpleProducerTests.cs
// 说明: 编辑器单元测试，验证 SimpleProducer 的入队、取消与资源退还逻辑。仅用于编辑器测试框架。

using NUnit.Framework;
using UnityEngine;
using TD_RTS.Core;

namespace TD_RTS.Tests.Editor
{
    public class SimpleProducerTests
    {
        [Test]
        public void TryEnqueueAndCancel_ConsumesAndRefundsResources()
        {
            // 创建 ResourceManager
            var rmGO = new GameObject("RM");
            var rm = rmGO.AddComponent<ResourceManager>();
            rm.playerGold = 100;
            rm.playerTechPoints = 0;

            // 创建带有 GameEntity 和 SimpleProducer 的建筑
            var bGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var building = bGO.AddComponent<Building>();
            building.entityId = "test_building";
            building.owner = GameEntity.Owner.Player;

            var producer = bGO.AddComponent<SimpleProducer>();
            producer.maxQueue = 3;

            // 创建单位配置（EntityStatsSO）
            var stats = ScriptableObject.CreateInstance<EntityStatsSO>();
            stats.costGold = 10;
            stats.costTech = 0;
            stats.buildTime = 0.1f;
            stats.maxHealth = 10;

            // 入队应成功并扣除资源
            bool enqueued = producer.TryEnqueue(stats);
            Assert.IsTrue(enqueued);
            Assert.AreEqual(1, producer.GetQueueCount());
            Assert.AreEqual(90, rm.playerGold);

            // 取消应退还资源
            bool canceled = producer.CancelNext(true);
            Assert.IsTrue(canceled);
            Assert.AreEqual(0, producer.GetQueueCount());
            Assert.AreEqual(100, rm.playerGold);

            // 清理
            Object.DestroyImmediate(bGO);
            Object.DestroyImmediate(rmGO);
        }
    }
}

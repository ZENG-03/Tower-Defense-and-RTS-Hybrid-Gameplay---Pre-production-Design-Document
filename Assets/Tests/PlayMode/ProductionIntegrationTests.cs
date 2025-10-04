// 文件: Assets/Tests/PlayMode/ProductionIntegrationTests.cs
// 说明: PlayMode 集成测试，测试生产系统与 UnitManager 的整合行为。
// 注意: 运行这些测试需要 Unity PlayMode 测试运行环境；测试仅在编辑器测试框架下运行。

using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using TD_RTS.Core;

namespace TD_RTS.Tests.PlayMode
{
    public class ProductionIntegrationTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // 确保单例被清理
            // 若存在已创建的实例则销毁它们
            // 注：测试环境需要确保单例/静态状态被重置，避免与其他测试或编辑器状态互相污染。
            var existingGM = Object.FindObjectOfType<GameManager>();
            if (existingGM != null) Object.DestroyImmediate(existingGM.gameObject);

            // 创建核心系统
            // 这里以一个 GameObject 承载核心子系统：GameManager/ResourceManager/UnitManager/AIManager/BuildingManagerBehaviour/ObjectPool
            // 目的：在 PlayMode 下复现运行时的最小环境，便于对生产链路进行集成测试。
            var core = new GameObject("CoreSystems_Test");
            core.AddComponent<GameManager>();
            core.AddComponent<ResourceManager>();
            core.AddComponent<UnitManager>();
            core.AddComponent<AIManager>();
            core.AddComponent<BuildingManagerBehaviour>();
            core.AddComponent<ObjectPool>();

            // 等待一帧以确保 Awake/Start 被执行（单例初始化、Manager 注册等）
            yield return null; // 等待一帧以触发 Awake/Start
        }

        [UnityTest]
        public IEnumerator SimpleProducer_ProducesUnit_UnitManagerDetectsIt()
        {
            // 安排：设置资源
            // 直接向 ResourceManager 单例写入资源以满足生产条件
            ResourceManager.Instance.playerGold = 1000;
            ResourceManager.Instance.playerTechPoints = 0;

            // 创建带有 SimpleProducer 的建筑
            // 说明：构建一个最小的 Building GameObject 并附加 SimpleProducer 来测试入队和产出流程
            var bGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bGO.name = "TestBuilding_PITest";
            bGO.transform.position = Vector3.zero;
            var building = bGO.AddComponent<Building>();
            building.entityId = "pit_building";
            building.owner = GameEntity.Owner.Player;
            building.buildingType = Building.BuildingType.Barracks;

            var producer = bGO.AddComponent<SimpleProducer>();
            producer.maxQueue = 2; // 设置队列上限，验证 TryEnqueue 的边界行为

            // 为单位创建预制体（胶囊 + Unit 组件）
            // 注意：这里直接在测试中创建临时 prefab（非 Asset），并赋予 Unit 组件以便 UnitManager 能识别
            var unitPrefab = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            unitPrefab.name = "PM_TestUnitPrefab";
            var unitComp = unitPrefab.AddComponent<Unit>();
            unitComp.unitId = 999;
            unitComp.unitType = Unit.UnitType.Scout;

            // 创建 EntityStatsSO
            // 说明：EntityStatsSO 包含生产所需的成本、时间和引用 prefab
            var stats = ScriptableObject.CreateInstance<EntityStatsSO>();
            stats.id = "pm_scout";
            stats.displayNameKey = "PMScout";
            stats.prefab = unitPrefab; // 生产时将实例化此 prefab
            stats.costGold = 1; // 每次生产消耗 1 金币
            stats.costTech = 0;
            stats.buildTime = 0.5f; // 较短的构建时间以便测试快速完成
            stats.maxHealth = 10;

            // 执行：入队
            // 调用 TryEnqueue 应该会消耗资源并返回 true；测试此行为
            bool enq = producer.TryEnqueue(stats);
            Assert.IsTrue(enq, "enqueue failed");

            // 等待比 buildTime 略长的时间以确保生产完成
            // 说明：等待时间要比 buildTime 略长，以确保生产协程完成并触发 EntitySpawned 事件
            yield return new WaitForSeconds(stats.buildTime + 0.6f);

            // 再等待一帧以允许 EventBus/UnitManager 处理 EntitySpawned
            yield return null;

            // 断言：UnitManager 应至少有一个单位
            var um = UnitManager.Instance;
            Assert.IsNotNull(um, "UnitManager missing");
            var all = um.GetAllUnits();
            // 核心断言：生产完成后 UnitManager 应该能检测到并注册新单位（列表非空）
            Assert.IsTrue(all.Count > 0, "UnitManager did not register produced unit");

            // 清理临时创建的对象
            // 测试结束时清理临时创建的 GameObject 以防影响其他测试
            Object.Destroy(unitPrefab);
            Object.Destroy(bGO);
        }
    }
}

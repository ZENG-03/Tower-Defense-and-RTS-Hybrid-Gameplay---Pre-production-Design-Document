// 新增测试: Assets/Tests/Editor/AIStrategyManagerTests.cs
// 测试 AIStrategyManager 在低/高防空情况下的决策输出

using NUnit.Framework;
using UnityEngine;
using TD_RTS.AI;
using System.Collections.Generic;

namespace TD_RTS.Tests
{
    public class AIStrategyManagerTests
    {
        [Test]
        public void EvaluateAndDecide_LowAntiAir_AllowsAirDrop()
        {
            var grid = new MapGrid(10);

            var cdsGo = new GameObject("CDS");
            var cds = cdsGo.AddComponent<CombatDetectionSystem>();
            cds.gridCellSize = 1f;

            var managerGo = new GameObject("AIManager");
            var manager = managerGo.AddComponent<AIStrategyManager>();

            // 没有敌方防空单位 => antiAirRisk 应为 0
            var point = new CapturePoint { position = new Vector2Int(2, 2), baseValue = 10f, resource = 0f, strategic = 0f, allowAirCapture = true };

            CaptureAction action = manager.EvaluateAndDecide(grid, point, null);

            Assert.AreEqual(CaptureAction.AirDrop, action);

            Object.DestroyImmediate(managerGo);
            Object.DestroyImmediate(cdsGo);
        }

        [Test]
        public void EvaluateAndDecide_HighAntiAir_ChoosesGroundAssault()
        {
            var grid = new MapGrid(10);

            var cdsGo = new GameObject("CDS");
            var cds = cdsGo.AddComponent<CombatDetectionSystem>();
            cds.gridCellSize = 1f;

            // 创建一个强力敌方防空单位放在点附近
            var aaGo = new GameObject("AAUnit");
            var aa = aaGo.AddComponent<Unit>();
            aa.teamId = "Enemy";
            aa.worldPosition = new Vector3(2f, 0f, 2f);
            aa.canAttackAir = true;
            aa.antiAirPower = 200f; // 人为设大以保证风险高

            var managerGo = new GameObject("AIManager");
            var manager = managerGo.AddComponent<AIStrategyManager>();

            var point = new CapturePoint { position = new Vector2Int(2, 2), baseValue = 10f, resource = 0f, strategic = 0f, allowAirCapture = true };

            CaptureAction action = manager.EvaluateAndDecide(grid, point, null);

            Assert.AreEqual(CaptureAction.GroundAssault, action);

            Object.DestroyImmediate(aaGo);
            Object.DestroyImmediate(managerGo);
            Object.DestroyImmediate(cdsGo);
        }
    }
}


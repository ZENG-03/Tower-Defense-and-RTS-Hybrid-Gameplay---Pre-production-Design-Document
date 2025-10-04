// 新增测试: Assets/Tests/Editor/AIStrategyDirectorTests.cs
// 测试 AIStrategyDirector.EvaluateAllNow 在高防空情况下选择 GroundAssault

using NUnit.Framework;
using UnityEngine;
using TD_RTS.AI;
using System.Collections.Generic;

namespace TD_RTS.Tests
{
    public class AIStrategyDirectorTests
    {
        [Test]
        public void EvaluateAllNow_HighAntiAir_ChoosesGroundAssault()
        {
            // 准备场景
            var cdsGo = new GameObject("CDS");
            var cds = cdsGo.AddComponent<CombatDetectionSystem>();
            cds.gridCellSize = 1f;

            var directorGo = new GameObject("Director");
            var director = directorGo.AddComponent<AIStrategyDirector>();

            // 创建 capture point
            var cpGo = new GameObject("CP");
            var cpComp = cpGo.AddComponent<CapturePointComponent>();
            cpComp.tilePosition = new Vector2Int(2, 2);
            cpComp.baseValue = 10f;
            cpComp.allowAirCapture = true;

            // 创建强力敌方防空单位放在点附近
            var aaGo = new GameObject("AAUnit");
            var aa = aaGo.AddComponent<Unit>();
            aa.teamId = "Enemy";
            aa.worldPosition = new Vector3(2f, 0f, 2f);
            aa.canAttackAir = true;
            aa.antiAirPower = 200f;

            // 将单位注册到 CDS（确保空间哈希/缓存更新）
            cds.RegisterUnit(aa);

            // 执行评估
            var results = director.EvaluateAllNow(null);

            Assert.IsTrue(results.ContainsKey(cpComp));
            Assert.AreEqual(CaptureAction.GroundAssault, results[cpComp]);

            // 清理
            Object.DestroyImmediate(aaGo);
            Object.DestroyImmediate(cpGo);
            Object.DestroyImmediate(directorGo);
            Object.DestroyImmediate(cdsGo);
        }
    }
}


using NUnit.Framework;
using UnityEngine;
using TD_RTS.AI;

namespace TD_RTS.Tests
{
    public class AntiAirEvaluatorTests
    {
        [Test]
        public void CalculateAntiAirRisk_NoUnits_ReturnsZero()
        {
            var grid = new MapGrid(10);
            float risk = AntiAirEvaluator.CalculateAntiAirRisk(grid, new Vector2Int(0, 0), AntiAirEvaluator.defaultRadius, "Player");
            Assert.AreEqual(0f, risk);
        }

        [Test]
        public void CalculateAntiAirRisk_OneEnemyAA_ReturnsExpectedNormalizedValue()
        {
            var grid = new MapGrid(10);

            // 创建 CombatDetectionSystem 实例以确保路径使用 CDS 查询
            var cdsGo = new GameObject("CDS");
            var cds = cdsGo.AddComponent<CombatDetectionSystem>();
            cds.gridCellSize = 1f;

            // 创建一个防空单位放在中心
            var go = new GameObject("AAUnit");
            var u = go.AddComponent<Unit>();
            u.teamId = "Enemy";
            u.worldPosition = new Vector3(0f, 0f, 0f);
            u.canAttackAir = true;
            u.antiAirPower = 10f; // 使用新字段

            float risk = AntiAirEvaluator.CalculateAntiAirRisk(grid, new Vector2Int(0, 0), AntiAirEvaluator.defaultRadius, "Player");

            // 预期 rawRisk = 10 * coverage(=1) -> normalized = 10 / maxRawRisk(100) = 0.1
            Assert.AreEqual(0.1f, risk, 1e-5f);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(cdsGo);
        }
    }
}

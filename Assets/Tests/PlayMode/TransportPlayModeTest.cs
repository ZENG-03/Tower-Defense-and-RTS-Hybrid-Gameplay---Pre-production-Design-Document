using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Linq;

public class TransportPlayModeTest
{
    [UnityTest]
    public IEnumerator TransportArrivesAndPayloadsPlaced()
    {
        // 设置系统
        var fleetGO = new GameObject("FleetTransportSystem");
        var fleet = fleetGO.AddComponent<FleetTransportSystem>();

        var mapGO = new GameObject("MapCaptureSystem");
        var map = mapGO.AddComponent<MapCaptureSystem>();
        map.mapGrid = new MapGrid(16);

        // 确保 AutoCaptureOnArrival 存在并已绑定
        var autoGo = new GameObject("AutoCaptureOnArrivalHolder");
        var auto = autoGo.AddComponent<AutoCaptureOnArrival>();
        auto.mapCaptureSystem = map;

        // 创建运输预制体
        var transportPrefabGO = new GameObject("TransportPrefab");
        var transportUnit = transportPrefabGO.AddComponent<Unit>();
        transportUnit.unitId = "test_transport";
        transportUnit.teamId = "Player";
        transportUnit.isFlying = true;
        transportUnit.maxFuel = 100f; transportUnit.fuel = 100f; transportUnit.fuelConsumptionPerTile = 1f; transportUnit.flySpeedMultiplier = 8f; transportUnit.canLand = true;

        // 创建载荷预制体（2 个）
        var payloads = new List<GameObject>();
        int payloadCount = 2;
        for (int i = 0; i < payloadCount; i++)
        {
            var p = new GameObject("payload_test_" + i);
            var u = p.AddComponent<Unit>();
            u.unitId = "payload_test_" + i;
            u.teamId = "Player";
            payloads.Add(p);
        }

        // 分配零拦截配置
        var config = ScriptableObject.CreateInstance<TransportInterceptConfig>();
        config.probabilityCurve = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        config.multiplier = 0f;
        fleet.interceptConfig = config;

        // 缩短动画/延迟以加速测试
        fleet.dropDelayPerUnit = 0.05f;
        fleet.dropAnimationDuration = 0.05f;
        fleet.dropSearchRadius = 2;

        yield return null; // 等待一帧

        bool arrived = false;
        fleet.OnTransportArrived += (u, pos) => { arrived = true; Debug.Log("Test: Arrived at " + pos); };
        fleet.OnTransportDestroyed += (u, pos) => { Assert.Fail("Transport was destroyed unexpectedly"); };

        var path = new List<Vector2Int>() { new Vector2Int(0,0), new Vector2Int(2,0), new Vector2Int(4,0) };

        // 发射运输机并携带载荷
        var launched = fleet.LaunchTransport(transportUnit, path, "Player", payloads);
        Assert.IsNotNull(launched);

        // 等待预留位置出现（预预留）
        float reserveTimeout = 3f;
        float elapsed = 0f;
        List<Vector2Int> reserved = null;
        while (elapsed < reserveTimeout)
        {
            reserved = fleet.GetReservedPositions();
            if (reserved != null && reserved.Count >= payloadCount) break;
            elapsed += Time.deltaTime;
            yield return null;
        }
        Assert.IsNotNull(reserved);
        Assert.GreaterOrEqual(reserved.Count, payloadCount, "Did not find enough reserved positions");

        var expectedPositions = reserved.Take(payloadCount).ToList();

        // 等待到达
        float arrivalTimeout = 5f; elapsed = 0f;
        while (!arrived && elapsed < arrivalTimeout)
        {
            elapsed += Time.deltaTime; yield return null;
        }
        Assert.IsTrue(arrived, "Transport did not arrive");

        // 等待投放动画与生成（保留裕度）
        yield return new WaitForSeconds(payloadCount * fleet.dropDelayPerUnit + fleet.dropAnimationDuration + 0.2f);

        // 断言每个预期位置都有占用且有对应单位
        foreach (var pos in expectedPositions)
        {
            var tile = map.mapGrid.GetTile(pos.x, pos.y);
            Assert.IsNotNull(tile, "Tile expected but null");
            Assert.IsTrue(tile.isOccupied, "Tile not occupied at " + pos);

            // 查找该网格位置处属于玩家的单位
            var units = GameObject.FindObjectsOfType<Unit>();
            bool found = false;
            foreach (var uu in units)
            {
                if (uu.teamId == "Player" && uu.gridPosition == pos && uu.unitId.StartsWith("payload_test_"))
                {
                    found = true; break;
                }
            }
            Assert.IsTrue(found, "Payload unit not found at " + pos);
        }

        // 投放后，这些位置的预留应被清除（释放或确认但移除）
        var remainingReservations = fleet.GetReservedPositions();
        foreach (var pos in expectedPositions)
        {
            Assert.IsFalse(remainingReservations.Contains(pos), "Reservation still present for " + pos);
        }

        // 清理
        Object.Destroy(fleetGO); Object.Destroy(mapGO); Object.Destroy(autoGo);
        foreach (var p in payloads) Object.Destroy(p);
        Object.Destroy(transportPrefabGO);

        yield return null;
    }
}

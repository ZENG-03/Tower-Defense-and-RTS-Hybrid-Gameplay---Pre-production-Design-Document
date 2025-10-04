// 新增测试: Assets/Tests/Editor/MapCaptureSystemTests.cs
// 测试 MapCaptureSystem 的基本占领流程（开始 -> Tick -> 完成 -> 事件触发）

using NUnit.Framework;
using UnityEngine;

public class MapCaptureSystemTests
{
    [Test]
    public void CaptureFlow_StartsAndCompletes_AndFiresEvent()
    {
        // 准备 MapGrid 与 MapCaptureSystem
        var grid = new MapGrid(10);

        var go = new GameObject("MapCaptureSystem");
        var mcs = go.AddComponent<MapCaptureSystem>();
        mcs.mapGrid = grid;
        mcs.defaultCaptureTime = 2f; // 短时间方便测试

        // 在 grid 上放置一个建筑记录
        grid.SetBuilding(2, 3, MapGrid.TileType.Outpost, new BuildingRecord { id = "outpost_1", type = "Outpost", owner = "Neutral", hp = 100, allowAirCapture = true });

        bool eventFired = false;
        BuildingCapturedEvent capturedEvent = default;
        mcs.OnBuildingCaptured += (e) => { eventFired = true; capturedEvent = e; };

        // 开始占领
        var pos = new Vector2Int(2, 3);
        bool started = mcs.TryBeginCapture(pos, "Player", overrideCaptureTime: -1f);
        Assert.IsTrue(started, "Start capture should succeed");

        // 进度开始为 0
        float p0 = mcs.GetCaptureProgress(pos);
        Assert.GreaterOrEqual(p0, 0f);

        // 推进时间大于默认时间以触发完成
        mcs.Tick(2.1f);

        // 事件应触发
        Assert.IsTrue(eventFired, "OnBuildingCaptured event should fire after completion");
        Assert.AreEqual("Player", capturedEvent.owner);
        Assert.AreEqual(pos, capturedEvent.position);

        // 清理
        Object.DestroyImmediate(go);
    }
}


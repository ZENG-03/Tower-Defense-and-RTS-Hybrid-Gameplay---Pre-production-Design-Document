// 新增文件: Assets/Scripts/AutoCaptureOnArrival.cs
// 说明: 当 FleetTransport 到达时自动触发 MapCaptureSystem 的占领开始（示例）

using UnityEngine;

[RequireComponent(typeof(FleetTransportSystem))]
public class AutoCaptureOnArrival : MonoBehaviour
{
    // 引用 MapCaptureSystem（可在编辑器中指定，否则会在 Start 时自动查找）
    public MapCaptureSystem mapCaptureSystem;

    void Start()
    {
        if (mapCaptureSystem == null)
            mapCaptureSystem = FindObjectOfType<MapCaptureSystem>();

        // 仅在 FleetTransportSystem 单例存在时订阅事件
        if (FleetTransportSystem.Instance != null)
        {
            FleetTransportSystem.Instance.OnTransportArrived += HandleTransportArrived;
        }
        else
        {
            Debug.LogWarning("AutoCaptureOnArrival: FleetTransportSystem.Instance 未找到，无法订阅到达事件。");
        }
    }

    void OnDestroy()
    {
        if (FleetTransportSystem.Instance != null)
        {
            FleetTransportSystem.Instance.OnTransportArrived -= HandleTransportArrived;
        }
    }

    /// <summary>
    /// 处理运输机到达：根据 tile 与 transport 能力选择 Ground 或 Air 占领来源并尝试开始占领
    /// 规则（示例）:
    /// - 若 transport 可降落 (transport.canLand) 且 tile.noLanding == false => 使用 Ground
    /// - 否则若 tile.building.allowAirCapture == true => 使用 Air
    /// - 否则若 transport 可降落但 tile.noLanding == true 且 building.allowAirCapture true => 使用 Air
    /// - 否则记录无法占领
    /// </summary>
    private void HandleTransportArrived(Unit transport, Vector2Int target)
    {
        if (mapCaptureSystem == null)
        {
            Debug.LogWarning("AutoCaptureOnArrival: 没有绑定 MapCaptureSystem，无法自动占领。");
            return;
        }

        // 尝试读取 tile 信息以决定来源
        MapGrid.Tile tile = null;
        try
        {
            if (mapCaptureSystem.mapGrid != null)
                tile = mapCaptureSystem.mapGrid.GetTile(target.x, target.y);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("AutoCaptureOnArrival: 无法读取 MapGrid.tile: " + e.Message);
        }

        // 决策默认逻辑
        MapCaptureSystem.CaptureSource chosen = MapCaptureSystem.CaptureSource.Ground;
        bool decided = false;

        try
        {
            if (tile != null)
            {
                // 优先地面降落（如果 transport 支持且 tile 允许）
                if (transport != null && transport.canLand && !tile.noLanding)
                {
                    chosen = MapCaptureSystem.CaptureSource.Ground;
                    decided = true;
                }
                else if (tile.building != null && tile.building.allowAirCapture)
                {
                    chosen = MapCaptureSystem.CaptureSource.Air;
                    decided = true;
                }
                else if (transport != null && transport.canLand && tile.noLanding)
                {
                    // transport 能降落但该格禁止降落 => 若 building 允许空投则空投
                    if (tile.building != null && tile.building.allowAirCapture)
                    {
                        chosen = MapCaptureSystem.CaptureSource.Air;
                        decided = true;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("AutoCaptureOnArrival: 决策占领来源时出错: " + e.Message);
        }

        if (!decided)
        {
            // 最终降级：如果 transport 支持降落则尝试 Ground，否则尝试 Air
            if (transport != null && transport.canLand) chosen = MapCaptureSystem.CaptureSource.Ground;
            else chosen = MapCaptureSystem.CaptureSource.Air;
        }

        // 发起占领请求
        bool started = false;
        try
        {
            started = mapCaptureSystem.TryBeginCapture(target, transport != null ? transport.teamId : "", chosen);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("AutoCaptureOnArrival: TryBeginCapture 抛出异常: " + e.Message);
        }

        Debug.LogFormat("AutoCaptureOnArrival: Transport from {0} arrived at {1}, chosen source={2}, TryBeginCapture -> {3}", transport != null ? transport.teamId : "?", target, chosen, started);
    }
}

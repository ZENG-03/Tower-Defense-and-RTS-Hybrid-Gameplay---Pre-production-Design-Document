using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时 smoke test：在 Play 模式下自动创建一个 transport（Unit），发起一次简单路径的运输并在 Console 记录事件。
/// 用于 CI/本地快速验证 FleetTransportSystem / MapCaptureSystem 行为。
/// 使用方法：在编辑器菜单运行 SetupTransportSmokeTest（会创建一个 SmokeTestStarter 并进入 Play）。
/// </summary>
public class SmokeTestRunner : MonoBehaviour
{
    public float delayBeforeLaunch = 0.5f;

    private FleetTransportSystem fleet;
    private MapCaptureSystem mapCapture;

    void Awake()
    {
        DontDestroyOnLoad(this.gameObject);
    }

    IEnumerator Start()
    {
        // 等待一帧以便系统初始化（触发 Awake/Start）
        yield return null;

        fleet = FindObjectOfType<FleetTransportSystem>();
        mapCapture = FindObjectOfType<MapCaptureSystem>();

        if (fleet == null || mapCapture == null)
        {
            Debug.LogError("SmokeTestRunner: 必需的系统未找到 (FleetTransportSystem 或 MapCaptureSystem)。请确保已在场景中添加它们。");
            yield break;
        }

        // 订阅事件
        fleet.OnTransportArrived += OnArrived;
        fleet.OnTransportDestroyed += OnDestroyed;

        yield return new WaitForSeconds(delayBeforeLaunch);

        // 在运行时创建一个简单的运输预制体（带 Unit 组件的 GameObject）
        var transportGO = new GameObject("SmokeTransportPrefab");
        var transportUnit = transportGO.AddComponent<Unit>();
        transportUnit.unitId = "smoke_transport";
        transportUnit.teamId = "Player";
        transportUnit.isFlying = true;
        transportUnit.maxFuel = 100f;
        transportUnit.fuel = 100f;
        transportUnit.fuelConsumptionPerTile = 1f;
        transportUnit.flySpeedMultiplier = 1.0f;
        transportUnit.canLand = true;

        // 在运行时创建一个简单的货物预制体
        var payloadGO = new GameObject("SmokePayloadPrefab");
        var payloadUnit = payloadGO.AddComponent<Unit>();
        payloadUnit.unitId = "smoke_payload";
        payloadUnit.teamId = "Player";

        // 定义路径
        var path = new List<Vector2Int>() { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(4, 0) };

        Debug.Log("SmokeTestRunner: Launching transport along path: " + string.Join(",", path));

        // 启动运输
        fleet.LaunchTransport(transportUnit, path, "Player", new List<GameObject>() { payloadGO });

        // 等待一段时间以便测试完成
        yield return new WaitForSeconds(10f);

        Debug.Log("SmokeTestRunner: Smoke 测试完成，开始清理。");

        // 取消订阅事件
        fleet.OnTransportArrived -= OnArrived;
        fleet.OnTransportDestroyed -= OnDestroyed;

        // 清理运行时创建的预制体
        Destroy(transportGO);
        Destroy(payloadGO);

        // 销毁运行器对象
        Destroy(this.gameObject);
    }

    private void OnArrived(Unit transport, Vector2Int target)
    {
        Debug.LogFormat("SmokeTestRunner: 运输 {0} 到达 {1}", transport.unitId, target);
    }

    private void OnDestroyed(Unit transport, Vector2Int pos)
    {
        Debug.LogFormat("SmokeTestRunner: 运输 {0} 在附近被摧毁 {1}", transport != null ? transport.unitId : "(null)", pos);
    }
}

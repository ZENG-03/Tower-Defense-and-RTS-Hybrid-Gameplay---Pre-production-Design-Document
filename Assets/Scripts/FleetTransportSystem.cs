// 新增文件: Assets/Scripts/FleetTransportSystem.cs
// 说明: 简化的空投/运输执行器，负责创建 transport 单位、寻路、燃料消耗、拦截模拟与到达回调
// 更新说明: 添加中文注释、公开配置、取消单个运输、异常保护以及更稳健的事件触发

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Globalization;
using TD_RTS.AI; // 如需使用 AICaptureDecision 类型则导入
using System.IO;
using System.Linq;
using TD_RTS.Core;

public class FleetTransportSystem : MonoBehaviour
{
    public static FleetTransportSystem Instance;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(this);

        // 尝试从磁盘加载已持久化的预占位（尽力而为）
        LoadReservationsFromDisk();
    }

    // 新增：每帧清理已过期的 reservation
    void Update()
    {
        CleanupExpiredReservations();
    }

    // 事件委托（外部可订阅）
    public delegate void TransportArrivedHandler(Unit transport, Vector2Int target);
    public delegate void TransportDestroyedHandler(Unit transport, Vector2Int target);
    public delegate void TransportStartedHandler(Unit transport, Vector2Int start, Vector2Int target);

    // 事件：使用标准事件模式；在触发前会做空值检查以防订阅者在回调中移除自身
    public event TransportArrivedHandler OnTransportArrived;
    public event TransportDestroyedHandler OnTransportDestroyed;
    public event TransportStartedHandler OnTransportStarted;

    // 活动运输登记（注册）
    private List<Unit> activeTransports = new List<Unit>();

    public IReadOnlyList<Unit> ActiveTransports => activeTransports.AsReadOnly();

    // 载荷：可选的随运输到达后生成的单位预制件列表
    private Dictionary<Unit, List<GameObject>> payloads = new Dictionary<Unit, List<GameObject>>();

    // ----- 可配置项（可以通过编辑器或 CombatDetectionSystem 的 config 覆盖） -----
    [Header("Transport / Fleet Configuration")]
    [Tooltip("基础飞行速度（世界单位/秒），若 CombatDetectionSystem 提供配置则优先使用")]
    public float defaultBaseSpeed = 5f;
    [Tooltip("每格基础拦截概率系数（将与路径上的防空风险结合）")]
    public float defaultPerTileInterceptBase = 0.15f;
    [Tooltip("燃料需求乘数（可用于快速调节所有运输的消耗）")]
    public float defaultFuelMultiplier = 1.0f;

    [Header("Intercept Configuration")]
    [Tooltip("引用一个 TransportInterceptConfig 以使用自定义的 tileRisk->probability 映射")]
    public TransportInterceptConfig interceptConfig;

    [Header("Drop Configuration")]
    [Tooltip("投放探索半径（格子）")]
    public int dropSearchRadius = 2;
    [Tooltip("每个单位投放之间的延迟（秒）")]
    public float dropDelayPerUnit = 0.25f;
    [Tooltip("投放动画时长（秒），单位从运输机位置降落到目标格子）")]
    public float dropAnimationDuration = 0.5f;
    [Tooltip("投放动画曲线（t:0->1 -> ease 0->1）")]
    public AnimationCurve dropEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("投放时播放的音效（可选）")]
    public AudioClip dropSound;
    [Tooltip("投放时的特效预制体（可选）")]
    public GameObject dropEffectPrefab;
    [Tooltip("预占位持续时间（秒），在投放后清除或转为占用")]
    public float reservationDuration = 10f;

    // 内部预占位映射：位置 -> Reservation
    private class Reservation { public string owner; public float expiry; public bool confirmed; }
    private Dictionary<Vector2Int, Reservation> reservations = new Dictionary<Vector2Int, Reservation>();
    private object reservationLock = new object();

    /// <summary>
    /// 发起一次空投：会实例化 transportPrefab 的副本并沿 path 前进
    /// 可选参数 passengerPrefabs: 在 transport 到达目标后会在目标位置实例化这些预制件并尝试设置其 Unit 属性
    /// 返回 transport 实例或 null
    /// </summary>
    public Unit LaunchTransport(Unit transportPrefab, List<Vector2Int> path, string teamId = "Player", List<GameObject> passengerPrefabs = null)
    {
        if (transportPrefab == null || path == null || path.Count == 0) return null;

        try
        {
            GameObject go = Instantiate(transportPrefab.gameObject);
            var transport = go.GetComponent<Unit>();
            if (transport == null)
            {
                Debug.LogError("LaunchTransport: transportPrefab 缺少 Unit 组件");
                Destroy(go);
                return null;
            }

            // 确保为生成的 transport 分配唯一 id
            if (string.IsNullOrEmpty(transport.unitId))
                transport.unitId = "transport_" + System.Guid.NewGuid().ToString("N");
            else
                transport.unitId = transport.unitId + "_" + System.Guid.NewGuid().ToString("N");

            transport.teamId = teamId;
            transport.isFlying = true;
            transport.gridPosition = path[0];
            transport.worldPosition = new Vector3(path[0].x, 0f, path[0].y);
            go.transform.position = transport.worldPosition;

            activeTransports.Add(transport);

            // 存储载荷（如果有）
            if (passengerPrefabs != null && passengerPrefabs.Count > 0)
            {
                payloads[transport] = new List<GameObject>(passengerPrefabs);
            }

            // 触发事件（使用本地副本以防在回调中被修改）
            var onStart = OnTransportStarted;
            try { onStart?.Invoke(transport, path[0], path[path.Count - 1]); } catch (Exception e) { Debug.LogWarning("OnTransportStarted 回调抛出异常: " + e.Message); }

            StartCoroutine(TransportCoroutine(transport, new List<Vector2Int>(path)));
            return transport;
        }
        catch (Exception ex)
        {
            Debug.LogError("LaunchTransport 异常: " + ex.Message);
            return null;
        }
    }

    /// <summary>
    /// 取消指定的 transport（安全移除并触发销毁回调）
    /// </summary>
    public void CancelTransport(Unit transport)
    {
        if (transport == null) return;
        if (activeTransports.Contains(transport))
        {
            activeTransports.Remove(transport);
            var pos = transport.gridPosition;
            var onDestroyed = OnTransportDestroyed;
            try { onDestroyed?.Invoke(transport, pos); } catch (Exception e) { Debug.LogWarning("OnTransportDestroyed 回调抛出异常: " + e.Message); }

            // 清理并销毁任何未投放的载荷
            if (payloads.ContainsKey(transport))
            {
                payloads.Remove(transport);
            }

            Destroy(transport.gameObject);
        }
    }

    // 启动运输任务
    public void StartTransport(Unit transport, Vector2Int start, Vector2Int target)
    {
        activeTransports.Add(transport);
        OnTransportStarted?.Invoke(transport, start, target);
    }
    // 运输到达
    public void ArriveTransport(Unit transport, Vector2Int target)
    {
        OnTransportArrived?.Invoke(transport, target);
        activeTransports.Remove(transport);
    }
    // 运输被摧毁
    public void DestroyTransport(Unit transport, Vector2Int target)
    {
        OnTransportDestroyed?.Invoke(transport, target);
        activeTransports.Remove(transport);
    }

    private IEnumerator TransportCoroutine(Unit transport, List<Vector2Int> path)
    {
        bool removedFromRegistry = false;
        try
        {
            // 估算燃料需求并检查
            int tiles = path.Count;
            // 读取配置（优先使用 CombatDetectionSystem 提供的配置）
            float baseSpeed = defaultBaseSpeed;
            float perTileBase = defaultPerTileInterceptBase;
            float fuelMultiplier = defaultFuelMultiplier;
            if (CombatDetectionSystem.Instance != null && CombatDetectionSystem.Instance.combatConfig != null)
            {
                var cfg = CombatDetectionSystem.Instance.combatConfig;
                // 尝试使用配置，但保持向后兼容
                baseSpeed = cfg.transportBaseSpeed > 0 ? cfg.transportBaseSpeed : baseSpeed;
                perTileBase = cfg.transportPerTileInterceptBase > 0 ? cfg.transportPerTileInterceptBase : perTileBase;
                fuelMultiplier = cfg.transportFuelMultiplier > 0 ? cfg.transportFuelMultiplier : fuelMultiplier;
            }

            if (!transport.HasFuelForTiles(Mathf.CeilToInt(tiles * fuelMultiplier)))
            {
                Debug.LogWarning("运输燃料不足，取消发射。");
                activeTransports.Remove(transport);
                removedFromRegistry = true;
                Destroy(transport.gameObject);
                yield break;
            }

            MapGrid grid = FindObjectOfType<MapCaptureSystem>()?.mapGrid;
            if (grid == null && CombatDetectionSystem.Instance != null)
            {
                grid = new MapGrid(64);
            }

            // 如果存在载荷，接近最终格子时尝试预占投放位置
            List<Vector2Int> reservedPositionsForThisTransport = null;

            // 沿路径移动
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 start = new Vector3(path[i - 1].x, 0f, path[i - 1].y);
                Vector3 end = new Vector3(path[i].x, 0f, path[i].y);
                float t = 0f;
                float speed = baseSpeed * Mathf.Max(0.01f, transport.flySpeedMultiplier); // 世界单位/秒（可配置基准）
                float dist = Vector3.Distance(start, end);
                float duration = dist / Mathf.Max(0.0001f, speed);
                while (t < duration)
                {
                    if (transport == null) yield break; // 安全检查
                    transport.transform.position = Vector3.Lerp(start, end, t / duration);
                    transport.worldPosition = transport.transform.position;
                    t += Time.deltaTime;
                    yield return null;
                }
                if (transport == null) yield break;
                transport.transform.position = end;
                transport.worldPosition = end;

                // 消耗该格的燃料
                int fuelTiles = Mathf.CeilToInt(1 * fuelMultiplier);
                transport.ConsumeFuelForTiles(fuelTiles);

                // 每格拦截：使用该格的局部风险值替代路径平均
                float tileRisk = 0f;
                try
                {
                    tileRisk = AntiAirEvaluator.CalculateAntiAirRisk(grid, path[i], AntiAirEvaluator.defaultRadius, transport.teamId);
                }
                catch { tileRisk = 0f; }

                // 将每格风险映射为拦截概率（从配置中读取，如没有则使用兼容乘数）
                float perTileIntercept = 0f;
                if (interceptConfig != null)
                {
                    perTileIntercept = interceptConfig.EvaluateProbability(tileRisk);
                }
                else
                {
                    perTileIntercept = Mathf.Clamp01(Mathf.Pow(tileRisk, 1.0f) * perTileBase);
                }

                // 若进入该格被判定拦截，则处理拦截流程
                if (UnityEngine.Random.value < perTileIntercept)
                {
                    // 被拦截
                    Debug.LogFormat("FleetTransportSystem: {0} 在附近被拦截 {1} (tileRisk={2:F2}, perTileIntercept={3:F2})", transport.unitId, path[i], tileRisk, perTileIntercept);
                    var onDestroyed = OnTransportDestroyed;
                    try { onDestroyed?.Invoke(transport, path[i]); } catch (Exception e) { Debug.LogWarning("OnTransportDestroyed 回调抛出异常: " + e.Message); }
                    activeTransports.Remove(transport);
                    removedFromRegistry = true;

                    // 清理载荷（若有）
                    if (payloads.ContainsKey(transport)) payloads.Remove(transport);

                    Destroy(transport.gameObject);
                    yield break;
                }

                // 如果我们将进入最后一个格子并且存在载荷，则预占投放位置
                if (i == path.Count - 1 && payloads.ContainsKey(transport))
                {
                    var list = payloads[transport];
                    // 计算投放位置并进行预占位
                    reservedPositionsForThisTransport = TryReserveDropPositions(grid, path[i], list.Count, dropSearchRadius, transport, reservationDuration);
                }
            }

            // 到达 - 如果存在载荷则在目标处生成（散开投放）
            Vector2Int target = path[path.Count - 1];

            if (payloads.ContainsKey(transport))
            {
                var list = payloads[transport];
                // 确定最终投放位置：优先使用已预占的位置（如果可用）
                List<Vector2Int> dropPositions = new List<Vector2Int>();
                if (reservedPositionsForThisTransport != null && reservedPositionsForThisTransport.Count >= list.Count)
                {
                    dropPositions.AddRange(reservedPositionsForThisTransport);
                }
                else
                {
                    dropPositions = GetAvailableDropPositions(grid, target, list.Count, dropSearchRadius, transport.canLand);
                }

                // 原子性地确认所选的预占位
                if (reservedPositionsForThisTransport != null && reservedPositionsForThisTransport.Count > 0)
                {
                    // 确认
                    ConfirmReservations(transport.unitId, reservedPositionsForThisTransport, grid);
                }

                // 带延迟与动画生成载荷
                for (int idx = 0; idx < list.Count; idx++)
                {
                    var prefab = list[idx];
                    if (prefab == null) continue;
                    Vector2Int dropPos = (idx < dropPositions.Count) ? dropPositions[idx] : target;
                    StartCoroutine(DelayedSpawnAndAnimate(prefab, transport.transform.position, dropPos, transport.teamId, transport.unitId, idx * dropDelayPerUnit));
                }

                // 在调度生成后，释放该 transport 拥有的任何未确认预占位
                ReleaseReservationsByOwner(transport.unitId);

                payloads.Remove(transport);
            }

            var onArrived = OnTransportArrived;
            try { onArrived?.Invoke(transport, target); } catch (Exception e) { Debug.LogWarning("OnTransportArrived 回调抛出异常: " + e.Message); }
            if (activeTransports.Contains(transport)) { activeTransports.Remove(transport); removedFromRegistry = true; }
            Debug.LogFormat("FleetTransportSystem: 运输到达 {0}", target);
        }
        catch (Exception ex)
        {
            Debug.LogError("运输协程异常: " + ex.Message);
        }
        finally
        {
            if (!removedFromRegistry && transport != null && activeTransports.Contains(transport))
            {
                activeTransports.Remove(transport);
            }
        }
    }

    /// <summary>
    /// 延迟生成并执行投放动画的辅助协程
    /// 参数说明：
    /// - prefab: 要生成的预制体
    /// - fromWorld: 运输机当前位置（世界坐标）
    /// - dropPos: 目标格子坐标（tile）
    /// - teamId: 生成单位的阵营标识
    /// - transportId: 发起运输的 transport 单位 id（用于日志/预占位清理）
    /// - delay: 在开始动画前的延迟（秒）
    /// 行为：会在延迟后播放投放音效/特效，执行一段插值动画，然后在目标处生成对象，设置 Unit/ GameEntity 字段并尝试触发占领逻辑（如果 MapCaptureSystem 可用）
    /// </summary>
    private IEnumerator DelayedSpawnAndAnimate(GameObject prefab, Vector3 fromWorld, Vector2Int dropPos, string teamId, string transportId, float delay)
    {
        if (prefab == null) yield break;

        // 初期延迟
        if (delay > 0f) yield return new WaitForSeconds(delay);

        // 播放投放音效与特效（如果配置了）
        if (dropSound != null)
        {
            AudioSource.PlayClipAtPoint(dropSound, fromWorld);
        }
        if (dropEffectPrefab != null)
        {
            var fx = Instantiate(dropEffectPrefab, fromWorld, Quaternion.identity);
            // 尝试自动销毁特效（若存在粒子系统）
            var ps = fx.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                Destroy(fx, ps.main.duration + ps.main.startLifetime.constantMax);
            }
            else
            {
                Destroy(fx, 3f);
            }
        }

        // 计算目标世界坐标
        Vector3 dropWorld = new Vector3(dropPos.x, 0f, dropPos.y);

        // 执行动画（从运输机当前位置到目标位置）
        float animDur = Mathf.Max(0.0001f, dropAnimationDuration);
        float t = 0f;
        while (t < animDur)
        {
            float u = dropEase != null ? dropEase.Evaluate(t / animDur) : (t / animDur);
            Vector3 current = Vector3.Lerp(fromWorld, dropWorld, u);
            // 可选：在投放过程中显示一个移动的特效（此处不额外创建），只是让帧等待
            t += Time.deltaTime;
            yield return null;
        }

        // 生成对象（优先使用对象池）
        GameObject created = null;
        if (ObjectPool.Instance != null && ObjectPool.Instance.CanSpawn(prefab))
        {
            created = ObjectPool.Instance.Spawn(prefab, dropWorld, Quaternion.identity);
        }
        else
        {
            created = Instantiate(prefab, dropWorld, Quaternion.identity);
        }

        if (created == null) yield break;

        // 设置生成对象的单位/实体属性（若存在）
        var unitComp = created.GetComponent<Unit>();
        var ge = created.GetComponent<GameEntity>();
        if (unitComp != null)
        {
            // 设置阵营与位置
            unitComp.teamId = teamId;
            unitComp.worldPosition = dropWorld;
            unitComp.gridPosition = dropPos;
            // 尝试为生成单位分配唯一 id
            if (string.IsNullOrEmpty(unitComp.unitId)) unitComp.unitId = "spawn_" + System.Guid.NewGuid().ToString("N");

            Debug.LogFormat("FleetTransportSystem: 已生成载荷单位 {0} 于 {1}", unitComp.unitId, dropPos);
        }
        else if (ge != null)
        {
            // 对于非 Unit 的 GameEntity（例如建筑），设置归属
            ge.owner = ge.owner; // 保持现状（若需要可在此设置 owner）
        }

        // 如果存在 MapCaptureSystem，则尝试触发空中占领（仅当格子允许时）
        var mcs = FindObjectOfType<MapCaptureSystem>();
        if (mcs != null)
        {
            try
            {
                // 如果目标 tile 允许空中占领，尝试开始占领（使用 Air 来源）
                mcs.TryBeginCapture(dropPos, teamId, MapCaptureSystem.CaptureSource.Air, -1f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("FleetTransportSystem: 在尝试触发 MapCaptureSystem 占领时出错: " + e.Message);
            }
        }

        yield break;
    }

    // 公共测试接口
    public List<Vector2Int> GetReservedPositions()
    {
        return new List<Vector2Int>(reservations.Keys);
    }

    public bool IsReserved(Vector2Int pos)
    {
        return reservations.ContainsKey(pos);
    }

    // persistence helpers
    private string reservationsFilePath => Path.Combine(Application.persistentDataPath, "fleet_reservations.json");

    [Serializable]
    private class ReservationDTO { public int x; public int y; public string owner; public float expiry; public bool confirmed; }
    [Serializable]
    private class ReservationsSnapshot { public List<ReservationDTO> items = new List<ReservationDTO>(); }

    private void SaveReservationsToDisk()
    {
        try
        {
            var snap = new ReservationsSnapshot();
            lock (reservationLock)
            {
                foreach (var kv in reservations)
                {
                    snap.items.Add(new ReservationDTO { x = kv.Key.x, y = kv.Key.y, owner = kv.Value.owner, expiry = kv.Value.expiry, confirmed = kv.Value.confirmed });
                }
            }
            var json = JsonUtility.ToJson(snap);
            File.WriteAllText(reservationsFilePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("FleetTransportSystem: 保存预占位到磁盘失败: " + e.Message);
        }
    }

    private void LoadReservationsFromDisk()
    {
        try
        {
            if (!File.Exists(reservationsFilePath)) return;
            var json = File.ReadAllText(reservationsFilePath);
            var snap = JsonUtility.FromJson<ReservationsSnapshot>(json);
            if (snap == null || snap.items == null) return;
            lock (reservationLock)
            {
                reservations.Clear();
                foreach (var it in snap.items)
                {
                    var key = new Vector2Int(it.x, it.y);
                    // 忽略过期的条目
                    if (it.expiry <= Time.time) continue;
                    reservations[key] = new Reservation { owner = it.owner, expiry = it.expiry, confirmed = it.confirmed };
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("FleetTransportSystem: 从磁盘加载预占位失败: " + e.Message);
        }
    }

    // modify methods to call SaveReservationsToDisk after mutating reservations
    private List<Vector2Int> TryReserveDropPositions(MapGrid grid, Vector2Int center, int needed, int radius, Unit transport, float duration)
    {
        var result = new List<Vector2Int>();
        if (grid == null) return result;

        var candidates = GetAvailableDropPositions(grid, center, Mathf.Max(needed*2, 8), radius, transport.canLand);

        lock (reservationLock)
        {
            foreach (var p in candidates)
            {
                var t = grid.GetTile(p.x, p.y);
                if (t == null) continue;
                if (t.isOccupied || t.tileType == MapGrid.TileType.Unbuildable) continue;

                if (reservations.TryGetValue(p, out var rc))
                {
                    if (rc.expiry <= Time.time) { reservations.Remove(p); }
                    else continue;
                }

                reservations[p] = new Reservation { owner = transport.unitId, expiry = Time.time + duration, confirmed = false };
                result.Add(p);
                if (result.Count >= needed) break;
            }
            // persist after claiming
            SaveReservationsToDisk();
        }
        return result;
    }

    private int ConfirmReservations(string ownerId, List<Vector2Int> positions, MapGrid grid)
    {
        int confirmed = 0;
        lock (reservationLock)
        {
            foreach (var p in positions)
            {
                if (reservations.TryGetValue(p, out var rc))
                {
                    if (rc.owner == ownerId)
                    {
                        rc.confirmed = true;
                        reservations[p] = rc;
                        var tile = grid?.GetTile(p.x, p.y);
                        if (tile != null) tile.isOccupied = true;
                        confirmed++;
                    }
                }
            }
            SaveReservationsToDisk();
        }
        return confirmed;
    }

    private void ReleaseReservationsByOwner(string ownerId)
    {
        lock (reservationLock)
        {
            var toRemove = new List<Vector2Int>();
            foreach (var kv in reservations)
            {
                if (kv.Value.owner == ownerId && !kv.Value.confirmed)
                {
                    toRemove.Add(kv.Key);
                }
            }
            foreach (var p in toRemove)
            {
                reservations.Remove(p);
            }
            SaveReservationsToDisk();
        }
    }

    private void CleanupExpiredReservations()
    {
        var now = Time.time;
        lock (reservationLock)
        {
            var expired = new List<Vector2Int>();
            foreach (var kv in reservations)
            {
                if (kv.Value.expiry <= now)
                {
                    if (!kv.Value.confirmed) expired.Add(kv.Key);
                }
            }
            foreach (var p in expired)
            {
                reservations.Remove(p);
            }
            if (expired.Count > 0) SaveReservationsToDisk();
        }

        // 示例：移除已失效的运输
        activeTransports.RemoveAll(t => t == null);
    }

    /// <summary>
    /// 在目标周围搜索可放置的 drop 点（优先返回允许地面降落的格子，如果 transportCanLand==false 则返回空中可通过格子）
    /// </summary>
    private List<Vector2Int> GetAvailableDropPositions(MapGrid grid, Vector2Int center, int needed, int radius, bool transportCanLand)
    {
        var results = new List<Vector2Int>();
        if (grid == null)
        {
            // 如果没有 grid，退回到中心点重复放
            for (int i = 0; i < needed; i++) results.Add(center);
            return results;
        }

        // BFS 按距离优先收集候选格子
        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(center);
        visited.Add(center);

        while (queue.Count > 0 && results.Count < needed)
        {
            var p = queue.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) == 0) continue; // skip center processed separately
                    var np = new Vector2Int(p.x + dx, p.y + dy);
                    if (visited.Contains(np)) continue;
                    visited.Add(np);
                    var t = grid.GetTile(np.x, np.y);
                    if (t == null) continue;

                    // 跳过无效格子
                    if (t.isOccupied || t.tileType == MapGrid.TileType.Unbuildable) continue;

                    // 地面投放要求 noLanding == false
                    if (transportCanLand)
                    {
                        if (!t.noLanding)
                        {
                            results.Add(np);
                            if (results.Count >= needed) break;
                        }
                    }
                    else
                    {
                        // 空投优先 airPassable 为 true 的格子
                        if (t.airPassable || !t.noLanding)
                        {
                            results.Add(np);
                            if (results.Count >= needed) break;
                        }
                    }

                    // enqueue neighbors if within radius bounds
                    if (Mathf.Abs(np.x - center.x) <= radius && Mathf.Abs(np.y - center.y) <= radius)
                    {
                        queue.Enqueue(np);
                    }
                }
                if (results.Count >= needed) break;
            }
        }

        // 如果收集不足，补充中心点或重复
        while (results.Count < needed)
        {
            results.Add(center);
        }

        return results;
    }

    /// <summary>
    /// 取消所有正在执行的运输（强制销毁所有 transport 实例）
    /// </summary>
    public void CancelAllTransports()
    {
        foreach (var t in new List<Unit>(activeTransports))
        {
            if (t != null) Destroy(t.gameObject);
        }
        activeTransports.Clear();
        payloads.Clear();
    }
}

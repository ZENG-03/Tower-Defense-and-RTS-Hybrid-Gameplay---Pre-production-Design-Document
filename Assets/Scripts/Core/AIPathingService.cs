using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// AI 路径服务：封装寻路、路径推进与阻塞检测重算
    /// - 提供给 AIBehaviorController 使用，独立维护单位路径队列与阻塞检测数据
    /// - 支持外部查询与取消路径
    /// </summary>
    public class AIPathingService
    {
        private readonly PathfindingAStar pathfinder = new PathfindingAStar();
        private readonly Dictionary<Unit, Queue<Vector3>> unitPaths = new();
        private readonly Dictionary<Unit, PathTrack> trackData = new();
        private MapGrid grid;
        private AIBehaviorTuning tuning;
        // 世界坐标 <-> 网格坐标 映射可配置，默认为 RoundToInt(x,z)
        public System.Func<Vector3, Vector2Int> WorldToGrid { get; set; }
        public System.Func<Vector2Int, Vector3> GridToWorld { get; set; }
        private const float WAYPOINT_REACH = 0.15f;

        private class PathTrack
        {
            public Vector3 lastPos;
            public float lastProgressTime;
            public float stuckAccum; // 累计无显著进展时间
        }
        private int repathAttempts = 0; // 重算次数统计
        public int ActivePathCount => unitPaths.Count;
        public int RepathAttempts => repathAttempts;

        // 公开当前使用的网格（可能为空）
        public MapGrid Grid => grid;
        // 公开 tuning 引用（仅读）
        public AIBehaviorTuning Tuning => tuning;

        public void SetGridMapping(System.Func<Vector3, Vector2Int> worldToGrid, System.Func<Vector2Int, Vector3> gridToWorld)
        {
            WorldToGrid = worldToGrid;
            GridToWorld = gridToWorld;
        }

        public void Initialize(MapGrid g, AIBehaviorTuning t)
        {
            grid = g; tuning = t;
            // 默认转换
            if (WorldToGrid == null)
                WorldToGrid = (v) => new Vector2Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.z));
            if (GridToWorld == null)
                GridToWorld = (gv) => new Vector3(gv.x, 0f, gv.y);
        }

        public void IssuePath(Unit unit, Vector3 target)
        {
            if (unit == null) return;
            if (grid == null)
            {
                unit.SetTarget(target);
                return;
            }
            Vector2Int start = WorldToGrid(unit.transform.position);
            Vector2Int end = WorldToGrid(target);
            var path = pathfinder.FindPath(grid, start, end, unit);
            if (path == null || path.Count == 0)
            {
                unit.SetTarget(target); return;
            }
            var q = new Queue<Vector3>();
            foreach (var p in path)
            {
                Vector3 world = GridToWorld(p);
                // preserve unit y
                q.Enqueue(new Vector3(world.x, unit.transform.position.y, world.z));
            }
            unitPaths[unit] = q;
            if (!trackData.ContainsKey(unit)) trackData[unit] = new PathTrack { lastPos = unit.transform.position, lastProgressTime = Time.time };
            unit.SetTarget(q.Peek());
        }

        // 取消某单位的路径（例如单位死亡或被中断）
        public void CancelPath(Unit unit)
        {
            if (unit == null) return;
            unitPaths.Remove(unit);
            trackData.Remove(unit);
        }

        // 获取单位当前路径点数（队列长度），用于外部调试/显示
        public int GetPathPointCount(Unit unit)
        {
            if (unit == null) return 0;
            if (unitPaths.TryGetValue(unit, out var q)) return q.Count;
            return 0;
        }

        public void Update()
        {
            if (unitPaths.Count == 0) return;
            List<Unit> finished = new();
            foreach (var kv in unitPaths)
            {
                var u = kv.Key; var q = kv.Value;
                if (u == null || u.currentHealth <= 0) { finished.Add(u); continue; }
                if (q.Count == 0) { finished.Add(u); continue; }
                var wp = q.Peek();
                float dist = Vector3.Distance(u.transform.position, wp);
                if (dist <= WAYPOINT_REACH)
                {
                    q.Dequeue();
                    if (q.Count == 0) { finished.Add(u); continue; }
                    wp = q.Peek();
                }
                if (!u.IsMoving) u.SetTarget(wp);

                // 阻塞检测
                if (trackData.TryGetValue(u, out var td))
                {
                    float moved = Vector3.Distance(u.transform.position, td.lastPos);
                    float minProgress = tuning != null ? tuning.pathStuckMinProgress : 0.2f;
                    float stuckTime = tuning != null ? tuning.pathStuckTime : 2.5f;
                    float repathCD = tuning != null ? tuning.pathRepathCooldown : 1f;
                    if (moved >= minProgress)
                    {
                        td.lastPos = u.transform.position;
                        td.lastProgressTime = Time.time;
                        td.stuckAccum = 0f;
                    }
                    else
                    {
                        td.stuckAccum = Time.time - td.lastProgressTime;
                        if (td.stuckAccum >= stuckTime)
                        {
                            // 尝试重算一次
                            td.lastProgressTime = Time.time + repathCD; // 加冷却防止频繁重算
                            RepathHead(u, q.Count > 0 ? q.ToArray()[q.Count - 1] : u.transform.position);
                        }
                    }
                }
            }
            foreach (var u in finished)
            {
                unitPaths.Remove(u); trackData.Remove(u);
            }
        }

        private void RepathHead(Unit u, Vector3 finalTarget)
        {
            repathAttempts++;
            IssuePath(u, finalTarget); // 直接重新规划即可
        }
    }
}

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq; // 新增：用于排序与筛选

namespace TD_RTS.Core
{
    /// <summary>
    /// AI行为控制器
    /// 负责AI的智能决策和行为状态管理
    /// </summary>
    public class AIBehaviorController : MonoBehaviour
    {
        public enum AIState
        {
            Development,    // 发展期：建造基础设施
            Defensive,      // 防御期：巩固防线
            Aggressive,     // 进攻期：主动攻击
            Expansion,      // 扩张期：占领中立建筑
            Emergency       // 紧急期：全力应对危机
        }
        
        [Header("难度配置")] public float resourceMultiplier = 1.2f;  // 资源加成
        public float productionSpeedMultiplier = 1.3f;  // 生产效率加成
        public float decisionInterval = 3f;  // 决策周期（秒）
        
        [Header("AI行为参数")] public float aggressionLevel = 0.5f;        // 进攻倾向 (0-1)
        public float economyFocus = 0.6f;           // 经济发展权重
        public float expansionPriority = 0.4f;     // 扩张优先级
        
        private AIState currentState;
        private float stateTimer;
        private float nextDecisionTime;
        
        // 缓存引用
        private ResourceManager resourceManager;
        private BuildingManagerBehaviour buildingManager;
        private UnitManager unitManager;
        private TerrainManager terrainManager;
        
        public static AIBehaviorController Instance { get; private set; }
        
        // =============== 新增：进攻编组与维修管理配置 ===============
        [Header("进攻行为配置")]
        [Tooltip("最小同时进攻的战斗单位数量")] public int minAttackForce = 6;
        [Tooltip("进攻冷却（秒），防止频繁重复下达")] public float attackCooldown = 25f;
        [Tooltip("进攻集结半径（在目标附近随机散开半径）")] public float attackSpreadRadius = 4f;
        [Tooltip("进攻前如单位分散：允许的最大平均距离 (超过则先向集结点靠拢)")] public float regroupDistanceThreshold = 12f;
        private float lastAttackTime = -999f;

        [Header("维修行为配置")]
        [Tooltip("给一个受损建筑分配的最大工程师数（防止过度堆叠）")] public int maxEngineersPerBuilding = 2;
        [Tooltip("工程师与建筑的触发维修距离")] public float repairStartDistance = 1.5f;
        [Tooltip("每次重新分配维修的最短间隔（秒）")] public float repairReassignInterval = 5f;
        private float lastRepairAssignTime = -999f;

        // 工程师 -> 建筑 分配表
        private readonly Dictionary<Unit, Building> engineerAssignments = new();
        // 建筑 -> 已分配工程师列表 (便于限制数量)
        private readonly Dictionary<Building, List<Unit>> buildingEngineerMap = new();

        // 缓存一个简单的进攻目标（可用于观察）
        private Object currentAttackTarget; // Building 或 Unit

        // 新增：外部配置 ScriptableObject
        public AIBehaviorTuning tuning;
        // 攻击波状态追踪
        private bool attackWaveActive = false;
        private bool attackWaveRetreating = false;
        private readonly List<Unit> attackWaveUnits = new();
        private float attackWaveInitialHP = 0f;
        private int attackWaveInitialCount = 0;
        private float nextTargetRefreshTime = 0f;
        private float currentAttackCooldown; // 动态冷却（可被撤退扩展）

        // 寻路相关：外部可在 Inspector 赋值（若为空则走直线）
        public MapGrid mapGrid; // 网格引用（可选）
        private AIPathingService pathService = new AIPathingService(); // 使用独立路径服务
        // 原 unitPaths/path 跟踪保留但不再使用（逐步迁移）
        private readonly Dictionary<Unit, Queue<Vector3>> unitPaths = new();
        private const float WAYPOINT_REACH_DIST = 0.15f;
        private float lastRegroupCheck = 0f;
        private float lastHPCheck = 0f;
        private enum PostRetreatState { None, Recovering };
        private PostRetreatState postRetreatState = PostRetreatState.None;
        // 事件驱动：监听单位死亡，减少每帧扫描
        private bool subscribedEvents = false;

        // 事件日志与调试数据 ==================================================
        // 新增：日志类别，用于在 HUD 中筛选与导出
        public enum LogCategory { Info, Warning, Error, AIState, Pathing, Combat, System }

        // 结构化日志条目，包含时间、类别与消息
        [System.Serializable]
        public struct LogEntry
        {
            public System.DateTime time;
            public LogCategory category;
            public string message;
            public LogEntry(System.DateTime t, LogCategory c, string m) { time = t; category = c; message = m; }
            public override string ToString() => $"[{time:HH:mm:ss}] [{category}] {message}";
        }

        private readonly List<LogEntry> eventLog = new();
        private readonly List<(Vector3 pos, float score)> buildScoreSamples = new();
        private readonly List<Vector3> captureFormationPreview = new();
        // 暴露结构化条目与兼容的字符串接口
        public System.Collections.Generic.IReadOnlyList<LogEntry> EventLogEntries => eventLog;
        public System.Collections.Generic.IReadOnlyList<string> EventLog => eventLog.Select(e => e.ToString()).ToList();
        void AddEvent(string msg, LogCategory category = LogCategory.Info)
        {
            if (tuning != null && !tuning.enableEventLog) return;
            eventLog.Add(new LogEntry(System.DateTime.Now, category, msg));
            int max = tuning != null ? tuning.maxEventLogEntries : 80;
            if (eventLog.Count > max) eventLog.RemoveRange(0, eventLog.Count - max);
        }
        void RecordBuildSample(Vector3 pos, float score)
        {
            if (tuning == null || !tuning.enableGizmos) return;
            buildScoreSamples.Add((pos, score));
            int max = tuning.maxGizmoPoints;
            if (buildScoreSamples.Count > max) buildScoreSamples.RemoveRange(0, buildScoreSamples.Count - max);
        }
        void RecordCaptureFormation(List<Vector3> pts)
        {
            if (tuning == null || !tuning.enableGizmos) return;
            captureFormationPreview.Clear();
            if (pts != null) captureFormationPreview.AddRange(pts);
        }

        private void Awake()
        {
            if (Instance == null) Instance = this; else Destroy(gameObject);
        }
        
        private void Start()
        {
            // 获取管理器引用
            resourceManager = ResourceManager.Instance;
            buildingManager = BuildingManagerBehaviour.Instance;
            unitManager = UnitManager.Instance;
            terrainManager = TerrainManager.Instance;

            // 初始化AI状态
            currentState = AIState.Development;
            nextDecisionTime = Time.time + decisionInterval;
            currentAttackCooldown = tuning != null ? tuning.attackCooldown : attackCooldown;
            if (tuning != null)
            {
                // 将 inspector 基础参数覆盖为 tuning 值（保持兼容）
                minAttackForce = tuning.minAttackForce;
                attackCooldown = tuning.attackCooldown; // 基础值
                regroupDistanceThreshold = tuning.regroupDistanceThreshold;
                attackSpreadRadius = tuning.attackSpreadRadius;
                repairReassignInterval = tuning.repairReassignInterval;
                maxEngineersPerBuilding = tuning.maxEngineersPerBuilding;
                repairStartDistance = tuning.repairStartDistance;
            }
            if(mapGrid!=null) pathService.Initialize(mapGrid, tuning);
            // 同步 AIManager 推荐进攻规模（若存在）
            if(AIManager.Instance!=null)
            {
                int rec = AIManager.Instance.GetRecommendedAttackForce();
                minAttackForce = Mathf.Max(minAttackForce, rec);
                if(tuning!=null) tuning.minAttackForce = minAttackForce; // 回写便于调试查看
            }
        }
        
        private void Update()
        {
            if (Time.time >= nextDecisionTime)
            {
                MakeStrategicDecision();
                nextDecisionTime = Time.time + decisionInterval;
            }
            ExecuteCurrentState();
            // 维护维修任务
            ProcessRepairAssignments();

            if (attackWaveActive && !attackWaveRetreating)
            {
                EvaluateAttackWave();
                RefreshAttackTargetIfNeeded();
                SampleSurvivalHistory(tuning!=null? tuning.hpCheckInterval:1.5f);
            }
            if(AIManager.Instance!=null && Time.frameCount % 120 == 0) // 约每2秒同步一次
            {
                int rec = AIManager.Instance.GetRecommendedAttackForce();
                if(rec>minAttackForce){ minAttackForce = rec; if(tuning!=null) tuning.minAttackForce = rec; }
            }
        }
        private void LateUpdate(){ pathService.Update(); HandlePostRetreatRecovery(); }

        /// <summary>
        /// 做出战略决策
        /// </summary>
        void MakeStrategicDecision()
        {
            // 评估战场态势
            float playerThreat = EvaluatePlayerThreat();
            float resourceAdvantage = EvaluateResourceAdvantage();
            float territoryControl = EvaluateTerritoryControl();
            
            Debug.Log($"AI态势评估 - 玩家威胁:{playerThreat:F2}, 资源优势:{resourceAdvantage:F2}, 领土控制:{territoryControl:F2}");
            
            // 根据态势选择行为状态
            if (playerThreat > 0.8f)
                TransitionToState(AIState.Emergency);
            else if (resourceAdvantage > 0.6f && territoryControl > 0.5f)
                TransitionToState(AIState.Aggressive);
            else if (territoryControl < 0.3f)
                TransitionToState(AIState.Expansion);
            else if (playerThreat > 0.4f)
                TransitionToState(AIState.Defensive);
            else
                TransitionToState(AIState.Development);
        }
        
        /// <summary>
        /// 执行当前状态的行为
        /// </summary>
        void ExecuteCurrentState()
        {
            switch (currentState)
            {
                case AIState.Development:
                    ExecuteDevelopment();
                    break;
                case AIState.Defensive:
                    ExecuteDefensive();
                    break;
                case AIState.Aggressive:
                    ExecuteAggressive();
                    break;
                case AIState.Expansion:
                    ExecuteExpansion();
                    break;
                case AIState.Emergency:
                    ExecuteEmergency();
                    break;
            }
        }
        
        /// <summary>
        /// 发展期行为
        /// </summary>
        void ExecuteDevelopment()
        {
            // 优先建造基础设施
            if (ShouldBuildInfrastructure())
            {
                BuildInfrastructure();
            }
            
            // 建造生产建筑
            if (ShouldBuildProduction())
            {
                BuildProductionBuildings();
            }
            
            // 生产基础单位
            if (ShouldProduceUnits())
            {
                ProduceBasicUnits();
            }
        }
        
        /// <summary>
        /// 防御期行为
        /// </summary>
        void ExecuteDefensive()
        {
            // 建造防御建筑
            if (ShouldBuildDefense())
            {
                BuildDefensiveBuildings();
            }
            
            // 修理受损建筑
            if (ShouldRepairBuildings())
            {
                RepairBuildings();
            }
            
            // 生产防御单位
            if (ShouldProduceDefensiveUnits())
            {
                ProduceDefensiveUnits();
            }
        }
        
        /// <summary>
        /// 进攻期行为
        /// </summary>
        void ExecuteAggressive()
        {
            // 生产攻击单位
            if (ShouldProduceAttackUnits())
            {
                ProduceAttackUnits();
            }
            
            // 发起攻击
            if (ShouldLaunchAttack())
            {
                LaunchCoordinatedAttack();
            }
            
            // 占领中立建筑
            if (ShouldCaptureNeutralBuildings())
            {
                CaptureNeutralBuildings();
            }
        }
        
        /// <summary>
        /// 扩张期行为
        /// </summary>
        void ExecuteExpansion()
        {
            // 优先占领中立建筑
            if (ShouldCaptureNeutralBuildings())
            {
                CaptureNeutralBuildings();
            }
            
            // 建造前哨站
            if (ShouldBuildOutposts())
            {
                BuildOutposts();
            }
            
            // 生产侦察单位
            if (ShouldProduceScoutUnits())
            {
                ProduceScoutUnits();
            }
        }
        
        /// <summary>
        /// 紧急期行为
        /// </summary>
        void ExecuteEmergency()
        {
            // 全力防御
            if (ShouldBuildDefense())
            {
                BuildDefensiveBuildings();
            }
            
            // 紧急生产
            if (ShouldProduceEmergencyUnits())
            {
                ProduceEmergencyUnits();
            }
            
            // 修理所有建筑
            if (ShouldRepairBuildings())
            {
                RepairAllBuildings();
            }
        }
        
        /// <summary>
        /// 转换状态
        /// </summary>
        void TransitionToState(AIState newState)
        {
            if (currentState != newState)
            {
                Debug.Log($"AI状态转换: {currentState} -> {newState}");
                currentState = newState;
                stateTimer = 0f;
            }
        }
        
        /// <summary>
        /// 评估玩家威胁
        /// </summary>
        float EvaluatePlayerThreat()
        {
            if (unitManager == null) return 0f;
            
            var playerUnits = unitManager.GetPlayerUnits();
            var aiUnits = unitManager.GetAIUnits();
            
            if (aiUnits.Count == 0) return 1f; // 没有AI单位，威胁最大
            
            float unitRatio = (float)playerUnits.Count / aiUnits.Count;
            return Mathf.Clamp01(unitRatio);
        }
        
        /// <summary>
        /// 评估资源优势
        /// </summary>
        float EvaluateResourceAdvantage()
        {
            if (resourceManager == null) return 0f;
            
            int aiGold = resourceManager.GetAIGold();
            int playerGold = resourceManager.GetPlayerGold();
            
            if (playerGold == 0) return 1f; // 玩家没有资源，优势最大
            
            float resourceRatio = (float)aiGold / playerGold;
            return Mathf.Clamp01(resourceRatio);
        }
        
        /// <summary>
        /// 评估领土控制
        /// </summary>
        float EvaluateTerritoryControl()
        {
            if (buildingManager == null) return 0f;
            
            var aiBuildings = buildingManager.GetAIBuildings();
            var playerBuildings = buildingManager.GetPlayerBuildings();
            
            int totalBuildings = aiBuildings.Count + playerBuildings.Count;
            if (totalBuildings == 0) return 0.5f; // 没有建筑，中性
            
            return (float)aiBuildings.Count / totalBuildings;
        }
        
        // 各种行为判断方法
        bool ShouldBuildInfrastructure()
        {
            if (buildingManager == null) return false;
            
            var aiBuildings = buildingManager.GetAIBuildings();
            int powerPlantCount = 0;
            int resourceDepotCount = 0;
            
            foreach (var building in aiBuildings)
            {
                if (building.buildingType == Building.BuildingType.Headquarters) powerPlantCount++;
                // 这里可以添加其他基础设施类型的检查
            }
            
            return powerPlantCount < 2; // 需要至少2个发电厂
        }
        
        bool ShouldBuildProduction()
        {
            if (buildingManager == null) return false;
            
            var aiBuildings = buildingManager.GetAIBuildings();
            int barracksCount = 0;
            int factoryCount = 0;
            
            foreach (var building in aiBuildings)
            {
                if (building.buildingType == Building.BuildingType.Barracks) barracksCount++;
                if (building.buildingType == Building.BuildingType.Factory) factoryCount++;
            }
            
            return barracksCount < 2 || factoryCount < 1; // 需要更多生产建筑
        }
        
        bool ShouldBuildDefense()
        {
            if (buildingManager == null) return false;
            
            var aiBuildings = buildingManager.GetAIBuildings();
            int defenseCount = 0;
            
            foreach (var building in aiBuildings)
            {
                if (building.buildingType == Building.BuildingType.CannonTower || 
                    building.buildingType == Building.BuildingType.AAGun)
                {
                    defenseCount++;
                }
            }
            
            return defenseCount < 3; // 需要更多防御建筑
        }
        
        bool ShouldProduceUnits()
        {
            if (unitManager == null) return false;
            
            var aiUnits = unitManager.GetAIUnits();
            return aiUnits.Count < 10; // 单位数量不足
        }
        
        bool ShouldCaptureNeutralBuildings()
        {
            // 查找中立建筑
            var buildings = FindObjectsOfType<Building>();
            foreach (var building in buildings)
            {
                if (building.owner == GameEntity.Owner.Neutral)
                {
                    return true;
                }
            }
            return false;
        }
        
        // 行为执行方法
        void BuildInfrastructure()
        {
            Debug.Log("AI: 建造基础设施");
            if (buildingManager == null) return;
            var aiBase = buildingManager.GetAIBase();
            var pos = aiBase != null ? aiBase.transform.position + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)) : Vector3.zero;
            CanAffordAndBuild(Building.BuildingType.ResourcePoint, pos);
        }
        
        void BuildProductionBuildings()
        {
            Debug.Log("AI: 建造生产建筑");
            if (buildingManager == null) return;
            var aiBase = buildingManager.GetAIBase();
            var pos = aiBase != null ? aiBase.transform.position + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)) : Vector3.zero;
            var type = Random.value > 0.5f ? Building.BuildingType.Barracks : Building.BuildingType.Factory;
            CanAffordAndBuild(type, pos);
        }
        
        void BuildDefensiveBuildings()
        {
            Debug.Log("AI: 建造防御建筑");
            if (buildingManager == null) return;
            var aiBase = buildingManager.GetAIBase();
            var pos = aiBase != null ? aiBase.transform.position + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f)) : Vector3.zero;
            var type = Random.value > 0.5f ? Building.BuildingType.CannonTower : Building.BuildingType.AAGun;
            CanAffordAndBuild(type, pos);
        }
        
        void BuildOutposts()
        {
            Debug.Log("AI: 建造前哨站");
            AddEvent("尝试建造前哨站");
            if (buildingManager == null) return;
            var aiBase = buildingManager.GetAIBase();
            if (aiBase == null) return;
            if (tuning == null)
            {
                // 原始回退
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    float radius = Random.Range(10f, 20f);
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 pos = aiBase.transform.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                    if (CanAffordAndBuild(Building.BuildingType.Outpost, pos)) { AddEvent($"建造前哨站成功 @ {pos}"); return; }
                }
                AddEvent("前哨站建造失败(无可用点)");
                return;
            }
            // 清理旧样本
            buildScoreSamples.Clear();
            Vector3 bestPos = aiBase.transform.position; float bestScore = -99999f; float rMin = tuning.outpostMinRadius; float rMax = tuning.outpostMaxRadius;
            for (int i = 0; i < tuning.buildCandidateSamples; i++)
            {
                float radius = Random.Range(rMin, rMax); float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 pos = aiBase.transform.position + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius;
                float score = EvaluateBuildCandidate(pos, Building.BuildingType.Outpost, aiBase.transform.position);
                RecordBuildSample(pos, score);
                if (score > bestScore) { bestScore = score; bestPos = pos; }
            }
            if (CanAffordAndBuild(Building.BuildingType.Outpost, bestPos))
            {
                AddEvent($"前哨站建造成功 (score={bestScore:F1}) @ {bestPos}");
                if (Random.value < 0.3f)
                {
                    Vector3 pos2 = bestPos + new Vector3(Random.Range(-4f, 4f), 0, Random.Range(-4f, 4f));
                    if (CanAffordAndBuild(Building.BuildingType.TechPointNode, pos2)) AddEvent($"追加科技节点 @ {pos2}");
                }
            }
            else AddEvent("前哨站建造失败(资源/地形/间距)");
        }
        
        bool CanAffordAndBuild(Building.BuildingType type, Vector3 pos)
        {
            if (tuning != null && resourceManager != null)
            {
                int cost = tuning.GetCost(type);
                if (!resourceManager.CanAffordAIGold(cost)) return false;
                if (!CheckBuildSeparation(pos, tuning.buildingMinSeparation)) return false;
                if (terrainManager != null && !terrainManager.IsPositionBuildable(pos)) return false;
                var built = buildingManager.CreateBuilding(type, pos, GameEntity.Owner.AI);
                if (built != null)
                {
                    resourceManager.SpendAIGold(cost);
                    return true;
                }
                return false;
            }
            else // 无 tuning 回退原逻辑
            {
                if (terrainManager != null && !terrainManager.IsPositionBuildable(pos)) return false;
                return buildingManager.CreateBuilding(type, pos, GameEntity.Owner.AI) != null;
            }
        }
        
        bool CheckBuildSeparation(Vector3 pos, float minDist)
        {
            if (buildingManager == null) return true;
            var all = buildingManager.GetAIBuildings();
            foreach (var b in all)
            {
                if (b == null) continue;
                if (Vector3.Distance(pos, b.transform.position) < minDist) return false;
            }
            return true;
        }
        
        /// <summary>
        /// 占领中立建筑
        /// </summary>
        void CaptureNeutralBuildings()
        {
            Debug.Log("AI: 占领中立建筑");
            if (unitManager == null) return;
            if (tuning == null)
            {
                // 回退
                baseCaptureFallback();
                return;
            }
            var candidates = new List<Unit>();
            foreach (var u in unitManager.GetAIUnits())
            {
                if (u == null || u.currentHealth <= 0) continue;
                if (u.unitType == Unit.UnitType.Scout || u.unitType == Unit.UnitType.Engineer) candidates.Add(u);
            }
            if (candidates.Count == 0) return;
            int groupSize = Mathf.Min(tuning.captureGroupSize, candidates.Count);
            var allBuildings = Object.FindObjectsOfType<Building>();
            Building bestTarget = null; float bestScore = -1f;
            foreach (var b in allBuildings)
            {
                if (b.owner != GameEntity.Owner.Neutral) continue;
                float dist = 999f; var baseB = buildingManager?.GetAIBase(); if (baseB != null) dist = Vector3.Distance(baseB.transform.position, b.transform.position);
                int typeScore = tuning.GetScore(b.buildingType); float score = typeScore - dist * 0.5f;
                if (score > bestScore) { bestScore = score; bestTarget = b; }
            }
            if (bestTarget == null) return;
            candidates.Sort((a, b) => Vector3.Distance(a.transform.position, bestTarget.transform.position).CompareTo(Vector3.Distance(b.transform.position, bestTarget.transform.position)));
            var group = candidates.GetRange(0, groupSize);
            var formationPoints = ComputeFormationPoints(bestTarget.transform.position, group.Count, tuning.formationSpacing);
            RecordCaptureFormation(formationPoints);
            for (int i = 0; i < group.Count; i++) IssueMoveWithPath(group[i], formationPoints[i]);
            AddEvent($"开始协同占领 {bestTarget.buildingType} (score={bestScore:F1}) 组员={group.Count}");
            StartCoroutine(CaptureWhenArrived(group, bestTarget));
        }
        private System.Collections.IEnumerator CaptureWhenArrived(List<Unit> group, Building target){ float timeout=15f; float timer=0f; while(timer<timeout){ bool allClose=true; foreach(var u in group){ if(u==null){ allClose=false; break;} float d = Vector3.Distance(u.transform.position, target.transform.position); if(d>1.4f){ allClose=false; break;} }
                if(allClose){ foreach(var u in group){ if(u!=null) u.TryCaptureBuilding(target);} yield break; }
                timer += Time.deltaTime; yield return null; }
            // 超时未成功：选择下一个中立建筑重试一次
            if(group.Count>0){ Building fallback = FindAlternativeNeutral(target); if(fallback!=null){ var formation = ComputeFormationPoints(fallback.transform.position, group.Count, tuning!=null? tuning.formationSpacing:1.2f); for(int i=0;i<group.Count;i++) IssueMoveWithPath(group[i], formation[i]); StartCoroutine(CaptureWhenArrived(group, fallback)); } }
        }
        private Building FindAlternativeNeutral(Building exclude){ var all = Object.FindObjectsOfType<Building>(); Building best=null; float bestScore=-1f; foreach(var b in all){ if(b==exclude) continue; if(b.owner!=GameEntity.Owner.Neutral) continue; float score = tuning!=null? tuning.GetScore(b.buildingType):10; if(score>bestScore){ bestScore=score; best=b; } } return best; }
        // 攻击波状态追踪
        private void EvaluateAttackWave()
        {
            // 清理无效单位并统计
            float totalHP = 0f; int alive = 0;
            for (int i = attackWaveUnits.Count - 1; i >= 0; i--)
            {
                var u = attackWaveUnits[i];
                if (u == null || u.currentHealth <= 0)
                {
                    attackWaveUnits.RemoveAt(i);
                    continue;
                }
                totalHP += u.currentHealth;
                alive++;
            }
            if (alive == 0)
            {
                EndAttackWave();
                return;
            }
            float survivalRatio = attackWaveInitialCount > 0 ? (float)alive / attackWaveInitialCount : 1f;
            float healthRatio = attackWaveInitialHP > 0f ? totalHP / attackWaveInitialHP : 1f;
            float retreatHealthThreshold = tuning != null ? tuning.retreatHealthRatioThreshold : 0.45f;
            float retreatSurviveThreshold = tuning != null ? tuning.retreatSurvivalRatioThreshold : 0.5f;
            if (healthRatio < retreatHealthThreshold || survivalRatio < retreatSurviveThreshold)
            {
                TriggerRetreat();
            }
        }
        private void TriggerRetreat()
        {
            if (attackWaveRetreating) return;
            attackWaveRetreating = true;
            // 计算撤退点：AI 基地或最近己方最高价值建筑
            Vector3 fallback = Vector3.zero; bool hasFallback = false;
            var baseB = buildingManager != null ? buildingManager.GetAIBase() : null;
            if (baseB != null) { fallback = baseB.transform.position; hasFallback = true; }
            else if (buildingManager != null)
            { var aiBuildings = buildingManager.GetAIBuildings(); if (aiBuildings.Count > 0) { fallback = aiBuildings[0].transform.position; hasFallback = true; } }
            if (!hasFallback && attackWaveUnits.Count > 0){ Vector3 avg = Vector3.zero; foreach(var u in attackWaveUnits) avg += u.transform.position; fallback = avg / attackWaveUnits.Count; }
            foreach (var u in attackWaveUnits){ if(u==null) continue; u.SetTarget(fallback + new Vector3(Random.Range(-3f,3f),0,Random.Range(-3f,3f))); }
            float extra = tuning != null ? tuning.retreatExtraCooldown : 10f; currentAttackCooldown = attackCooldown + extra; lastAttackTime = Time.time; currentAttackTarget = null;
            AddEvent($"撤退触发 +{extra}s 冷却");
        }
        private void EndAttackWave(){ attackWaveActive=false; attackWaveRetreating=false; attackWaveUnits.Clear(); attackWaveInitialHP=0f; attackWaveInitialCount=0; currentAttackTarget=null; if(currentState==AIState.Aggressive) postRetreatState=PostRetreatState.Recovering; AddEvent("攻击波结束"); }

        private void RefreshAttackTargetIfNeeded()
        {
            float interval = tuning != null ? tuning.targetRefreshInterval : 3f;
            if (Time.time < nextTargetRefreshTime) return;
            nextTargetRefreshTime = Time.time + interval;
            if (attackWaveRetreating) return; // 撤退中不再寻找新目标
            bool needsRefresh = false;
            if (currentAttackTarget == null) needsRefresh = true;
            else if (currentAttackTarget is Building cb && (cb == null || cb.currentHealth <= 0)) needsRefresh = true;
            else if (currentAttackTarget is Unit cu && (cu == null || cu.currentHealth <= 0)) needsRefresh = true;
            if (!needsRefresh) return;
            var newTargetB = SelectPrimaryTargetBuilding(); Unit fallback = null;
            if (newTargetB == null)
            {
                var pUnits = unitManager != null ? unitManager.GetPlayerUnits() : null;
                fallback = pUnits?.FirstOrDefault(u => u != null && u.currentHealth > 0);
                if (fallback == null) { EndAttackWave(); return; }
                currentAttackTarget = fallback;
            }
            else currentAttackTarget = newTargetB;
            Vector3 tp = currentAttackTarget is Building nb ? nb.transform.position : ((Unit)currentAttackTarget).transform.position;
            foreach (var u in attackWaveUnits
            )
            {
                if (u == null || u.currentHealth <= 0) continue;
                Vector3 offset = new Vector3(Random.Range(-attackSpreadRadius, attackSpreadRadius), 0, Random.Range(-attackSpreadRadius, attackSpreadRadius));
                u.SetTarget(tp + offset);
            }
            Debug.Log("AI: 动态更新攻击目标");
        }
        // ================== 修改 LaunchCoordinatedAttack 使用 tuning + 记录攻击波 ==================
        // ===== 新增：路径下发与分层偏移辅助 =====
        private void IssueMoveWithPath(Unit unit, Vector3 target)
        {
            if (unit == null) return;
            if (pathService != null) pathService.IssuePath(unit, target); else unit.SetTarget(target);
        }
        private Vector3 GetLayeredOffset(Unit u, int index, int total)
        {
            if (tuning == null) return Vector3.zero;
            float ring = tuning.lightRingRadius;
            switch (u.unitType)
            {
                case Unit.UnitType.Tank: ring = tuning.heavyRingRadius; break;
                case Unit.UnitType.LightTank: ring = tuning.lightRingRadius; break;
                case Unit.UnitType.Scout:
                case Unit.UnitType.Engineer: ring = tuning.scoutRingRadius; break;
                case Unit.UnitType.Fighter:
                case Unit.UnitType.Bomber: ring = tuning.airRingRadius; break;
            }
            float ang = (Mathf.PI * 2f * index) / Mathf.Max(1, total);
            return new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * ring;
        }
        // ===== 修改：LaunchCoordinatedAttack 内联路径化 =====
        void LaunchCoordinatedAttack()
        {
            float cd = currentAttackCooldown > 0 ? currentAttackCooldown : attackCooldown;
            if (Time.time - lastAttackTime < cd) return;
            if (unitManager == null || buildingManager == null) return;
            int required = tuning != null ? tuning.minAttackForce : minAttackForce;
            var aiUnitsList = unitManager.GetAIUnits();
            var combatUnits = new List<Unit>();
            foreach (var u in aiUnitsList
            )
            {
                if (u == null || u.currentHealth <= 0) continue;
                switch (u.unitType)
                {
                    case Unit.UnitType.Tank: case Unit.UnitType.LightTank: case Unit.UnitType.Fighter: case Unit.UnitType.Bomber: case Unit.UnitType.Scout:
                        combatUnits.Add(u); break;
                }
            }
            if (combatUnits.Count < required) return;
            var targetBuilding = SelectPrimaryTargetBuilding();
            Unit fallbackUnit = null;
            if (targetBuilding == null)
            {
                var pUnits = unitManager.GetPlayerUnits();
                fallbackUnit = pUnits.FirstOrDefault(u => u != null && u.currentHealth > 0);
                if (fallbackUnit == null) return;
                currentAttackTarget = fallbackUnit;
            }
            else currentAttackTarget = targetBuilding;
            // 集散度检查
            Vector3 avg = Vector3.zero; int alive = 0; foreach (var c in combatUnits){ avg += c.transform.position; alive++; } if (alive > 0) avg /= alive;
            float spread = 0f; foreach (var c in combatUnits) spread += Vector3.Distance(c.transform.position, avg); if (alive > 0) spread /= alive;
            float regroupThresh = tuning != null ? tuning.regroupDistanceThreshold : regroupDistanceThreshold;
            if (spread > regroupThresh)
            {
                int idx = 0; foreach (var c in combatUnits){ if(c==null) continue; IssueMoveWithPath(c, avg + GetLayeredOffset(c, idx++, combatUnits.Count)); }
                lastAttackTime = Time.time - (cd * 0.5f);
                AddEvent($"部队先集结 spread={spread:F1}");
                return;
            }
            Vector3 targetPos = currentAttackTarget is Building bld ? bld.transform.position : ((Unit)currentAttackTarget).transform.position;
            for (int i = 0; i < combatUnits.Count; i++)
            {
                var cu = combatUnits[i]; if (cu == null) continue; Vector3 offset = GetLayeredOffset(cu, i, combatUnits.Count); IssueMoveWithPath(cu, targetPos + offset);
            }
            lastAttackTime = Time.time; currentAttackCooldown = tuning != null ? tuning.attackCooldown : attackCooldown;
            attackWaveUnits.Clear(); attackWaveUnits.AddRange(combatUnits);
            attackWaveInitialCount = combatUnits.Count; attackWaveInitialHP = 0f; foreach (var c in combatUnits) attackWaveInitialHP += c.currentHealth;
            attackWaveActive = true; attackWaveRetreating = false; nextTargetRefreshTime = Time.time + (tuning != null ? tuning.targetRefreshInterval : 3f);
            AddEvent($"发起进攻 -> {(currentAttackTarget is Building ? ((Building)currentAttackTarget).buildingType.ToString() : "Unit")}, 单位={combatUnits.Count}");
        }
        // ===== 目标威胁切换补充，保持 EvaluateTargetSwitch 可重入 =====
        private void EvaluateTargetSwitch()
        {
            if (!attackWaveActive || attackWaveRetreating) return; if (tuning == null) return; if (unitManager == null) return;
            int buildingVal = 0; if (currentAttackTarget is Building b) buildingVal = tuning.GetScore(b.buildingType); else buildingVal = 30;
            var playerUnits = unitManager.GetPlayerUnits(); float threat = 0f;
            foreach (var pu in playerUnits)
            { if (pu == null || pu.currentHealth <= 0) continue; float w = 1f; switch (pu.unitType){ case Unit.UnitType.Tank: w=4f; break; case Unit.UnitType.LightTank: w=2.5f; break; case Unit.UnitType.Fighter: case Unit.UnitType.Bomber: w=3.5f; break; case Unit.UnitType.Scout: w=1f; break;} threat += w; }
            if (threat > buildingVal * tuning.targetSwitchThreatFactor)
            {
                Vector3 avg=Vector3.zero; int c=0; foreach(var pu in playerUnits){ if(pu==null||pu.currentHealth<=0) continue; avg+=pu.transform.position; c++; }
                if(c>0){ avg/=c; int idx=0; foreach(var au in attackWaveUnits){ if(au==null||au.currentHealth<=0) continue; IssueMoveWithPath(au, avg + GetLayeredOffset(au, idx++, attackWaveUnits.Count)); }
                    currentAttackTarget=null; AddEvent("目标切换 -> 敌方单位群"); }
            }
        }
        // ===== 在刷新函数串联调用 EvaluateTargetSwitch =====
        private void RefreshAttackTargetIfNeeded()
        {
            float interval = tuning != null ? tuning.targetRefreshInterval : 3f;
            if (Time.time < nextTargetRefreshTime) { EvaluateTargetSwitch(); return; }
            nextTargetRefreshTime = Time.time + interval;
            if (attackWaveRetreating) return;
            bool needsRefresh = false;
            if (currentAttackTarget == null) needsRefresh = true;
            else if (currentAttackTarget is Building cb && (cb == null || cb.currentHealth <= 0)) needsRefresh = true;
            else if (currentAttackTarget is Unit cu && (cu == null || cu.currentHealth <= 0)) needsRefresh = true;
            if (!needsRefresh) { EvaluateTargetSwitch(); return; }
            var newTargetB = SelectPrimaryTargetBuilding(); Unit fallback = null;
            if (newTargetB == null)
            {
                var pUnits = unitManager != null ? unitManager.GetPlayerUnits() : null;
                fallback = pUnits?.FirstOrDefault(u => u != null && u.currentHealth > 0);
                if (fallback == null) { EndAttackWave(); return; }
                currentAttackTarget = fallback;
            }
            else currentAttackTarget = newTargetB;
            Vector3 tp = currentAttackTarget is Building nb ? nb.transform.position : ((Unit)currentAttackTarget).transform.position;
            int idx2 = 0; foreach (var u in attackWaveUnits){ if(u==null||u.currentHealth<=0) continue; IssueMoveWithPath(u, tp + GetLayeredOffset(u, idx2++, attackWaveUnits.Count)); }
            Debug.Log("AI: 动态更新攻击目标");
            EvaluateTargetSwitch();
        }
        // ===== 提供 HUD 访问器 =====
        public bool IsAttackWaveActive => attackWaveActive;
        public bool IsRetreating => attackWaveRetreating;
        public bool IsRecovering => postRetreatState == PostRetreatState.Recovering;
        public int CurrentAttackUnitCount => attackWaveUnits.Count;
        public int InitialAttackUnitCount => attackWaveInitialCount;
        public float AttackCooldownRemaining => Mathf.Max(0f, (currentAttackCooldown>0? currentAttackCooldown:attackCooldown) - (Time.time - lastAttackTime));
        public string CurrentAIState => currentState.ToString();
        public int ActivePathCount => pathService!=null? pathService.ActivePathCount:0;
        public int RepathAttempts => pathService!=null? pathService.RepathAttempts:0;

        // ================== 其余原有方法（ShouldX / ProduceX / CaptureNeutralBuildings 等）保持不变 ==================
        // ...existing code...

        // ================== 维修/进攻辅助调试接口（可选外部调用） ==================
        public string GetCurrentAttackTargetInfo()
        {
            if (currentAttackTarget == null) return "NONE";
            if (currentAttackTarget is Building b) return $"Building:{b.buildingType}";
            if (currentAttackTarget is Unit u) return $"Unit:{u.unitType}";
            return currentAttackTarget.name;
        }
        public void ClearEventLog(){ eventLog.Clear(); }
        void OnDrawGizmosSelected()
        {
            if (tuning == null || !tuning.enableGizmos) return;
            // 建造评分可视化
            if (buildScoreSamples.Count > 0)
            {
                // 计算归一化
                float min = float.MaxValue, max = float.MinValue; foreach (var s in buildScoreSamples){ if(s.score<min) min=s.score; if(s.score>max) max=s.score; }
                float range = Mathf.Max(0.0001f, max - min);
                foreach (var s in buildScoreSamples)
                {
                    float t = (s.score - min) / range;
                    Color c = Color.Lerp(tuning.buildScoreLow, tuning.buildScoreHigh, t);
                    Gizmos.color = c;
                    Gizmos.DrawSphere(s.pos + Vector3.up * 0.3f, 0.6f);
                }
            }
            // 占领阵型点
            if (captureFormationPreview.Count > 0)
            {
                Gizmos.color = tuning.captureScoreColor;
                foreach (var p in captureFormationPreview) Gizmos.DrawWireSphere(p + Vector3.up * 0.2f, 0.5f);
            }
        }
    }
}

// filepath: c:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）\Assets\Scripts\Core\AIManager.cs
using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// AI 管理系统（简化版本）
    /// 负责：
    /// 1. 定时生产基础单位
    /// 2. 根据资源与建筑数量尝试建造新建筑
    /// 3. 简单的进攻/防守判定（占位）
    /// </summary>
    public class AIManager : MonoBehaviour
    {
        [Header("基础频率配置")]
        public float decisionInterval = 3f;          // 决策间隔（秒）
        public float productionInterval = 6f;        // 生产间隔（秒）
        public float expandInterval = 12f;           // 扩张/建造间隔（秒）

        private float decisionTimer;
        private float productionTimer;
        private float expandTimer;

        [Header("AI 基础参数")]
        public int desiredScouts = 8;              // 期望斥候(Scout)数 (原 desiredInfantry)
        public int desiredHeavyTanks = 4;           // 期望重型(中型/重装)坦克数 (原 desiredTanks)
        public int desiredLightTanks = 6;           // 期望轻型坦克数量（新增）
        public int maxBarracks = 2;                  // 兵营上限
        public int maxFactory = 1;                   // 工厂上限

        [Header("AI 调整权重")]
        public float classCounterWeight = 1.0f;      // 单位克制权重
        public float terrainWeight = 0.6f;           // 地形影响权重
        public float buildingDefenseWeight = 0.8f;  // 建筑防御权重

        [Header("扩张参数")]
        public float minResourceAdvantageToExpand = -0.2f; // 资源劣势低于 -20% 仍可扩张

        [Header("动态装甲比配置")] public float desiredArmoredRatio = 0.55f; public float heavyWeight = 1.6f; public float lowGoldThreshold = 400f; public float highGoldThreshold = 1500f; public int maxHeavyQueueSwapPerEval = 2;

        // internal desired counts (updated by EvaluateBattlefield)
        private int targetScouts;                  // 目标斥候数 (原 targetInfantry)
        private int targetHeavyTanks;              // 目标重型坦克数
        private int targetLightTanks;              // 目标轻型坦克数

        // simple counter matrix between UnitClass -> UnitClass modifiers
        private Dictionary<Unit.UnitClass, Dictionary<Unit.UnitClass, float>> classCounterMatrix;

        // 缓存引用
        private BuildingManagerBehaviour buildingManager;
        private UnitManager unitManager;
        private ResourceManager resourceManager;
        private GameManager gameManager;

        public static AIManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this; else Destroy(gameObject);

            // default counter matrix (values >1 mean rowClass is strong vs columnClass)
            classCounterMatrix = new Dictionary<Unit.UnitClass, Dictionary<Unit.UnitClass, float>>();
            foreach (Unit.UnitClass a in System.Enum.GetValues(typeof(Unit.UnitClass)))
            {
                classCounterMatrix[a] = new Dictionary<Unit.UnitClass, float>();
                foreach (Unit.UnitClass b in System.Enum.GetValues(typeof(Unit.UnitClass)))
                {
                    classCounterMatrix[a][b] = 1.0f; // neutral
                }
            }

            // sensible defaults: Infantry good vs Support, Armored good vs Infantry, Air good vs Armored, Support slightly vs Infantry
            classCounterMatrix[Unit.UnitClass.Infantry][Unit.UnitClass.Support] = 1.2f;
            classCounterMatrix[Unit.UnitClass.Armored][Unit.UnitClass.Infantry] = 1.25f;
            classCounterMatrix[Unit.UnitClass.Air][Unit.UnitClass.Armored] = 1.3f;
            classCounterMatrix[Unit.UnitClass.Support][Unit.UnitClass.Infantry] = 0.9f; // support is not direct counter

            // initialize targets to defaults
            targetScouts = desiredScouts;
            targetHeavyTanks = desiredHeavyTanks;
            targetLightTanks = desiredLightTanks;
        }

        /// <summary>
        /// 初始化 AI（由 GameManager 调用）
        /// </summary>
        public void InitializeAI()
        {
            buildingManager = BuildingManagerBehaviour.Instance;
            unitManager = UnitManager.Instance;
            resourceManager = ResourceManager.Instance;
            gameManager = GameManager.Instance;

            decisionTimer = productionTimer = expandTimer = 0f;
            Debug.Log("AIManager: 初始化完成");
        }

        /// <summary>
        /// 主循环（由 GameManager.Update 调用）
        /// </summary>
        public void UpdateAI()
        {
            if (gameManager == null || gameManager.GetCurrentState() != GameManager.GameState.Playing) return;

            float dt = Time.deltaTime;
            decisionTimer += dt;
            productionTimer += dt;
            expandTimer += dt;

            if (decisionTimer >= decisionInterval)
            {
                decisionTimer = 0f;
                EvaluateBattlefield();
            }

            if (productionTimer >= productionInterval)
            {
                productionTimer = 0f;
                TryProduceUnits();
            }

            if (expandTimer >= expandInterval)
            {
                expandTimer = 0f;
                TryExpand();
            }

            if(tacticActive)
            {
                tacticTimer += Time.deltaTime;
                if(tacticTimer >= tacticDuration)
                {
                    EndTactic();
                }
            }

            if(IsMassProduction)
            {
                massProductionTimer += Time.deltaTime;
                if(massProductionTimer >= massProductionDuration)
                {
                    EndMassProduction();
                }
            }
        }

        /// <summary>
        /// 战场评估
        /// 结合：兵种克制、地形、建筑防御来计算己方/敌方评分，并调整目标编制
        /// </summary>
        private void EvaluateBattlefield()
        {
            if (unitManager == null) return;
            var allUnits = unitManager.GetAllUnits();
            int playerScout=0, playerLight=0, playerHeavy=0; int aiScout=0, aiLight=0, aiHeavy=0;
            foreach (var u in allUnits){ if(u==null) continue; if(u.unitType==Unit.UnitType.Scout){ if(u.owner==GameEntity.Owner.Player) playerScout++; else if(u.owner==GameEntity.Owner.AI) aiScout++; } else if(u.unitType==Unit.UnitType.LightTank){ if(u.owner==GameEntity.Owner.Player) playerLight++; else if(u.owner==GameEntity.Owner.AI) aiLight++; } else if(u.unitType==Unit.UnitType.Tank){ if(u.owner==GameEntity.Owner.Player) playerHeavy++; else if(u.owner==GameEntity.Owner.AI) aiHeavy++; }}
            int heavyCount = aiHeavy; int lightCount = aiLight; float armoredRatio = (heavyWeight*heavyCount + lightCount) / (Mathf.Max(1, heavyCount + lightCount));
            // 资源调整：低资源 -> 降低重坦目标, 高资源 -> 增加重坦
            if(ResourceManager.Instance!=null){ float gold = ResourceManager.Instance.aiGold; if(gold < lowGoldThreshold){ desiredHeavyTanks = Mathf.Max(1, desiredHeavyTanks-1); desiredLightTanks = Mathf.Min(desiredLightTanks+1, desiredLightTanks+3); } else if(gold > highGoldThreshold){ desiredHeavyTanks +=1; }}
            // 根据实际铠甲比 vs 期望调整目标
            if(armoredRatio < desiredArmoredRatio){ targetHeavyTanks = Mathf.Min(desiredHeavyTanks+1, desiredHeavyTanks+3); targetLightTanks = desiredLightTanks; } else { targetHeavyTanks = Mathf.Max(1, desiredHeavyTanks-1); targetLightTanks = desiredLightTanks+1; }
            // 保持斥候基础数量
            targetScouts = desiredScouts;
            // 若资源不足且队列重坦过多 -> 重平衡
            if(ResourceManager.Instance!=null && ResourceManager.Instance.aiGold < lowGoldThreshold){ unitManager.RebalanceFactoryQueues(targetLightTanks, targetHeavyTanks); int swaps=0; foreach(var b in BuildingManagerBehaviour.Instance.GetAIBuildings()){ if(b.buildingType!=Building.BuildingType.Factory) continue; if(swaps>=maxHeavyQueueSwapPerEval) break; if(unitManager.ReplaceNextInQueue(b, Unit.UnitType.Tank, Unit.UnitType.LightTank)) swaps++; }}
            EvaluateMassProductionOpportunity(playerScout, playerLight, playerHeavy, aiScout, aiLight, aiHeavy, armoredRatio);
            Debug.Log($"AIManager: Eval armoredRatio={armoredRatio:F2} target H/L/S={targetHeavyTanks}/{targetLightTanks}/{targetScouts} massMode={massMode} scoutingEvents={scoutingEventsInWindow}");
        }

        private void EvaluateMassProductionOpportunity(int playerScout, int playerLight, int playerHeavy, int aiScout, int aiLight, int aiHeavy, float armoredRatio)
        {
            // 侦察压力窗口刷新
            float now = Time.time;
            if(now - scoutingWindowStart > scoutingWindow){ scoutingWindowStart = now; scoutingEventsInWindow = 0; }
            // 条件：玩家侦察数量 & 侦察事件压力 >= 阈值
            bool highScoutingPressure = (playerScout > aiScout * 1.2f) || (scoutingEventsInWindow >= scoutingThreshold);
            if(!IsMassProduction && highScoutingPressure)
            {
                // 决策：优先看玩家重坦是否占优势 或 我方装甲比例偏低 -> HeavySpam，否则 LightSpam
                bool needHeavy = (playerHeavy > aiHeavy) || (armoredRatio < desiredArmoredRatio * 0.9f);
                StartMassProduction(needHeavy ? MassMode.HeavySpam : MassMode.LightSpam);
            }
            // 动态调整目标值（在暴兵期间，使 target 编制大幅偏向某类）
            if(IsMassProduction)
            {
                switch(massMode)
                {
                    case MassMode.LightSpam:
                        targetLightTanks = Mathf.Max(targetLightTanks, desiredLightTanks + lightSpamBoost);
                        // 适当保持斥候数量用于持续反侦察
                        targetScouts = Mathf.Max(targetScouts, desiredScouts + 1);
                        break;
                    case MassMode.HeavySpam:
                        targetHeavyTanks = Mathf.Max(targetHeavyTanks, desiredHeavyTanks + heavySpamBoost);
                        targetLightTanks = Mathf.Max(targetLightTanks, desiredLightTanks + heavyModeExtraLightBoost);
                        break;
                }
            }
        }

        private Unit.UnitClass GetMostCommonClass(Dictionary<Unit.UnitClass, int> counts)
        {
            Unit.UnitClass best = Unit.UnitClass.Infantry;
            int max = -1;
            foreach (var kv in counts)
            {
                if (kv.Value > max) { max = kv.Value; best = kv.Key; }
            }
            return best;
        }

        /// <summary>
        /// 尝试生产单位（满足期望编制）
        /// 参考 EvaluateBattlefield 设定的 targetInfantry/targetTanks
        /// </summary>
        private void TryProduceUnits()
        {
            if (unitManager == null || buildingManager == null) return;

            int scoutCount = unitManager.GetUnitCount(Unit.UnitType.Scout, GameEntity.Owner.AI);
            int lightCount = unitManager.GetUnitCount(Unit.UnitType.LightTank, GameEntity.Owner.AI);
            int heavyCount = unitManager.GetUnitCount(Unit.UnitType.Tank, GameEntity.Owner.AI);

            // 优先补足斥候 -> 轻坦 -> 重坦
            if (scoutCount < targetScouts)
            {
                ProduceFromAll(Building.BuildingType.Barracks, Unit.UnitType.Scout);
                return;
            }
            if (lightCount < targetLightTanks)
            {
                ProduceFromAll(Building.BuildingType.Factory, Unit.UnitType.LightTank);
                return;
            }
            if (heavyCount < targetHeavyTanks)
            {
                ProduceFromAll(Building.BuildingType.Factory, Unit.UnitType.Tank);
                return;
            }
        }

        /// <summary>
        /// 遍历所有指定类型建筑尝试生产单位
        /// </summary>
        private void ProduceFromAll(Building.BuildingType buildingType, Unit.UnitType unitType)
        {
            var aiBuildings = buildingManager.GetAIBuildings();
            // sort by existing producer queue length (ascending) so AI fills shorter queues first
            aiBuildings.Sort((a, b) =>
            {
                var pa = a.GetComponent<SimpleProducer>();
                var pb = b.GetComponent<SimpleProducer>();
                int qa = pa != null ? pa.GetQueueCount() : 0;
                int qb = pb != null ? pb.GetQueueCount() : 0;
                return qa.CompareTo(qb);
            });

            foreach (var b in aiBuildings)
            {
                if (b.buildingType != buildingType) continue;

                var sp = b.GetComponent<SimpleProducer>();
                if (sp != null && sp.prototype != null)
                {
                    // let SimpleProducer handle resource checks and queue limits
                    sp.TryEnqueueAIProduction();
                }
                else
                {
                    // 回退方案：直接通过 UnitManager 立即生成（ProduceUnitFromBuilding 会检查资源）
                    unitManager.ProduceUnitFromBuilding(b, unitType);
                }
            }
        }

        /// <summary>
        /// 扩张 / 建造新建筑
        /// </summary>
        private void TryExpand()
        {
            if (buildingManager == null || resourceManager == null) return;

            // 建造更多兵营
            int barracksCount = buildingManager.GetBuildingCount(Building.BuildingType.Barracks, GameEntity.Owner.AI);
            if (barracksCount < maxBarracks)
            {
                TryBuild(Building.BuildingType.Barracks);
                return; // 单次只尝试一个建造
            }

            // 建造工厂
            int factoryCount = buildingManager.GetBuildingCount(Building.BuildingType.Factory, GameEntity.Owner.AI);
            if (factoryCount < maxFactory)
            {
                TryBuild(Building.BuildingType.Factory);
                return;
            }
        }

        /// <summary>
        /// 尝试建造某类型建筑
        /// </summary>
        private void TryBuild(Building.BuildingType type)
        {
            // 简化：在 AI 基地附近随机找点
            var aiBase = buildingManager.GetAIBase();
            if (aiBase == null) return;

            Vector3 basePos = aiBase.transform.position;
            for (int i = 0; i < 6; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f));
                Vector3 tryPos = basePos + offset;
                if (buildingManager.CreateBuilding(type, tryPos, GameEntity.Owner.AI) != null)
                {
                    Debug.Log($"AIManager: 建造 {type} 成功 @ {tryPos}");
                    return;
                }
            }
        }

        // 清理（重开游戏时）
        public void Cleanup()
        {
            decisionTimer = productionTimer = expandTimer = 0f;
        }

        [Header("战术事件响应")]
        public float tacticDuration = 15f;
        public int offenseHeavyBoost = 2;
        public int offenseLightBoost = 1;
        public int defenseLightBoost = 2;
        public int defenseScoutBoost = 2;
        private float tacticTimer = 0f;
        private bool tacticActive = false;
        private enum TacticMode { None, Offense, Defense }
        private TacticMode currentTactic = TacticMode.None;
        private int baseDesiredHeavy;
        private int baseDesiredLight;
        private int baseDesiredScouts;

        [Header("侦察压力 / 暴兵触发")]
        [Tooltip("统计玩家侦察压力的时间窗口(秒)")] public float scoutingWindow = 30f;
        [Tooltip("窗口内敌方(玩家)高价值侦察事件次数达到该阈值触发暴兵")] public int scoutingThreshold = 3;
        [Tooltip("暴兵持续时间(秒)")] public float massProductionDuration = 20f;
        [Tooltip("轻坦暴兵额外增加的期望数量")] public int lightSpamBoost = 6;
        [Tooltip("重坦暴兵额外增加的期望数量")] public int heavySpamBoost = 4;
        [Tooltip("暴兵期间: 重坦模式再额外提高轻坦补充(防止过度单一)")] public int heavyModeExtraLightBoost = 2;
        private float scoutingWindowStart = -999f;
        private int scoutingEventsInWindow = 0;
        private float massProductionTimer = 0f;
        private enum MassMode { None, LightSpam, HeavySpam }
        private MassMode massMode = MassMode.None;
        private int baseDesiredLightForMass; private int baseDesiredHeavyForMass; private int baseDesiredScoutForMass;
        public bool IsMassProduction => massMode != MassMode.None;
        public string MassModeName => massMode.ToString();
        public float MassRemaining => IsMassProduction ? Mathf.Max(0f, massProductionDuration - massProductionTimer) : 0f;
        public float MassProductionDuration => massProductionDuration; // 公开总时长
        public float MassProductionElapsed => IsMassProduction ? massProductionTimer : 0f;

        private void OnEnable()
        {
            EventBus.Subscribe<HighValueTargetSpotted>(OnHighValueTargetSpotted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<HighValueTargetSpotted>(OnHighValueTargetSpotted);
        }

        void OnHighValueTargetSpotted(HighValueTargetSpotted evt)
        {
            if(evt.scout==null) return;
            if(evt.scout.owner == GameEntity.Owner.AI)
            {
                StartTactic(TacticMode.Offense);
            }
            else
            {
                // 玩家侦察我方高价值：增加压力计数
                float now = Time.time; if(now - scoutingWindowStart > scoutingWindow){ scoutingWindowStart = now; scoutingEventsInWindow = 0; }
                scoutingEventsInWindow++;
                StartTactic(TacticMode.Defense);
            }
        }

        void StartTactic(TacticMode mode)
        {
            if(mode==TacticMode.None) return;
            currentTactic = mode;
            if(!tacticActive)
            {
                baseDesiredHeavy = desiredHeavyTanks;
                baseDesiredLight = desiredLightTanks;
                baseDesiredScouts = desiredScouts;
            }
            tacticActive = true;
            tacticTimer = 0f;
            switch(mode)
            {
                case TacticMode.Offense:
                    desiredHeavyTanks += offenseHeavyBoost;
                    desiredLightTanks += offenseLightBoost;
                    break;
                case TacticMode.Defense:
                    desiredLightTanks += defenseLightBoost;
                    desiredScouts += defenseScoutBoost;
                    break;
            }
            Debug.Log($"AIManager: 启动战术模式 {mode}，持续 {tacticDuration}s");
        }

        void EndTactic()
        {
            tacticActive = false;
            currentTactic = TacticMode.None;
            desiredHeavyTanks = baseDesiredHeavy;
            desiredLightTanks = baseDesiredLight;
            desiredScouts = baseDesiredScouts;
            Debug.Log("AIManager: 战术模式结束，恢复基础期望");
        }

        private void StartMassProduction(MassMode mode)
        {
            massMode = mode; massProductionTimer = 0f;
            baseDesiredLightForMass = desiredLightTanks; baseDesiredHeavyForMass = desiredHeavyTanks; baseDesiredScoutForMass = desiredScouts;
            switch(mode)
            {
                case MassMode.LightSpam:
                    desiredLightTanks += lightSpamBoost;
                    break;
                case MassMode.HeavySpam:
                    desiredHeavyTanks += heavySpamBoost;
                    desiredLightTanks += heavyModeExtraLightBoost; // 少量轻坦辅助
                    break;
            }
            Debug.Log($"AIManager: 进入暴兵模式 {mode} (Duration={massProductionDuration}s) baseline L/H={baseDesiredLightForMass}/{baseDesiredHeavyForMass}");
        }

        private void EndMassProduction()
        {
            if(!IsMassProduction) return;
            desiredLightTanks = baseDesiredLightForMass;
            desiredHeavyTanks = baseDesiredHeavyForMass;
            desiredScouts = baseDesiredScoutForMass;
            var prev = massMode; massMode = MassMode.None;
            Debug.Log($"AIManager: 暴兵模式结束 {prev}，恢复期望 L/H/S={desiredLightTanks}/{desiredHeavyTanks}/{desiredScouts}");
        }

        public bool IsTacticActive => tacticActive;
        public string CurrentTacticName => currentTactic.ToString();
        public float TacticRemaining => tacticActive ? Mathf.Max(0f, tacticDuration - tacticTimer) : 0f;
        public bool IsMassProductionActive => IsMassProduction;
        public (int scouts,int light,int heavy) GetDesiredTriplet()=> (desiredScouts, desiredLightTanks, desiredHeavyTanks);
        public (int scouts,int light,int heavy) GetTargetsTriplet()=> (targetScouts, targetLightTanks, targetHeavyTanks);
        public int GetRecommendedAttackForce()
        {
            // 基于当前目标编制返回建议进攻规模（重坦权重 1.0，轻坦 0.8，斥候 0.5）
            var t = GetTargetsTriplet();
            return Mathf.CeilToInt(t.heavy * 1.0f + t.light * 0.8f + t.scouts * 0.5f);
        }
    }
}

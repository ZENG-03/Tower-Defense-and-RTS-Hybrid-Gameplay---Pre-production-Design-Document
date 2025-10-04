using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

namespace TD_RTS.Core
{
    // 开发用引导器：在 Play 模式下自动搭建基本管理器与示例生产流程
    [DefaultExecutionOrder(-1000)]
    public class DevBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            // 如果已经有一个 DevBootstrap，在编辑器/场景里则保留
            var existing = Object.FindObjectOfType<DevBootstrap>();
            if (existing != null) return;

            var go = new GameObject("DevBootstrap");
            go.hideFlags = HideFlags.DontSave;
            go.AddComponent<DevBootstrap>();
        }

        private void Start()
        {
            Debug.Log("DevBootstrap: 启动 - 创建核心管理器示例");

            // 如果场景已有 CoreSystems，跳过创建重复系统
            if (FindObjectOfType<GameManager>() != null || FindObjectOfType<ResourceManager>() != null)
            {
                Debug.Log("DevBootstrap: 发现已有核心系统，跳过自动创建");
                return;
            }

            // Create Core GameObject holder
            var coreGO = new GameObject("CoreSystems");

            var gm = coreGO.AddComponent<GameManager>();
            var rm = coreGO.AddComponent<ResourceManager>();
            var um = coreGO.AddComponent<UnitManager>();
            var ai = coreGO.AddComponent<AIManager>();
            var bm = coreGO.AddComponent<BuildingManagerBehaviour>();
            var pool = coreGO.AddComponent<ObjectPool>();
            var bi = coreGO.AddComponent<BuildingInteractionSystem>();
            var aiBeh = coreGO.AddComponent<AIBehaviorController>();
            var combat = coreGO.AddComponent<CombatSystem>();
            var input = coreGO.AddComponent<InputManager>();
            var cfg = coreGO.AddComponent<ConfigManager>();

            // 创建默认地面（供点击/寻路承载）
            GameObject ground = null;
            var groundPrefab = Resources.Load<GameObject>("Prefabs/Ground_Plane");
            if (groundPrefab != null)
            {
                ground = Instantiate(groundPrefab);
                ground.name = "Ground_Plane";
            }
            else
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground_Plane";
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(2f, 1f, 2f);
            }

            // set runtime layer to ground layer
            try { ground.layer = GameLayers.GetLayerByName(GameLayers.GroundName); } catch { }

            // 准备最小 UI（Canvas + EventSystem + 文本）
            EnsureEventSystem();
            var uiCanvas = new GameObject("HUD_Canvas");
            var canvas = uiCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.AddComponent<CanvasScaler>();
            uiCanvas.AddComponent<GraphicRaycaster>();

            var uiMgr = uiCanvas.AddComponent<GameUIManager>();

            // 资源与时间三行文本
            var goldText = CreateTMP(uiCanvas.transform, "GoldText", new Vector2(12, -12), "金币: 0");
            var techText = CreateTMP(uiCanvas.transform, "TechText", new Vector2(12, -40), "科技点: 0");
            var timeText = CreateTMP(uiCanvas.transform, "TimeText", new Vector2(12, -68), "时间: 00:00");
            uiMgr.goldText = goldText;
            uiMgr.techPointsText = techText;
            uiMgr.gameTimeText = timeText;

            // 创建最小的单位信息面板
            var unitPanel = new GameObject("UnitInfoPanel");
            unitPanel.transform.SetParent(uiCanvas.transform, false);
            var unitRect = unitPanel.AddComponent<RectTransform>();
            unitRect.anchorMin = new Vector2(1, 1);
            unitRect.anchorMax = new Vector2(1, 1);
            unitRect.pivot = new Vector2(1, 1);
            unitRect.anchoredPosition = new Vector2(-12, -12);
            unitRect.sizeDelta = new Vector2(220, 120);
            var unitName = CreateTMP(unitPanel.transform, "UnitName", new Vector2(0, 0), "单位: -");
            var unitHealth = CreateTMP(unitPanel.transform, "UnitHealth", new Vector2(0, -24), "血量: -/-");
            var unitType = CreateTMP(unitPanel.transform, "UnitType", new Vector2(0, -48), "类型: -");
            uiMgr.unitInfoPanel = unitPanel;
            uiMgr.unitNameText = unitName;
            uiMgr.unitHealthText = unitHealth;
            uiMgr.unitTypeText = unitType;

            // 创建建筑信息面板（包含进度条）
            var buildingPanel = new GameObject("BuildingInfoPanel");
            buildingPanel.transform.SetParent(uiCanvas.transform, false);
            var bRect = buildingPanel.AddComponent<RectTransform>();
            bRect.anchorMin = new Vector2(1, 0);
            bRect.anchorMax = new Vector2(1, 0);
            bRect.pivot = new Vector2(1, 0);
            bRect.anchoredPosition = new Vector2(-12, 12);
            bRect.sizeDelta = new Vector2(260, 160);

            var bName = CreateTMP(buildingPanel.transform, "BuildingName", new Vector2(0, -8), "建筑: -");
            var bHealth = CreateTMP(buildingPanel.transform, "BuildingHealth", new Vector2(0, -32), "血量: -/-");
            var bType = CreateTMP(buildingPanel.transform, "BuildingType", new Vector2(0, -56), "归属: -");

            // capture progress container + slider
            var capContainer = new GameObject("CaptureProgressContainer");
            capContainer.transform.SetParent(buildingPanel.transform, false);
            var capRect = capContainer.AddComponent<RectTransform>();
            capRect.anchoredPosition = new Vector2(0, -88);
            capRect.sizeDelta = new Vector2(240, 20);
            var capSlider = CreateSlider(capContainer.transform, "CaptureProgress");

            // destroy progress container + slider
            var destContainer = new GameObject("DestroyProgressContainer");
            destContainer.transform.SetParent(buildingPanel.transform, false);
            var destRect = destContainer.AddComponent<RectTransform>();
            destRect.anchoredPosition = new Vector2(0, -116);
            destRect.sizeDelta = new Vector2(240, 20);
            var destSlider = CreateSlider(destContainer.transform, "DestroyProgress");

            uiMgr.buildingInfoPanel = buildingPanel;
            uiMgr.buildingNameText = bName;
            uiMgr.buildingHealthText = bHealth;
            uiMgr.buildingTypeText = bType;
            uiMgr.captureProgressContainer = capContainer;
            uiMgr.destroyProgressContainer = destContainer;
            uiMgr.captureProgressBar = capSlider;
            uiMgr.destroyProgressBar = destSlider;

            // 为 InputManager 配置 LayerMask（使用 GameLayers 推荐值）
            if (input != null)
            {
                input.groundLayer = GameLayers.GetMaskForGround();
                input.unitLayer = GameLayers.GetMaskForUnit();
                input.buildingLayer = GameLayers.GetMaskForBuilding();
            }

            // 创建对象池（投射物/特效池）并尝试注入预制体
            var poolGO = new GameObject("Pools");
            poolGO.transform.SetParent(coreGO.transform, false);
            var pool = poolGO.AddComponent<ProjectilePool>();
            // 尝试从 Resources 加载预制体
            pool.projectilePrefab = Resources.Load<GameObject>("Prefabs/Projectile");
            pool.explosionPrefab = Resources.Load<GameObject>("Prefabs/Effects/Explosion");

            // Create a simple building with SimpleProducer
            GameObject buildingGO = null;
            var buildingPrefab = Resources.Load<GameObject>("Prefabs/TestBuilding");
            if (buildingPrefab != null)
            {
                buildingGO = Instantiate(buildingPrefab);
                buildingGO.name = "TestBuilding";
                buildingGO.transform.position = new Vector3(0, 0.5f, 0);
            }
            else
            {
                buildingGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                buildingGO.name = "TestBuilding";
                buildingGO.transform.position = new Vector3(0, 0.5f, 0);
            }
            try { buildingGO.layer = GameLayers.GetLayerByName(GameLayers.BuildingName); } catch { }

            var building = buildingGO.AddComponent<Building>();
            // Building inherits from GameEntity; configure entity fields on the building instance
            building.entityId = "test_building";
            building.owner = GameEntity.Owner.Player;

            building.buildingType = Building.BuildingType.Barracks;

            var producer = buildingGO.AddComponent<SimpleProducer>();

            // Create a simple runtime EntityStatsSO and assign a cube prefab (clone)
            var stats = ScriptableObject.CreateInstance<EntityStatsSO>();
            stats.id = "test_infantry";
            stats.displayNameKey = "infantry_name";
            stats.costGold = 10;
            stats.costTech = 0;
            stats.buildTime = 2f;
            stats.maxHealth = 50;

            // Create a simple prefab object (a small capsule)
            GameObject unitPrefab = Resources.Load<GameObject>("Prefabs/Runtime_InfantryPrefab");
            if (unitPrefab == null)
            {
                unitPrefab = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                unitPrefab.name = "Runtime_InfantryPrefab";
                try { unitPrefab.layer = GameLayers.GetLayerByName(GameLayers.UnitName); } catch { }
            }
            stats.prefab = unitPrefab;

            producer.prototype = stats;
            producer.maxQueue = 5;

            // Subscribe to EventBus for logging
            EventBus.Subscribe<ProductionStatusUpdated>(e => Debug.Log($"[事件] 生产状态: 队列={e.queueCount} 进度={e.progress:F2} 建筑={e.building?.entityId}"));
            EventBus.Subscribe<EntitySpawned>(e => Debug.Log($"[事件] 实体已生成: {e.Entity?.entityId ?? e.Entity?.name}"));

            // Enqueue a couple items
            producer.TryEnqueue(stats);
            producer.TryEnqueue(stats);

            Debug.Log("DevBootstrap: 已安排两个生产项，核心系统已挂载(Input/Combat/AIBehavior/BuildingInteraction/Config)");

            // 应用配置到各管理器
            ApplyConfigs(cfg, rm, um, aiBeh);

            // 初始化 AI 管理器（确保 AI 能开始周期性决策）
            if (ai != null)
            {
                ai.InitializeAI();
            }
        }

        private static TextMeshProUGUI CreateTMP(Transform parent, string name, Vector2 anchoredPos, string text)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = anchoredPos;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 24;
            tmp.color = Color.white;
            return tmp;
        }

        private static Slider CreateSlider(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 0.5f);
            rect.anchorMax = new Vector2(1, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(240, 20);

            var slider = go.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            return slider;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private static void ApplyConfigs(ConfigManager cfg, ResourceManager rm, UnitManager um, AIBehaviorController aiBeh)
        {
            if (cfg == null) return;
            // 初始资源
            var gameCfg = cfg.GetConfig<GameConfig>("GameConfig");
            if (gameCfg != null && rm != null)
            {
                rm.SetInitialResources(gameCfg.startingResources.playerGold, gameCfg.startingResources.playerTechPoints,
                                        gameCfg.startingResources.aiGold, gameCfg.startingResources.aiTechPoints);
            }

            // 单位配置注入（将 ConfigManager 的 UnitConfig 转成 UnitManager.UnitConfig）
            var unitCfgData = cfg.GetConfig<UnitConfigData>("UnitConfig");
            if (unitCfgData != null && um != null)
            {
                var list = new System.Collections.Generic.List<UnitManager.UnitConfig>();
                foreach (var c in unitCfgData.units)
                {
                    list.Add(new UnitManager.UnitConfig
                    {
                        unitType = c.unitType,
                        unitClass = c.unitClass,
                        unitName = c.unitType.ToString(),
                        cost = c.cost,
                        maxHealth = c.maxHealth,
                        attackDamage = c.attackDamage,
                        attackRange = 1f,
                        attackSpeed = 1f,
                        moveSpeed = c.moveSpeed,
                        productionTime = c.productionTime,
                        description = string.Empty
                    });
                }
                um.unitConfigs = list.ToArray();
            }

            // 难度/AI参数
            var diff = cfg.GetDifficultyConfig("Normal");
            if (diff != null && aiBeh != null)
            {
                aiBeh.resourceMultiplier = diff.aiResourceMultiplier;
                aiBeh.productionSpeedMultiplier = diff.aiProductionMultiplier;
                aiBeh.decisionInterval = 1f / Mathf.Max(0.0001f, diff.aiDecisionSpeed);
            }
        }
    }
}

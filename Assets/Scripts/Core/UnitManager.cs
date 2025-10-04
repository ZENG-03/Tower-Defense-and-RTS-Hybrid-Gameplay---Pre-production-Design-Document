using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace TD_RTS.Core
{
    /// <summary>
    /// 单位管理系统
    /// 负责管理所有单位的生命周期、生产、移动和战斗
    /// </summary>
    public class UnitManager : MonoBehaviour
    {
        [Header("单位预制体")]
        public GameObject[] unitPrefabs;
        
        [Header("单位配置")]
        public UnitConfig[] unitConfigs;
        
        // 单位列表
        private List<Unit> allUnits = new List<Unit>();
        private List<Unit> playerUnits = new List<Unit>();
        private List<Unit> aiUnits = new List<Unit>();
        
        // 单位ID计数器
        private int nextUnitId = 1;
        
        // 事件
        public System.Action<Unit> OnUnitCreated;
        public System.Action<Unit> OnUnitDestroyed;
        public System.Action<Unit> OnUnitReachedDestination;
        
        // 单例模式
        public static UnitManager Instance { get; private set; }
        
        // 单位类型到配置的映射
        private Dictionary<Unit.UnitType, UnitConfig> unitConfigDict;
        
        // 单位生产队列
        private Dictionary<Building, Queue<Unit.UnitType>> productionQueues = new Dictionary<Building, Queue<Unit.UnitType>>();
        // 暴露受控只读访问（不直接公开字典以防滥用）
        public int GetQueuedCount(Unit.UnitType type)
        {
            int total = 0;
            foreach (var kv in productionQueues)
            {
                foreach (var t in kv.Value) if (t == type) total++;
            }
            return total;
        }
        public void RebalanceFactoryQueues(int desiredLight, int desiredHeavy)
        {
            // 简单策略：如果某工厂队列里重坦比目标多且有少量轻坦需求，替换最后的重坦为轻坦
            foreach (var kv in productionQueues)
            {
                var b = kv.Key; if (b == null) continue;
                if (b.buildingType != Building.BuildingType.Factory) continue;
                var q = kv.Value; if (q.Count == 0) continue;
                int heavyQueued = 0; int lightQueued = 0;
                foreach (var t in q) { if (t == Unit.UnitType.Tank) heavyQueued++; else if (t == Unit.UnitType.LightTank) lightQueued++; }
                if (heavyQueued > desiredHeavy && lightQueued < desiredLight)
                {
                    // 重建队列：把最后一个Tank替换成LightTank
                    var list = new List<Unit.UnitType>(q);
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        if (list[i] == Unit.UnitType.Tank)
                        {
                            list[i] = Unit.UnitType.LightTank; break;
                        }
                    }
                    q.Clear();
                    foreach (var t in list) q.Enqueue(t);
                }
            }
        }

        // 新增：生产冷却 / 进度追踪
        private Dictionary<Building, float> productionRemaining = new Dictionary<Building, float>();
        private Dictionary<Building, float> productionTotal = new Dictionary<Building, float>();
        private Dictionary<Building, Unit.UnitType> productionCurrentType = new Dictionary<Building, Unit.UnitType>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                InitializeUnitConfigs();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EntitySpawned>(OnEntitySpawned);
            EventBus.Subscribe<EntityDestroyed>(OnEntityDestroyedEvent);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EntitySpawned>(OnEntitySpawned);
            EventBus.Unsubscribe<EntityDestroyed>(OnEntityDestroyedEvent);
        }

        // EventBus handler when any GameEntity spawns (e.g. SimpleProducer or prefab)
        private void OnEntitySpawned(EntitySpawned evt)
        {
            if (evt.Entity == null) return;
            var u = evt.Entity as Unit;
            if (u == null) return;

            // avoid duplicates
            if (allUnits.Contains(u)) return;

            allUnits.Add(u);
            AddToOwnerList(u, u.owner);
            OnUnitCreated?.Invoke(u);
        }

        // EventBus handler when any GameEntity is destroyed
        private void OnEntityDestroyedEvent(EntityDestroyed evt)
        {
            if (evt.Entity == null) return;
            var u = evt.Entity as Unit;
            if (u == null) return;

            if (allUnits.Contains(u))
            {
                allUnits.Remove(u);
            }
            RemoveFromOwnerList(u, u.owner);
            OnUnitDestroyed?.Invoke(u);
        }

        /// <summary>
        /// 初始化单位配置
        /// </summary>
        private void InitializeUnitConfigs()
        {
            unitConfigDict = new Dictionary<Unit.UnitType, UnitConfig>();
            
            foreach (var config in unitConfigs)
            {
                unitConfigDict[config.unitType] = config;
            }
            
            Debug.Log($"UnitManager: 初始化了 {unitConfigDict.Count} 种单位配置");
        }
        
        /// <summary>
        /// 初始化单位系统
        /// </summary>
        public void InitializeUnits()
        {
            Debug.Log("UnitManager: 初始化单位系统");
            
            // 清理现有单位
            Cleanup();
        }
        
        /// <summary>
        /// 生产单位
        /// </summary>
        public Unit ProduceUnit(Unit.UnitType unitType, Vector3 position, GameEntity.Owner owner, Building producer = null)
        {
            if (!unitConfigDict.ContainsKey(unitType))
            {
                Debug.LogError($"UnitManager: 找不到单位配置 {unitType}");
                return null;
            }
            var config = unitConfigDict[unitType];

            // 检查资源是否足够
            if (!CanAffordUnit(unitType, owner))
            {
                Debug.LogWarning($"UnitManager: {owner} 资源不足，无法生产 {unitType}");
                return null;
            }

            // 检查位置是否有效
            if (!IsValidSpawnPosition(position))
            {
                Debug.LogWarning($"UnitManager: 位置 {position} 无效，无法生产 {unitType}");
                return null;
            }

            // 消耗资源
            SpendResourcesForUnit(unitType, owner);
            // 获取预制体
            GameObject prefab = GetUnitPrefab(unitType);
            if (prefab == null)
            {
                Debug.LogError($"UnitManager: 找不到单位预制体 {unitType}");
                return null;
            }
            GameObject unitObj = Instantiate(prefab, position, Quaternion.identity);

            // 实例化单位
            Unit unit = unitObj.GetComponent<Unit>();
            if (unit == null) unit = unitObj.AddComponent<Unit>();
            unit.Initialize(nextUnitId++, unitType, owner, config);
            allUnits.Add(unit);

            // 添加到相应列表
            AddToOwnerList(unit, owner);
            if (producer != null) unit.SetProducer(producer);
            OnUnitCreated?.Invoke(unit);
            Debug.Log($"UnitManager: 生产单位 {unitType} 在位置 {position}，归属 {owner}");
            return unit;
        }
        
        /// <summary>
        /// 从建筑生产单位
        /// </summary>
        public void ProduceUnitFromBuilding(Building building, Unit.UnitType unitType)
        {
            if (building == null || !CanBuildingProduceUnit(building.buildingType, unitType))
            {
                Debug.LogWarning($"UnitManager: 建筑 {building?.buildingType} 无法生产单位 {unitType}");
                return;
            }
            
            // 获取生产位置（建筑前方）
            Vector3 spawnPosition = GetSpawnPosition(building);
            
            // 生产单位
            Unit unit = ProduceUnit(unitType, spawnPosition, building.owner, building);
            
            if (unit != null)
            {
                // 设置单位的初始目标（可选）
                SetUnitInitialTarget(unit, building);
            }
        }
        
        /// <summary>
        /// 添加到生产队列
        /// </summary>
        public void QueueUnitProduction(Building building, Unit.UnitType unitType)
        {
            if (building == null || !CanBuildingProduceUnit(building.buildingType, unitType))
                return;
            if (!productionQueues.ContainsKey(building))
            {
                productionQueues[building] = new Queue<Unit.UnitType>();
            }
            productionQueues[building].Enqueue(unitType);
            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.ProductionQueueChanged { building = building, queueLength = productionQueues[building].Count });
            Debug.Log($"UnitManager: 将 {unitType} 添加到 {building.buildingType} 的生产队列");
        }
        
        /// <summary>
        /// 处理生产队列
        /// </summary>
        private void ProcessProductionQueues()
        {
            var buildingsToRemove = new List<Building>();

            // 更新进行中的生产计时
            var tempList = new List<Building>(productionRemaining.Keys);
            foreach (var b in tempList)
            {
                if (b == null)
                {
                    buildingsToRemove.Add(b);
                    continue;
                }
                productionRemaining[b] -= Time.deltaTime;
                float remain = productionRemaining[b];
                float total = productionTotal[b];
                if (remain > 0f)
                {
                    TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.ProductionProgress
                    {
                        building = b,
                        unitType = productionCurrentType[b],
                        remaining = remain,
                        total = total
                    });
                }
                else
                {
                    // 完成：生成单位
                    Unit.UnitType type = productionCurrentType[b];
                    ProduceUnitFromBuilding(b, type);
                    TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.ProductionCompleted { building = b, unit = allUnits.LastOrDefault() });
                    
                    // 清理生产状态
                    productionRemaining.Remove(b);
                    productionTotal.Remove(b);
                    productionCurrentType.Remove(b);
                    
                    // 应用生产冷却（与 BatchProductionSystem 集成）
                    ApplyProductionCooldown(b, type);
                }
            }

            // 启动新的生产（空闲且队列有条目）
            foreach (var kvp in productionQueues)
            {
                var building = kvp.Key;
                if (building == null)
                {
                    buildingsToRemove.Add(building);
                    continue;
                }
                var queue = kvp.Value;
                if (queue.Count == 0) continue;
                if (productionRemaining.ContainsKey(building)) continue; // 正在生产

                var nextType = queue.Dequeue();
                float prodTime = GetProductionTime(nextType);
                productionRemaining[building] = prodTime;
                productionTotal[building] = prodTime;
                productionCurrentType[building] = nextType;
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.ProductionQueueChanged { building = building, queueLength = queue.Count });
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.ProductionStarted { building = building, unitType = nextType, totalTime = prodTime });
            }

            foreach (var b in buildingsToRemove)
            {
                productionQueues.Remove(b);
                productionRemaining.Remove(b);
                productionTotal.Remove(b);
                productionCurrentType.Remove(b);
            }
        }
        
        /// <summary>
        /// 应用生产冷却（与 BatchProductionSystem 集成）
        /// </summary>
        private void ApplyProductionCooldown(Building building, Unit.UnitType unitType)
        {
            if (building == null) return;
            
            // 根据单位类型和建筑类型计算冷却时间
            float cooldownTime = CalculateProductionCooldown(building, unitType);
            
            if (cooldownTime > 0f)
            {
                SetBuildingProductionCooldown(building, cooldownTime);
                
                // 通知 BatchProductionSystem 更新效率
                if (BatchProductionSystem.Instance != null)
                {
                    // 这里可以添加与 BatchProductionSystem 的集成逻辑
                    Debug.Log($"UnitManager: 为 {building.buildingType} 应用生产冷却 {cooldownTime} 秒");
                }
            }
        }
        
        /// <summary>
        /// 计算生产冷却时间
        /// </summary>
        private float CalculateProductionCooldown(Building building, Unit.UnitType unitType)
        {
            if (building == null) return 0f;
            
            // 基础冷却时间
            float baseCooldown = 2f;
            
            // 根据单位类型调整
            switch (unitType)
            {
                case Unit.UnitType.Scout:
                    return baseCooldown * 0.5f; // 斥候冷却较短
                case Unit.UnitType.Engineer:
                    return baseCooldown * 0.8f; // 工程师中等冷却
                case Unit.UnitType.Tank:
                case Unit.UnitType.HeavyTank:
                    return baseCooldown * 2f; // 坦克冷却较长
                case Unit.UnitType.LightTank:
                    return baseCooldown * 1.5f; // 轻型坦克中等冷却
                case Unit.UnitType.Fighter:
                case Unit.UnitType.Bomber:
                    return baseCooldown * 3f; // 空军冷却最长
                default:
                    return baseCooldown;
            }
        }
        
        /// <summary>
        /// 获取单位预制体
        /// </summary>
        private GameObject GetUnitPrefab(Unit.UnitType unitType)
        {
            // 这里可以根据单位类型返回对应的预制体
            // 暂时返回第一个预制体作为占位
            return unitPrefabs.Length > 0 ? unitPrefabs[0] : null;
        }
        
        /// <summary>
        /// 检查是否可以生产单位
        /// </summary>
        public bool CanAffordUnit(Unit.UnitType unitType, GameEntity.Owner owner)
        {
            if (!unitConfigDict.ContainsKey(unitType))
                return false;
            
            var config = unitConfigDict[unitType];
            
            if (owner == GameEntity.Owner.Player)
            {
                return ResourceManager.Instance.CanAffordPlayerGold(config.cost);
            }
            else if (owner == GameEntity.Owner.AI)
            {
                return ResourceManager.Instance.CanAffordAIGold(config.cost);
            }
            
            return false;
        }
        
        /// <summary>
        /// 消耗单位资源
        /// </summary>
        private void SpendResourcesForUnit(Unit.UnitType unitType, GameEntity.Owner owner)
        {
            var config = unitConfigDict[unitType];
            
            if (owner == GameEntity.Owner.Player)
            {
                ResourceManager.Instance.SpendPlayerGold(config.cost);
            }
            else if (owner == GameEntity.Owner.AI)
            {
                ResourceManager.Instance.SpendAIGold(config.cost);
            }
        }
        
        /// <summary>
        /// 检查生成位置是否有效
        /// </summary>
        private bool IsValidSpawnPosition(Vector3 position)
        {
            if (position.x < 0 || position.x >= 20 || position.z < 0 || position.z >= 20)
                return false;
            foreach (var unit in allUnits)
            // 检查是否与其他单位重叠
            {
                if (Vector3.Distance(unit.transform.position, position) < 0.5f)
                    return false;
            }
            return true;
        }
        
        /// <summary>
        /// 获取生产位置
        /// </summary>
        private Vector3 GetSpawnPosition(Building building)
        {
            Vector3 forward = building.transform.forward;
            Vector3 spawnPos = building.transform.position + forward * 2f;
            if (!IsValidSpawnPosition(spawnPos))

            // 如果位置无效，尝试其他方向
            {
                Vector3[] directions = { Vector3.right, Vector3.left, Vector3.back };
                foreach (var dir in directions)
                {
                    spawnPos = building.transform.position + dir * 2f;
                    if (IsValidSpawnPosition(spawnPos))
                        break;
                }
            }
            return spawnPos;
        }
        
        /// <summary>
        /// 设置单位初始目标
        /// </summary>
        private void SetUnitInitialTarget(Unit unit, Building producer)
        {
            // 根据生产者类型设置不同的初始行为
            switch (producer.buildingType)
            {
                case Building.BuildingType.Barracks:
                case Building.BuildingType.Factory:
                    // 军事单位移动到前线
                    unit.SetTarget(GetFrontlinePosition(unit.owner));
                    break;
                case Building.BuildingType.Base:
                    // 工程师单位巡逻基地周围
                    unit.SetTarget(GetPatrolPosition(producer));
                    break;
            }
        }
        
        /// <summary>
        /// 获取前线位置
        /// </summary>
        private Vector3 GetFrontlinePosition(GameEntity.Owner owner)
        {
            // 简化的前线位置计算
            if (owner == GameEntity.Owner.Player)
                return new Vector3(10, 10, 0); // 地图中心
            else
                return new Vector3(10, 10, 0);
        }
        
        /// <summary>
        /// 获取巡逻位置
        /// </summary>
        private Vector3 GetPatrolPosition(Building building)
        {
            // 在基地周围随机巡逻
            Vector3 center = building.transform.position;
            Vector3 randomOffset = new Vector3(
                Random.Range(-5f, 5f),
                0,
                Random.Range(-5f, 5f)
            );
            
            return center + randomOffset;
        }
        
        /// <summary>
        /// 检查建筑是否可以生产指定单位
        /// </summary>
        private bool CanBuildingProduceUnit(Building.BuildingType buildingType, Unit.UnitType unitType)
        {
            // 根据建筑类型确定可以生产的单位
            switch (buildingType)
            {
                case Building.BuildingType.Base:
                    return unitType == Unit.UnitType.Engineer;
                case Building.BuildingType.Barracks:
                    return unitType == Unit.UnitType.Scout;
                case Building.BuildingType.Factory:
                    return unitType == Unit.UnitType.Tank || unitType == Unit.UnitType.LightTank;
                case Building.BuildingType.Airfield:
                    return unitType == Unit.UnitType.Fighter || unitType == Unit.UnitType.Bomber;
                default:
                    return false;
            }
        }
        
        /// <summary>
        /// 检查建筑是否可以生产
        /// </summary>
        private bool CanProduceFromBuilding(Building building)
        {
            // 检查建筑是否存活
            if (building.currentHealth <= 0) return false;

            // 检查生产冷却（这里需要建筑有冷却系统）
            // 暂时返回true
            return true;
        }
        
        /// <summary>
        /// 获取生产时间
        /// </summary>
        private float GetProductionTime(Unit.UnitType unitType)
        {
            if (!unitConfigDict.ContainsKey(unitType))
                return 5f; // 默认5秒
            
            return unitConfigDict[unitType].productionTime;
        }
        
        /// <summary>
        /// 设置建筑生产冷却
        /// </summary>
        private void SetBuildingProductionCooldown(Building building, float cooldownTime)
        {
            if (building == null) return;
            
            // 将冷却时间添加到生产剩余时间中
            if (productionRemaining.ContainsKey(building))
            {
                productionRemaining[building] += cooldownTime;
            }
            else
            {
                // 如果建筑不在生产中，创建一个虚拟的生产条目来应用冷却
                productionRemaining[building] = cooldownTime;
                productionTotal[building] = cooldownTime;
                productionCurrentType[building] = Unit.UnitType.Scout; // 占位类型
            }
            
            Debug.Log($"UnitManager: 为建筑 {building.buildingType} 设置生产冷却 {cooldownTime} 秒");
        }
        
        /// <summary>
        /// 摧毁单位
        /// </summary>
        public void DestroyUnit(Unit unit)
        {
            if (unit == null)
                return;
            
            Debug.Log($"UnitManager: 摧毁单位 {unit.unitType}");
            
            // 从列表中移除
            allUnits.Remove(unit);
            RemoveFromOwnerList(unit, unit.owner);
            
            // 触发事件
            OnUnitDestroyed?.Invoke(unit);
            
            // 销毁游戏对象
            Destroy(unit.gameObject);
        }
        
        /// 添加到所有者列表
        /// 添加到所有���列表
        /// </summary>
        private void AddToOwnerList(Unit unit, GameEntity.Owner owner)
        {
            switch (owner)
            {
                case GameEntity.Owner.Player:
                    playerUnits.Add(unit);
                    break;
                case GameEntity.Owner.AI:
                    aiUnits.Add(unit);
                    break;
            }
        }
        
        /// <summary>
        /// 从所有者列表移除
        /// </summary>
        private void RemoveFromOwnerList(Unit unit, GameEntity.Owner owner)
        {
            switch (owner)
            {
                case GameEntity.Owner.Player:
                    playerUnits.Remove(unit);
                    break;
                case GameEntity.Owner.AI:
                    aiUnits.Remove(unit);
                    break;
            }
        }
        
        /// <summary>
        /// 更新单位系统
        /// </summary>
        public void UpdateUnits()
        {
            // 处理生产队列
            ProcessProductionQueues();
            
            // 更新所有单位
            for (int i = allUnits.Count - 1; i >= 0; i--)
            {
                if (allUnits[i] == null)
                {
                    allUnits.RemoveAt(i);
                    continue;
                }
                
                allUnits[i].Update();
            }
        }
        
        #region 查询方法
        
        /// <summary>
        /// 获取指定类型和所有者的单位数量
        /// </summary>
        public int GetUnitCount(Unit.UnitType unitType, GameEntity.Owner owner)
        {
            List<Unit> targetList = GetOwnerUnits(owner);
            return targetList.Count(u => u.unitType == unitType);
        }
        
        /// 获取所有者单位列表
        /// 获取所有者单位��表
        /// </summary>
        private List<Unit> GetOwnerUnits(GameEntity.Owner owner)
        {
            switch (owner)
            {
                case GameEntity.Owner.Player:
                    return playerUnits;
                case GameEntity.Owner.AI:
                    return aiUnits;
                default:
                    return new List<Unit>();
            }
        }
        
        /// <summary>
        /// 获取所有单位
        /// </summary>
        public List<Unit> GetAllUnits()
        {
            return new List<Unit>(allUnits);
        }
        
        /// <summary>
        /// 获取玩家单位
        /// </summary>
        public List<Unit> GetPlayerUnits()
        {
            return new List<Unit>(playerUnits);
        }
        
        /// <summary>
        /// 获取AI单位
        /// </summary>
        public List<Unit> GetAIUnits()
        {
            return new List<Unit>(aiUnits);
        }
        
        /// <summary>
        /// 获取指定位置附近的单位
        /// </summary>
        public List<Unit> GetUnitsNearPosition(Vector3 position, float radius)
        {
            List<Unit> nearbyUnits = new List<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (Vector3.Distance(unit.transform.position, position) <= radius)
                {
                    nearbyUnits.Add(unit);
                }
            }
            
            return nearbyUnits;
        }
        
        /// <summary>
        /// 获取指定位置附近指定所有者的单位
        /// </summary>
        public List<Unit> GetUnitsNearPosition(Vector3 position, float radius, GameEntity.Owner owner)
        {
            List<Unit> nearbyUnits = new List<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (unit.owner == owner && Vector3.Distance(unit.transform.position, position) <= radius)
                {
                    nearbyUnits.Add(unit);
                }
            }
            
            return nearbyUnits;
        }
        
        #endregion
        
        /// <summary>
        /// 清理单位系统
        /// </summary>
        public void Cleanup()
        {
            // 销毁所有单位
            foreach (var unit in allUnits)
            {
                if (unit != null)
                    Destroy(unit.gameObject);
            }
            
            // 清空列表
            allUnits.Clear();
            playerUnits.Clear();
            aiUnits.Clear();
            
            // 清空生产队列
            productionQueues.Clear();
            productionRemaining.Clear();
            productionTotal.Clear();
            productionCurrentType.Clear();

            // 重置ID计数器
            nextUnitId = 1;
            
            Debug.Log("UnitManager: 单位系统已清理");
        }

        /// <summary>
        /// 替换指定建筑生产队列中下一个 fromType 为 toType（不影响当前正在生产的条目）。
        /// 返回是否成功替换。
        /// </summary>
        public bool ReplaceNextInQueue(Building building, Unit.UnitType fromType, Unit.UnitType toType)
        {
            if (building == null) return false;
            if (!productionQueues.TryGetValue(building, out var q) || q.Count == 0) return false;
            var list = new List<Unit.UnitType>(q);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == fromType)
                {
                    list[i] = toType;
                    q.Clear();
                    foreach (var t in list) q.Enqueue(t);
                    TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.ProductionQueueChanged { building = building, queueLength = q.Count });
                    return true;
                }
            }
            return false;
        }
        /// <summary>
        /// 供批量生产系统直接生成单位（绕过队列）。质量缩放在外部调用。
        /// </summary>
        public Unit ImmediateProduce(Building building, Unit.UnitType unitType)
        {
            if (building == null) return null;
            Vector3 spawnPosition = GetSpawnPosition(building);
            return ProduceUnit(unitType, spawnPosition, building.owner, building);
        }
    }
    
    /// <summary>
    /// 单位配置
    /// </summary>
    [System.Serializable]
    public class UnitConfig
    {
        public Unit.UnitType unitType;
        public Unit.UnitClass unitClass = Unit.UnitClass.Infantry; // NEW: unit class for counter logic
        public string unitName;
        public int cost;
        public int maxHealth;
        public int attackDamage;
        public float attackRange;
        public float attackSpeed;
        public float moveSpeed;
        public float productionTime;
        public string description;
        // 新增：与 ConfigManager.UnitConfig 对齐的数据驱动字段
        public float visionRange = 0f;
        public bool canCapture = false;
        public string role;
        public float dpsScore;
        public float durabilityScore;
    }
}

using System.Collections.Generic;

namespace TD_RTS.Core
{
    // Renamed to UnitRegistry to avoid collision with a MonoBehaviour UnitManager
    public static class UnitRegistry
    {
        private static readonly List<Unit> units = new List<Unit>();

        public static void RegisterUnit(Unit u)
        {
            if (u == null) return;
            if (!units.Contains(u)) units.Add(u);
        }

        public static void UnregisterUnit(Unit u)
        {
            if (u == null) return;
            units.Remove(u);
        }

        public static IEnumerable<Unit> GetAll() => units;
    }
}

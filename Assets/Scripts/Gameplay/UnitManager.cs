using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 单位管理器
/// 负责管理所有游戏单位的创建、更新和销毁
/// </summary>
public class UnitManager : Singleton<UnitManager>
    {
        [Header("单位配置")]
        public UnitConfig unitConfig;
        
        [Header("单位预制体")]
        public GameObject[] unitPrefabs;
        
        [Header("对象池")]
        public int poolSize = 100;
        
        // 单位列表
        private List<Unit> allUnits = new List<Unit>();
        private List<Unit> playerUnits = new List<Unit>();
        private List<Unit> enemyUnits = new List<Unit>();
        
        // 对象池
        private Dictionary<string, Queue<Unit>> unitPools = new Dictionary<string, Queue<Unit>>();

        protected override void OnInitialize()
        {
            base.OnInitialize();

            // 注册事件监听
            EventManager.Subscribe(GameEvents.UnitCreated, OnUnitCreated);
            EventManager.Subscribe(GameEvents.UnitDestroyed, OnUnitDestroyed);
            EventManager.Subscribe(GameEvents.UnitAttacked, OnUnitAttacked);

            // 创建单位配置
            if (unitConfig == null)
            {
                unitConfig = CreateDefaultUnitConfig();
            }

            // 初始化对象池
            InitializeObjectPools();

            Debug.Log("单位管理器初始化完成");
        }

        protected override void OnCleanup()
        {
            base.OnCleanup();

            // 取消事件监听
            EventManager.Unsubscribe(GameEvents.UnitCreated, OnUnitCreated);
            EventManager.Unsubscribe(GameEvents.UnitDestroyed, OnUnitDestroyed);
            EventManager.Unsubscribe(GameEvents.UnitAttacked, OnUnitAttacked);
        }

        /// <summary>
        /// 保存单位管理器数据
        /// </summary>
        public void SaveData()
        {
            // 保存单位配置
            if (unitConfig != null)
            {
                DataManager.SaveData("unit_config", unitConfig);
            }

            // 保存单位列表
            List<UnitData> unitDataList = new List<UnitData>();
            foreach (Unit unit in allUnits)
            {
                if (unit != null)
                {
                    unitDataList.Add(unit.GetUnitData());
                }
            }
            DataManager.SaveData("units", unitDataList);

            Debug.Log($"保存了 {unitDataList.Count} 个单位数据");
        }

        /// <summary>
        /// 加载单位管理器数据
        /// </summary>
        public void LoadData()
        {
            // 加载单位配置
            unitConfig = DataManager.LoadData<UnitConfig>("unit_config");
            if (unitConfig == null)
            {
                unitConfig = CreateDefaultUnitConfig();
            }

            // 加载单位列表
            List<UnitData> unitDataList = DataManager.LoadData<List<UnitData>>("units");
            if (unitDataList != null)
            {
                foreach (UnitData data in unitDataList)
                {
                    // 重新创建单位
                    Unit unit = CreateUnit(data.unitType.ToString(), data.position, data.owner == Unit.Owner.Player);
                    if (unit != null)
                    {
                        unit.LoadUnitData(data);
                    }
                }
                Debug.Log($"加载了 {unitDataList.Count} 个单位数据");
            }
        }

        /// <summary>
        /// 单位创建事件处理
        /// </summary>
        private void OnUnitCreated(Unit unit)
        {
            // 处理单位创建事件
            if (unit != null)
            {
                allUnits.Add(unit);
                if (unit.owner == Unit.Owner.Player)
                    playerUnits.Add(unit);
                else
                    enemyUnits.Add(unit);
            }
        }

        /// <summary>
        /// 单位销毁事件处理
        /// </summary>
        private void OnUnitDestroyed(Unit unit)
        {
            // 处理单位销毁事件
            if (unit != null)
            {
                allUnits.Remove(unit);
                if (unit.owner == Unit.Owner.Player)
                    playerUnits.Remove(unit);
                else
                    enemyUnits.Remove(unit);
            }
        }

        /// <summary>
        /// 单位被攻击事件处理
        /// </summary>
        private void OnUnitAttacked(Unit unit, Unit attacker)
        {
            // 处理单位被攻击事件
            // 可以在这里触发防御逻辑
        }

        /// <summary>
        /// 创建默认单位配置
        /// </summary>
        UnitConfig CreateDefaultUnitConfig()
        {
            UnitConfig config = ScriptableObject.CreateInstance<UnitConfig>();
            config.InitializeDefault();
            return config;
        }

        /// <summary>
        /// 初始化对象池
        /// </summary>
        void InitializeObjectPools()
        {
            if (unitPrefabs != null)
            {
                foreach (var prefab in unitPrefabs)
                {
                    if (prefab != null)
                    {
                        string unitType = prefab.name;
                        unitPools[unitType] = new Queue<Unit>();

                        // 预创建单位对象（对象池预热以减少运行时分配）
                        for (int i = 0; i < poolSize; i++)
                        {
                            GameObject unitObj = Instantiate(prefab);
                            Unit unit = unitObj.GetComponent<Unit>();

                            if (unit == null)
                            {
                                unit = unitObj.AddComponent<Unit>();
                            }

                            unitObj.SetActive(false);
                            unitPools[unitType].Enqueue(unit);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 创建单位
        /// </summary>
        public Unit CreateUnit(string unitType, Vector3 position, bool isPlayerUnit = true)
        {
            Unit unit = GetUnitFromPool(unitType);

            if (unit != null)
            {
                // 设置单位属性
                unit.transform.position = position;
                unit.SetUnitType(unitType);
                unit.SetIsPlayerUnit(isPlayerUnit);
                unit.SetActive(true);

                // 添加到单位列表
                allUnits.Add(unit);

                if (isPlayerUnit)
                {
                    playerUnits.Add(unit);
                }
                else
                {
                    enemyUnits.Add(unit);
                }

                // 触发事件
                EventManager.Trigger(GameEvents.UnitCreated, unit);

                Debug.Log($"创建单位: {unitType} at {position}");
            }
            else
            {
                Debug.LogError($"无法创建单位: {unitType}");
            }

            return unit;
        }

        /// <summary>
        /// 从对象池获取单位
        /// </summary>
        Unit GetUnitFromPool(string unitType)
        {
            if (unitPools.ContainsKey(unitType) && unitPools[unitType].Count > 0)
            {
                return unitPools[unitType].Dequeue();
            }
            
            // 如果对象池为空，创建新单位（降级方案）
            GameObject prefab = GetUnitPrefab(unitType);
            if (prefab != null)
            {
                GameObject unitObj = Instantiate(prefab);
                Unit unit = unitObj.GetComponent<Unit>();
                
                if (unit == null)
                {
                    unit = unitObj.AddComponent<Unit>();
                }
                
                return unit;
            }
            
            return null;
        }
        
        /// <summary>
        /// 获取单位预制体
        /// </summary>
        GameObject GetUnitPrefab(string unitType)
        {
            if (unitPrefabs != null)
            {
                foreach (var prefab in unitPrefabs)
                {
                    if (prefab != null && prefab.name == unitType)
                    {
                        return prefab;
                    }
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 销毁单位
        /// </summary>
        public void DestroyUnit(Unit unit)
        {
            if (unit != null)
            {
                // 从单位列表移除
                allUnits.Remove(unit);
                playerUnits.Remove(unit);
                enemyUnits.Remove(unit);

                // 触发事件
                EventManager.Trigger(GameEvents.UnitDestroyed, unit);

                // 回收到对象池（非销毁，以便复用）
                ReturnUnitToPool(unit);                Debug.Log($"销毁单位: {unit.unitType}");
            }
        }

        /// <summary>
        /// 将单位回收到对象池
        /// </summary>
        void ReturnUnitToPool(Unit unit)
        {
            if (unit != null)
            {
                unit.SetActive(false);
                unit.transform.position = Vector3.zero;

                if (unitPools.ContainsKey(unit.unitType))
                {
                    unitPools[unit.unitType].Enqueue(unit);
                }
                else
                {
                    // 若无对应池则销毁 GameObject，避免泄露
                    Destroy(unit.gameObject);
                }
            }
        }

        /// <summary>
        /// 更新所有单位
        /// </summary>
        public void UpdateUnits()
        {
            // 反向循环以安全处理在 UpdateUnit 中可能触发的销毁
            for (int i = allUnits.Count - 1; i >= 0; i--)
            {
                if (allUnits[i] != null)
                {
                    allUnits[i].UpdateUnit();
                }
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
        /// 获取敌方单位
        /// </summary>
        public List<Unit> GetEnemyUnits()
        {
            return new List<Unit>(enemyUnits);
        }
        
        /// <summary>
        /// 获取指定类型的单位
        /// </summary>
        public List<Unit> GetUnitsByType(string unitType)
        {
            List<Unit> units = new List<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (unit != null && unit.unitType == unitType)
                {
                    units.Add(unit);
                }
            }
            
            return units;
        }
        
        /// <summary>
        /// 获取指定范围内的单位
        /// </summary>
        public List<Unit> GetUnitsInRange(Vector3 position, float range)
        {
            List<Unit> units = new List<Unit>();
            
            foreach (var unit in allUnits)
            {
                if (unit != null)
                {
                    float distance = Vector3.Distance(unit.transform.position, position);
                    if (distance <= range)
                    {
                        units.Add(unit);
                    }
                }
            }
            
            return units;
        }
        
        /// <summary>
        /// 获取最近的单位
        /// </summary>
        public Unit GetNearestUnit(Vector3 position, bool isPlayerUnit = true)
        {
            Unit nearestUnit = null;
            float nearestDistance = float.MaxValue;
            
            List<Unit> targetUnits = isPlayerUnit ? playerUnits : enemyUnits;
            
            foreach (var unit in targetUnits)
            {
                if (unit != null)
                {
                    float distance = Vector3.Distance(unit.transform.position, position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestUnit = unit;
                    }
                }
            }
            
            return nearestUnit;
        }
        
        /// <summary>
        /// 清除所有单位
        /// </summary>
        public void ClearAllUnits()
        {
            for (int i = allUnits.Count - 1; i >= 0; i--)
            {
                if (allUnits[i] != null)
                {
                    DestroyUnit(allUnits[i]);
                }
            }
            
            allUnits.Clear();
            playerUnits.Clear();
            enemyUnits.Clear();
        }
        
        void Update()
        {
            UpdateUnits();
        }
    }

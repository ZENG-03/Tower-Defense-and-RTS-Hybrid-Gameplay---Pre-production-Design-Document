using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Data;

/// <summary>
/// 建筑管理器
/// 负责管理所有建筑的生命周期
/// </summary>
public class BuildingManager : Singleton<BuildingManager>
    {
        [Header("建筑配置")]
        public BuildingConfig buildingConfig;
        
        [Header("建筑预制体")]
        public GameObject[] buildingPrefabs;
        
        [Header("对象池")]
        public int poolSize = 50;
        
        // 建筑列表
        private List<Building> allBuildings = new List<Building>();
        private List<Building> playerBuildings = new List<Building>();
        private List<Building> enemyBuildings = new List<Building>();
        
        // 对象池
        private Dictionary<string, Queue<Building>> buildingPools = new Dictionary<string, Queue<Building>>();

        protected override void OnInitialize()
        {
            base.OnInitialize();

            // 注册事件监听
            EventManager.Subscribe(GameEvents.BuildingCreated, OnBuildingCreated);
            EventManager.Subscribe(GameEvents.BuildingDestroyed, OnBuildingDestroyed);
            EventManager.Subscribe(GameEvents.BuildingUpgraded, OnBuildingUpgraded);
            EventManager.Subscribe(GameEvents.BuildingAttacked, OnBuildingAttacked);

            // 创建建筑配置
            if (buildingConfig == null)
            {
                buildingConfig = CreateDefaultBuildingConfig();
            }

            // 初始化对象池
            InitializeObjectPools();

            Debug.Log("建筑管理器初始化完成");
        }

        protected override void OnCleanup()
        {
            base.OnCleanup();

            // 取消事件监听
            EventManager.Unsubscribe(GameEvents.BuildingCreated, OnBuildingCreated);
            EventManager.Unsubscribe(GameEvents.BuildingDestroyed, OnBuildingDestroyed);
            EventManager.Unsubscribe(GameEvents.BuildingUpgraded, OnBuildingUpgraded);
            EventManager.Unsubscribe(GameEvents.BuildingAttacked, OnBuildingAttacked);
        }

        /// <summary>
        /// 保存建筑管理器数据
        /// </summary>
        public void SaveData()
        {
            // 保存建筑配置
            if (buildingConfig != null)
            {
                DataManager.SaveData("building_config", buildingConfig);
            }

            // 保存建筑列表
            List<BuildingData> buildingDataList = new List<BuildingData>();
            foreach (Building building in allBuildings)
            {
                if (building != null)
                {
                    buildingDataList.Add(building.GetBuildingData());
                }
            }
            DataManager.SaveData("buildings", buildingDataList);

            Debug.Log($"保存了 {buildingDataList.Count} 个建筑数据");
        }

        /// <summary>
        /// 加载建筑管理器数据
        /// </summary>
        public void LoadData()
        {
            // 加载建筑配置
            buildingConfig = DataManager.LoadData<BuildingConfig>("building_config");
            if (buildingConfig == null)
            {
                buildingConfig = CreateDefaultBuildingConfig();
            }

            // 加载建筑列表
            List<BuildingData> buildingDataList = DataManager.LoadData<List<BuildingData>>("buildings");
            if (buildingDataList != null)
            {
                foreach (BuildingData data in buildingDataList)
                {
                    // 重新创建建筑
                    Building building = CreateBuilding(data.buildingType.ToString(), data.position, data.owner == Building.Owner.Player);
                    if (building != null)
                    {
                        building.LoadBuildingData(data);
                    }
                }
                Debug.Log($"加载了 {buildingDataList.Count} 个建筑数据");
            }
        }

        /// <summary>
        /// 建筑创建事件处理
        /// </summary>
        private void OnBuildingCreated(Building building)
        {
            // 处理建筑创建事件
            if (building != null)
            {
                allBuildings.Add(building);
                if (building.owner == Building.Owner.Player)
                    playerBuildings.Add(building);
                else
                    enemyBuildings.Add(building);
            }
        }

        /// <summary>
        /// 建筑销毁事件处理
        /// </summary>
        private void OnBuildingDestroyed(Building building)
        {
            // 处理建筑销毁事件
            if (building != null)
            {
                allBuildings.Remove(building);
                if (building.owner == Building.Owner.Player)
                    playerBuildings.Remove(building);
                else
                    enemyBuildings.Remove(building);
            }
        }

        /// <summary>
        /// 建筑升级事件处理
        /// </summary>
        private void OnBuildingUpgraded(Building building)
        {
            // 处理建筑升级事件
            // 可以在这里更新建筑统计信息
        }

        /// <summary>
        /// 建筑被攻击事件处理
        /// </summary>
        private void OnBuildingAttacked(Building building, Unit attacker)
        {
            // 处理建筑被攻击事件
            // 可以在这里触发防御逻辑
        }

        /// <summary>
        /// 创建默认建筑配置
        /// </summary>
        BuildingConfig CreateDefaultBuildingConfig()
        {
            BuildingConfig config = ScriptableObject.CreateInstance<BuildingConfig>();
            config.InitializeDefault();
            return config;
        }
        
        /// <summary>
        /// 初始化对象池
        /// </summary>
        void InitializeObjectPools()
        {
            if (buildingPrefabs != null)
            {
                foreach (var prefab in buildingPrefabs)
                {
                    if (prefab != null)
                    {
                        string buildingType = prefab.name;
                        buildingPools[buildingType] = new Queue<Building>();
                        
                        // 预创建建筑对象
                        for (int i = 0; i < poolSize; i++)
                        {
                            GameObject buildingObj = Instantiate(prefab);
                            Building building = buildingObj.GetComponent<Building>();
                            
                            if (building == null)
                            {
                                building = buildingObj.AddComponent<Building>();
                            }
                            
                            buildingObj.SetActive(false);
                            buildingPools[buildingType].Enqueue(building);
                        }
                    }
                }
            }
        }
        
        /// <summary>
        /// 创建建筑
        /// </summary>
        public Building CreateBuilding(string buildingType, Vector3 position, bool isPlayerBuilding = true)
        {
            Building building = GetBuildingFromPool(buildingType);
            
            if (building != null)
            {
                // 设置建筑属性
                building.transform.position = position;
                building.SetBuildingType(buildingType);
                building.SetIsPlayerBuilding(isPlayerBuilding);
                building.SetActive(true);
                
                // 添加到建筑列表
                allBuildings.Add(building);
                
                if (isPlayerBuilding)
                {
                    playerBuildings.Add(building);
                }
                else
                {
                    enemyBuildings.Add(building);
                }
                
                // 触发事件
                EventManager.Trigger(GameEvents.BuildingCreated, building);

                Debug.Log($"创建建筑: {buildingType} at {position}");
            }
            else
            {
                Debug.LogError($"无法创建建筑: {buildingType}");
            }
            
            return building;
        }
        
        /// <summary>
        /// 从对象池获取建筑
        /// </summary>
        Building GetBuildingFromPool(string buildingType)
        {
            if (buildingPools.ContainsKey(buildingType) && buildingPools[buildingType].Count > 0)
            {
                return buildingPools[buildingType].Dequeue();
            }
            
            // 如果对象池为空，创建新建筑
            GameObject prefab = GetBuildingPrefab(buildingType);
            if (prefab != null)
            {
                GameObject buildingObj = Instantiate(prefab);
                Building building = buildingObj.GetComponent<Building>();
                
                if (building == null)
                {
                    building = buildingObj.AddComponent<Building>();
                }
                
                return building;
            }
            
            return null;
        }
        
        /// <summary>
        /// 获取建筑预制体
        /// </summary>
        GameObject GetBuildingPrefab(string buildingType)
        {
            if (buildingPrefabs != null)
            {
                foreach (var prefab in buildingPrefabs)
                {
                    if (prefab != null && prefab.name == buildingType)
                    {
                        return prefab;
                    }
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 销毁建筑
        /// </summary>
        public void DestroyBuilding(Building building)
        {
            if (building != null)
            {
                // 从建筑列表移除
                allBuildings.Remove(building);
                playerBuildings.Remove(building);
                enemyBuildings.Remove(building);
                
                // 触发事件
                EventManager.Trigger(GameEvents.BuildingDestroyed, building);

                // 回收到对象池
                ReturnBuildingToPool(building);
                
                Debug.Log($"销毁建筑: {building.buildingType}");
            }
        }
        
        /// <summary>
        /// 将建筑回收到对象池
        /// </summary>
        void ReturnBuildingToPool(Building building)
        {
            if (building != null)
            {
                building.SetActive(false);
                building.transform.position = Vector3.zero;
                
                if (buildingPools.ContainsKey(building.buildingType))
                {
                    buildingPools[building.buildingType].Enqueue(building);
                }
                else
                {
                    Destroy(building.gameObject);
                }
            }
        }
        
        /// <summary>
        /// 升级建筑
        /// </summary>
        public bool UpgradeBuilding(Building building)
        {
            if (building != null && building.CanUpgrade())
            {
                building.Upgrade();
                EventManager.Trigger(GameEvents.BuildingUpgraded, building);

                Debug.Log($"升级建筑: {building.buildingType} to level {building.level}");
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 更新所有建筑
        /// </summary>
        public void UpdateBuildings()
        {
            for (int i = allBuildings.Count - 1; i >= 0; i--)
            {
                if (allBuildings[i] != null)
                {
                    allBuildings[i].UpdateBuilding();
                }
            }
        }
        
        /// <summary>
        /// 获取所有建筑
        /// </summary>
        public List<Building> GetAllBuildings()
        {
            return new List<Building>(allBuildings);
        }
        
        /// <summary>
        /// 获取玩家建筑
        /// </summary>
        public List<Building> GetPlayerBuildings()
        {
            return new List<Building>(playerBuildings);
        }
        
        /// <summary>
        /// 获取敌方建筑
        /// </summary>
        public List<Building> GetEnemyBuildings()
        {
            return new List<Building>(enemyBuildings);
        }
        
        /// <summary>
        /// 获取指定类型的建筑
        /// </summary>
        public List<Building> GetBuildingsByType(string buildingType)
        {
            List<Building> buildings = new List<Building>();
            
            foreach (var building in allBuildings)
            {
                if (building != null && building.buildingType == buildingType)
                {
                    buildings.Add(building);
                }
            }
            
            return buildings;
        }
        
        /// <summary>
        /// 获取指定范围内的建筑
        /// </summary>
        public List<Building> GetBuildingsInRange(Vector3 position, float range)
        {
            List<Building> buildings = new List<Building>();
            
            foreach (var building in allBuildings)
            {
                if (building != null)
                {
                    float distance = Vector3.Distance(building.transform.position, position);
                    if (distance <= range)
                    {
                        buildings.Add(building);
                    }
                }
            }
            
            return buildings;
        }
        
        /// <summary>
        /// 检查位置是否可以建造
        /// </summary>
        public bool CanBuildAtPosition(Vector3 position, string buildingType)
        {
            // 检查是否有其他建筑
            foreach (var building in allBuildings)
            {
                if (building != null && building.isActive)
                {
                    float distance = Vector3.Distance(building.transform.position, position);
                    if (distance < 2f) // 最小建造距离
                    {
                        return false;
                    }
                }
            }
            
            // 检查地形是否适合建造
            // 这里可以添加地形检查逻辑
            
            return true;
        }
        
        /// <summary>
        /// 清除所有建筑
        /// </summary>
        public void ClearAllBuildings()
        {
            for (int i = allBuildings.Count - 1; i >= 0; i--)
            {
                if (allBuildings[i] != null)
                {
                    DestroyBuilding(allBuildings[i]);
                }
            }
            
            allBuildings.Clear();
            playerBuildings.Clear();
            enemyBuildings.Clear();
        }
        
        void Update()
        {
            UpdateBuildings();
        }
    }

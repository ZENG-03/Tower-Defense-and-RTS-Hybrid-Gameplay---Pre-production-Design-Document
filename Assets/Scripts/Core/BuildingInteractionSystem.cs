using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 建筑交互系统
    /// 负责处理建筑的占领、摧毁、修复等交互逻辑
    /// </summary>
    public class BuildingInteractionSystem : MonoBehaviour
    {
        public static BuildingInteractionSystem Instance { get; private set; }
        
        [Header("占领配置")]
        public float defaultCaptureTime = 10f;
        public float captureRange = 1.5f;
        public float captureSpeedMultiplier = 1f;
        
        [Header("摧毁配置")]
        public float defaultDestroyTime = 5f;
        public int defaultDestroyReward = 50;
        public int defaultRecycleReward = 25;
        
        [Header("修复配置")]
        public float repairSpeed = 20f;
        public float repairCostPerHP = 0.5f;
        public float repairRange = 1.5f;
        
        // 建筑类型到占领时间的映射
        public Dictionary<Building.BuildingType, float> captureTimeConfig;
        
        // 建筑类型到摧毁奖励的映射
        public Dictionary<Building.BuildingType, int> destroyRewardConfig;
        
        // 建筑类型到回收奖励的映射
        public Dictionary<Building.BuildingType, int> recycleRewardConfig;
        
        // 建筑健康状态
        public enum BuildingHealthState
        {
            Healthy,        // 健康
            Damaged,        // 受损
            Critical,       // 严重受损
            Destroyed       // 已摧毁
        }
        
        // 建筑交互状态
        public enum BuildingInteractionState
        {
            None,           // 无交互
            CanCapture,     // 可占领
            CanDestroy,     // 可摧毁
            CanRepair,      // 可修复
            Capturing,      // 占领中
            Destroying,     // 摧毁中
            Repairing       // 修复中
        }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                InitializeConfigs();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 初始化配置
        /// </summary>
        void InitializeConfigs()
        {
            captureTimeConfig = new Dictionary<Building.BuildingType, float>
            {
                { Building.BuildingType.Generic, 10f },
                { Building.BuildingType.ResourcePoint, 15f },
                { Building.BuildingType.Outpost, 20f },
                { Building.BuildingType.TechPointNode, 25f },
                { Building.BuildingType.Headquarters, 60f },
                { Building.BuildingType.Barracks, 30f },
                { Building.BuildingType.Factory, 40f },
                { Building.BuildingType.Airfield, 45f },
                { Building.BuildingType.CannonTower, 35f },
                { Building.BuildingType.AAGun, 30f }
            };
            
            destroyRewardConfig = new Dictionary<Building.BuildingType, int>
            {
                { Building.BuildingType.Generic, 25 },
                { Building.BuildingType.ResourcePoint, 50 },
                { Building.BuildingType.Outpost, 75 },
                { Building.BuildingType.TechPointNode, 100 },
                { Building.BuildingType.Headquarters, 500 },
                { Building.BuildingType.Barracks, 150 },
                { Building.BuildingType.Factory, 200 },
                { Building.BuildingType.Airfield, 250 },
                { Building.BuildingType.CannonTower, 100 },
                { Building.BuildingType.AAGun, 80 }
            };
            
            recycleRewardConfig = new Dictionary<Building.BuildingType, int>
            {
                { Building.BuildingType.Generic, 12 },
                { Building.BuildingType.ResourcePoint, 25 },
                { Building.BuildingType.Outpost, 37 },
                { Building.BuildingType.TechPointNode, 50 },
                { Building.BuildingType.Headquarters, 250 },
                { Building.BuildingType.Barracks, 75 },
                { Building.BuildingType.Factory, 100 },
                { Building.BuildingType.Airfield, 125 },
                { Building.BuildingType.CannonTower, 50 },
                { Building.BuildingType.AAGun, 40 }
            };
            
            Debug.Log("BuildingInteractionSystem: 配置初始化完成");
        }
        
        /// <summary>
        /// 获取建筑健康状态
        /// </summary>
        public BuildingHealthState GetHealthState(float currentHealth, float maxHealth)
        {
            if (currentHealth <= 0) return BuildingHealthState.Destroyed;
            if (currentHealth <= maxHealth * 0.25f) return BuildingHealthState.Critical;
            if (currentHealth <= maxHealth * 0.75f) return BuildingHealthState.Damaged;
            return BuildingHealthState.Healthy;
        }
        
        /// <summary>
        /// 获取建筑交互状态
        /// </summary>
        public BuildingInteractionState GetInteractionState(Building building)
        {
            if (building == null) return BuildingInteractionState.None;
            
            // 如果建筑已摧毁
            if (building.currentHealth <= 0) return BuildingInteractionState.None;
            
            // 如果正在占领
            if (building.capturingUnits.Count > 0) return BuildingInteractionState.Capturing;
            
            // 如果正在摧毁
            if (building.isBeingDestroyed) return BuildingInteractionState.Destroying;
            
            // 如果正在修复
            if (building.repairingEngineer != null) return BuildingInteractionState.Repairing;
            
            // 根据建筑状态和所有者判断可进行的交互
            if (building.owner == GameEntity.Owner.Neutral || 
                building.owner == GameEntity.Owner.AI)
            {
                return BuildingInteractionState.CanCapture;
            }
            else if (building.owner == GameEntity.Owner.Player)
            {
                if (building.currentHealth < building.maxHealth)
                {
                    return BuildingInteractionState.CanRepair;
                }
                else
                {
                    return BuildingInteractionState.CanDestroy;
                }
            }
            
            return BuildingInteractionState.None;
        }
        
        /// <summary>
        /// 计算摧毁奖励
        /// </summary>
        public int CalculateDestroyReward(Building building)
        {
            if (building == null) return 0;
            
            if (destroyRewardConfig.ContainsKey(building.buildingType))
            {
                return destroyRewardConfig[building.buildingType];
            }
            
            return defaultDestroyReward;
        }
        
        /// <summary>
        /// 计算回收奖励
        /// </summary>
        public int CalculateRecycleReward(Building building)
        {
            if (building == null) return 0;
            
            if (recycleRewardConfig.ContainsKey(building.buildingType))
            {
                return recycleRewardConfig[building.buildingType];
            }
            
            return defaultRecycleReward;
        }
        
        /// <summary>
        /// 检查单位是否可以占领建筑
        /// </summary>
        public bool CanUnitCaptureBuilding(Unit unit, Building building)
        {
            if (unit == null || building == null) return false;
            if (unit.currentHealth <= 0) return false;
            if (building.currentHealth <= 0) return false;
            if (unit.owner == building.owner) return false;
            
            // 检查距离
            float distance = Vector3.Distance(unit.transform.position, building.transform.position);
            if (distance > captureRange) return false;
            
            // 检查单位是否具备占领能力
            if (!unit.CanCaptureBuildings()) return false;
            
            return true;
        }
        
        /// <summary>
        /// 检查单位是否可以修复建筑
        /// </summary>
        public bool CanUnitRepairBuilding(Unit unit, Building building)
        {
            if (unit == null || building == null) return false;
            if (unit.currentHealth <= 0) return false;
            if (building.currentHealth <= 0) return false;
            if (unit.owner != building.owner) return false;
            if (building.currentHealth >= building.maxHealth) return false;
            
            // 检查距离
            float distance = Vector3.Distance(unit.transform.position, building.transform.position);
            if (distance > repairRange) return false;
            
            // 检查单位类型（工程师可以修复）
            if (unit.unitType != Unit.UnitType.Engineer) return false;
            
            return true;
        }
        
        /// <summary>
        /// 获取建筑的占领时间
        /// </summary>
        public float GetCaptureTime(Building.BuildingType buildingType)
        {
            if (captureTimeConfig.ContainsKey(buildingType))
            {
                return captureTimeConfig[buildingType];
            }
            
            return defaultCaptureTime;
        }
        
        /// <summary>
        /// 设置建筑的占领时间
        /// </summary>
        public void SetCaptureTime(Building.BuildingType buildingType, float time)
        {
            if (captureTimeConfig.ContainsKey(buildingType))
            {
                captureTimeConfig[buildingType] = time;
            }
            else
            {
                captureTimeConfig.Add(buildingType, time);
            }
            
            Debug.Log($"BuildingInteractionSystem: 设置 {buildingType} 的占领时间为 {time} 秒");
        }
        
        /// <summary>
        /// 更新系统（处理全局逻辑）
        /// </summary>
        void Update()
        {
            // 这里可以添加全局的建筑交互逻辑
            // 例如：检查所有建筑的交互状态、处理超时的交互等
        }
        
        /// <summary>
        /// 清理系统
        /// </summary>
        public void Cleanup()
        {
            captureTimeConfig?.Clear();
            destroyRewardConfig?.Clear();
            recycleRewardConfig?.Clear();
            
            Debug.Log("BuildingInteractionSystem: 系统已清理");
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
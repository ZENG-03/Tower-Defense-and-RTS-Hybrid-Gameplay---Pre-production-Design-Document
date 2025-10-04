using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 工程师单位
    /// 负责修理建筑和占领建筑
    /// </summary>
    public class Engineer : Unit
    {
        [Header("工程师属性")]
        public float repairSpeed = 20f; // 每秒修复血量
        public float repairRange = 1.5f;
        public Building targetBuilding;
        public bool isRepairing = false;
        
        private void Update()
        {
            base.Update();
            
            if (isRepairing && targetBuilding != null)
            {
                ProcessRepair();
            }
        }
        
        /// <summary>
        /// 开始修理建筑
        /// </summary>
        public void StartRepair(Building building)
        {
            if (!CanRepair(building)) return;
            
            targetBuilding = building;
            isRepairing = true;
            building.StartRepair(this);
            
            // 移动到建筑旁边
            SetTarget(building.transform.position);
            
            Debug.Log($"工程师开始修理建筑 {building.buildingType}");
        }
        
        /// <summary>
        /// 停止修理
        /// </summary>
        public void StopRepair()
        {
            if (targetBuilding != null)
            {
                targetBuilding.StopRepair();
                targetBuilding = null;
            }
            
            isRepairing = false;
            Debug.Log("工程师停止修理");
        }
        
        void ProcessRepair()
        {
            if (targetBuilding == null || targetBuilding.currentHealth >= targetBuilding.maxHealth)
            {
                StopRepair();
                return;
            }
            
            // 检查距离
            if (Vector3.Distance(transform.position, targetBuilding.transform.position) > repairRange)
            {
                SetTarget(targetBuilding.transform.position);
                return;
            }
            
            // 检查资源
            float repairCost = repairSpeed * Time.deltaTime * targetBuilding.repairCostPerHP;
            if (ResourceManager.Instance != null && !ResourceManager.Instance.CanAffordGold((int)repairCost))
            {
                StopRepair();
                Debug.Log("资源不足，无法继续修理");
                return;
            }
            
            // 扣除资源
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.SpendGold((int)repairCost);
            }
            
            // 修复建筑
            int repairAmount = Mathf.RoundToInt(repairSpeed * Time.deltaTime);
            targetBuilding.currentHealth = Mathf.Min(
                targetBuilding.maxHealth, 
                targetBuilding.currentHealth + repairAmount
            );
            
            // 更新建筑状态
            if (targetBuilding.currentHealth >= targetBuilding.maxHealth)
            {
                targetBuilding.needsRepair = false;
                StopRepair();
                Debug.Log("建筑修理完成");
                
                // 触发修理完成事件
                EventBus.Publish(new BuildingRepaired { Building = targetBuilding, RepairAmount = repairAmount });
            }
        }
        
        bool CanRepair(Building building)
        {
            return building != null &&
                   building.owner == owner &&
                   building.currentHealth < building.maxHealth &&
                   building.repairingEngineer == null &&
                   Vector3.Distance(transform.position, building.transform.position) <= repairRange;
        }
        
        public override bool CanCaptureBuildings()
        {
            return true; // 工程师可以占领建筑
        }
        
        /// <summary>
        /// 自动寻找需要修理的建筑
        /// </summary>
        public void AutoRepair()
        {
            if (isRepairing) return;
            
            // 查找附近需要修理的己方建筑
            var buildings = FindObjectsOfType<Building>();
            Building closestBuilding = null;
            float closestDistance = float.MaxValue;
            
            foreach (var building in buildings)
            {
                if (building.owner == owner && 
                    building.currentHealth < building.maxHealth && 
                    building.repairingEngineer == null)
                {
                    float distance = Vector3.Distance(transform.position, building.transform.position);
                    if (distance < closestDistance && distance <= repairRange * 2f) // 扩大搜索范围
                    {
                        closestBuilding = building;
                        closestDistance = distance;
                    }
                }
            }
            
            if (closestBuilding != null)
            {
                StartRepair(closestBuilding);
            }
        }
        
        /// <summary>
        /// 检查是否有可修理的建筑
        /// </summary>
        public bool HasRepairableBuildings()
        {
            var buildings = FindObjectsOfType<Building>();
            foreach (var building in buildings)
            {
                if (building.owner == owner && 
                    building.currentHealth < building.maxHealth && 
                    building.repairingEngineer == null)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

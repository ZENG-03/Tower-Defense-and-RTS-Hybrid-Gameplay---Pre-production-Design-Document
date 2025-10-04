using System;
using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    // MonoBehaviour 包装器：暴露 Instance 单例并提供 UIManager/GameManager 期望的高级 API
    public class BuildingManagerBehaviour : MonoBehaviour
    {
        public static BuildingManagerBehaviour Instance { get; private set; }

        // 供 UIManager 订阅的事件
        public Action<Building> OnBuildingCreated;
        public Action<Building> OnBuildingDestroyed;
        public Action<Building> OnBuildingUpgraded;
        public Action<Building> OnBuildingCaptured;

        private void Awake()
        {
            if (Instance == null) Instance = this; else Destroy(gameObject);
        }

        private void Start()
        {
            // 目前无额外逻辑
        }

        public void Register(Building b)
        {
            BuildingManager.RegisterBuilding(b);
            OnBuildingCreated?.Invoke(b);
        }

        public void Unregister(Building b)
        {
            BuildingManager.UnregisterBuilding(b);
            OnBuildingDestroyed?.Invoke(b);
        }

        public List<Building> GetPlayerBuildings()
        {
            var list = new List<Building>();
            foreach (var b in BuildingManager.GetAll())
            {
                if (b != null && b.owner == GameEntity.Owner.Player) list.Add(b);
            }
            return list;
        }

        public List<Building> GetAIBuildings()
        {
            var list = new List<Building>();
            foreach (var b in BuildingManager.GetAll())
            {
                if (b != null && b.owner == GameEntity.Owner.AI) list.Add(b);
            }
            return list;
        }

        public void InitializeBuildings()
        {
            // 初始化场景内所有建筑
            var allBuildings = FindObjectsOfType<Building>();
            foreach (var building in allBuildings)
            {
                if (building != null)
                {
                    Register(building);
                }
            }
            
            Debug.Log($"BuildingManagerBehaviour: 初始化了 {allBuildings.Length} 个建筑");
        }

        public void UpdateBuildings()
        {
            // 更新所有建筑状态
            var allBuildings = BuildingManager.GetAll();
            foreach (var building in allBuildings)
            {
                if (building == null) continue;
                
                // 更新建筑逻辑（如占领进度、维修等）
                building.Update();
            }
        }

        public Building GetPlayerBase()
        {
            foreach (var b in BuildingManager.GetAll())
            {
                if (b != null && b.owner == GameEntity.Owner.Player && b.buildingType == Building.BuildingType.Headquarters)
                    return b;
            }
            return null;
        }

        public Building GetAIBase()
        {
            foreach (var b in BuildingManager.GetAll())
            {
                if (b != null && b.owner == GameEntity.Owner.AI && b.buildingType == Building.BuildingType.Headquarters)
                    return b;
            }
            return null;
        }

        public float GetNeutralBuildingControl()
        {
            int neutral = 0; int total = 0;
            foreach (var b in BuildingManager.GetAll())
            {
                if (b == null) continue;
                total++;
                if (b.owner == GameEntity.Owner.Neutral) neutral++;
            }
            if (total == 0) return 0f;
            return (float)neutral / total;
        }

        public List<Building> GetBuildingsByOwnerAndType(GameEntity.Owner owner, Building.BuildingType type)
        {
            var list = new List<Building>();
            foreach (var b in BuildingManager.GetAll())
            {
                if (b != null && b.owner == owner && b.buildingType == type) list.Add(b);
            }
            return list;
        }
    }
}

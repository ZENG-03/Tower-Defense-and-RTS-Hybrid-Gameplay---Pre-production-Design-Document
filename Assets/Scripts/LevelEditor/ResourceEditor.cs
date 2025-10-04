using UnityEngine;
using UnityEngine.UI;

namespace LevelEditor
{
    /// <summary>
    /// 资源编辑器
    /// 负责资源点的配置和放置
    /// </summary>
    public class ResourceEditor : MonoBehaviour
    {
        [Header("资源配置")]
        public int selectedResourceType = 0;
        public Toggle[] resourceTypeToggles;
        public Text resourceTypeLabel;
        
        [Header("资源预制体")]
        public GameObject[] resourcePrefabs;
        
        [Header("资源属性")]
        public InputField resourceAmountInput;
        public InputField respawnTimeInput;
        public Toggle isActiveToggle;
        
        private LevelEditorCore editorCore;
        private bool isActive = false;
        
        void Start()
        {
            editorCore = GetComponent<LevelEditorCore>();
            SetupUI();
        }
        
        /// <summary>
        /// 设置UI
        /// </summary>
        void SetupUI()
        {
            if (resourceTypeToggles != null)
            {
                for (int i = 0; i < resourceTypeToggles.Length; i++)
                {
                    int index = i; // 闭包变量
                    resourceTypeToggles[i].onValueChanged.AddListener((value) => {
                        if (value) SetResourceType(index);
                    });
                }
            }
        }
        
        /// <summary>
        /// 设置激活状态
        /// </summary>
        public void SetActive(bool active)
        {
            isActive = active;
            UpdateUI();
        }
        
        /// <summary>
        /// 更新UI显示
        /// </summary>
        void UpdateUI()
        {
            if (resourceTypeToggles != null)
            {
                for (int i = 0; i < resourceTypeToggles.Length; i++)
                {
                    resourceTypeToggles[i].isOn = (i == selectedResourceType);
                }
            }
            
            if (resourceTypeLabel != null)
            {
                resourceTypeLabel.text = $"资源类型: {GetResourceTypeName(selectedResourceType)}";
            }
        }
        
        /// <summary>
        /// 设置资源类型
        /// </summary>
        public void SetResourceType(int resourceType)
        {
            selectedResourceType = resourceType;
            UpdateUI();
        }
        
        /// <summary>
        /// 处理瓦片点击
        /// </summary>
        public void HandleTileClick(Vector2Int tilePos)
        {
            if (!isActive) return;
            
            // 检查位置是否可放置资源点
            if (!CanPlaceResourceAtPosition(tilePos))
            {
                Debug.LogWarning($"位置 {tilePos} 不可放置资源点！");
                return;
            }
            
            // 获取资源预制体
            GameObject resourcePrefab = GetResourcePrefab(selectedResourceType);
            if (resourcePrefab == null)
            {
                Debug.LogError($"资源预制体不存在: {selectedResourceType}");
                return;
            }
            
            // 放置资源点
            editorCore.PlaceObject(tilePos, resourcePrefab, ObjectType.ResourcePoint);
            
            // 更新资源数据
            UpdateResourceData(tilePos, selectedResourceType);
        }
        
        /// <summary>
        /// 更新资源数据
        /// </summary>
        void UpdateResourceData(Vector2Int tilePos, int resourceType)
        {
            var levelData = editorCore.currentLevel;
            if (levelData != null)
            {
                // 创建资源点数据
                ResourcePointData resourceData = new ResourcePointData();
                resourceData.position = tilePos;
                resourceData.resourceType = (ResourceType)resourceType;
                resourceData.resourceAmount = GetResourceAmount();
                resourceData.respawnTime = GetRespawnTime();
                resourceData.isActive = GetIsActive();
                
                // 添加到关卡数据
                levelData.AddResourcePoint(resourceData);
            }
        }
        
        /// <summary>
        /// 检查位置是否可放置资源点
        /// </summary>
        bool CanPlaceResourceAtPosition(Vector2Int tilePos)
        {
            var levelData = editorCore.currentLevel;
            if (levelData == null) return false;
            
            // 检查位置是否在地图范围内
            if (tilePos.x < 0 || tilePos.x >= levelData.mapWidth || 
                tilePos.y < 0 || tilePos.y >= levelData.mapHeight)
            {
                return false;
            }
            
            // 检查地形是否可通行
            var tileData = levelData.mapTiles[tilePos.x, tilePos.y];
            if (!tileData.isWalkable)
            {
                return false;
            }
            
            // 检查是否已有资源点
            if (tileData.objectType == ObjectType.ResourcePoint)
            {
                return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 获取资源预制体
        /// </summary>
        GameObject GetResourcePrefab(int resourceType)
        {
            if (resourcePrefabs != null && resourceType >= 0 && resourceType < resourcePrefabs.Length)
            {
                return resourcePrefabs[resourceType];
            }
            return null;
        }
        
        /// <summary>
        /// 获取资源类型名称
        /// </summary>
        string GetResourceTypeName(int resourceType)
        {
            switch (resourceType)
            {
                case 0: return "金币矿";
                case 1: return "科技点矿";
                case 2: return "能量矿";
                case 3: return "材料矿";
                case 4: return "混合矿";
                default: return "未知";
            }
        }
        
        /// <summary>
        /// 获取资源数量
        /// </summary>
        int GetResourceAmount()
        {
            if (resourceAmountInput != null && int.TryParse(resourceAmountInput.text, out int amount))
            {
                return Mathf.Clamp(amount, 1, 10000);
            }
            return 100;
        }
        
        /// <summary>
        /// 获取重生时间
        /// </summary>
        float GetRespawnTime()
        {
            if (respawnTimeInput != null && float.TryParse(respawnTimeInput.text, out float time))
            {
                return Mathf.Clamp(time, 0f, 3600f);
            }
            return 60f;
        }
        
        /// <summary>
        /// 获取是否激活
        /// </summary>
        bool GetIsActive()
        {
            return isActiveToggle != null && isActiveToggle.isOn;
        }
        
        /// <summary>
        /// 获取资源属性信息
        /// </summary>
        public string GetResourceInfo(int resourceType)
        {
            string info = $"资源类型: {GetResourceTypeName(resourceType)}\n";
            info += $"资源数量: {GetResourceAmount()}\n";
            info += $"重生时间: {GetRespawnTime()}s\n";
            info += $"是否激活: {(GetIsActive() ? "是" : "否")}";
            
            return info;
        }
        
        /// <summary>
        /// 批量设置资源点
        /// </summary>
        public void SetResourceArea(Vector2Int startPos, Vector2Int endPos, int resourceType)
        {
            Vector2Int minPos = new Vector2Int(
                Mathf.Min(startPos.x, endPos.x),
                Mathf.Min(startPos.y, endPos.y)
            );
            Vector2Int maxPos = new Vector2Int(
                Mathf.Max(startPos.x, endPos.x),
                Mathf.Max(startPos.y, endPos.y)
            );
            
            for (int x = minPos.x; x <= maxPos.x; x++)
            {
                for (int y = minPos.y; y <= maxPos.y; y++)
                {
                    Vector2Int tilePos = new Vector2Int(x, y);
                    if (CanPlaceResourceAtPosition(tilePos))
                    {
                        HandleTileClick(tilePos);
                    }
                }
            }
        }
        
        /// <summary>
        /// 设置资源属性
        /// </summary>
        public void SetResourceProperties(int amount, float respawnTime, bool isActive)
        {
            if (resourceAmountInput != null)
                resourceAmountInput.text = amount.ToString();
            
            if (respawnTimeInput != null)
                respawnTimeInput.text = respawnTime.ToString();
            
            if (isActiveToggle != null)
                isActiveToggle.isOn = isActive;
        }
        
        /// <summary>
        /// 获取资源类型枚举
        /// </summary>
        ResourceType GetResourceTypeEnum(int resourceType)
        {
            switch (resourceType)
            {
                case 0: return ResourceType.Gold;
                case 1: return ResourceType.TechPoints;
                case 2: return ResourceType.Energy;
                case 3: return ResourceType.Materials;
                default: return ResourceType.Gold;
            }
        }
        
        /// <summary>
        /// 验证资源点配置
        /// </summary>
        public bool ValidateResourcePoint(Vector2Int position)
        {
            if (!CanPlaceResourceAtPosition(position))
            {
                Debug.LogError($"资源点位置无效: {position}");
                return false;
            }
            
            if (GetResourceAmount() <= 0)
            {
                Debug.LogError("资源数量必须大于0！");
                return false;
            }
            
            if (GetRespawnTime() < 0)
            {
                Debug.LogError("重生时间不能为负数！");
                return false;
            }
            
            return true;
        }
    }
}

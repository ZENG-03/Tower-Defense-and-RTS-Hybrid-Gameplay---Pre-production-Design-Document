using UnityEngine;
using UnityEngine.UI;

namespace LevelEditor
{
    /// <summary>
    /// 建筑编辑器
    /// 负责建筑的放置和配置
    /// </summary>
    public class BuildingEditor : MonoBehaviour
    {
        [Header("建筑配置")]
        public int selectedBuildingType = 0;
        public Toggle[] buildingTypeToggles;
        public Text buildingTypeLabel;
        
        [Header("建筑预制体")]
        public GameObject[] buildingPrefabs;
        
        [Header("建筑属性")]
        public InputField buildingLevelInput;
        public Toggle isNeutralToggle;
        public Toggle isCapturableToggle;
        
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
            if (buildingTypeToggles != null)
            {
                for (int i = 0; i < buildingTypeToggles.Length; i++)
                {
                    int index = i; // 闭包变量
                    buildingTypeToggles[i].onValueChanged.AddListener((value) => {
                        if (value) SetBuildingType(index);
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
            if (buildingTypeToggles != null)
            {
                for (int i = 0; i < buildingTypeToggles.Length; i++)
                {
                    buildingTypeToggles[i].isOn = (i == selectedBuildingType);
                }
            }
            
            if (buildingTypeLabel != null)
            {
                buildingTypeLabel.text = $"建筑类型: {GetBuildingTypeName(selectedBuildingType)}";
            }
        }
        
        /// <summary>
        /// 设置建筑类型
        /// </summary>
        public void SetBuildingType(int buildingType)
        {
            selectedBuildingType = buildingType;
            UpdateUI();
        }
        
        /// <summary>
        /// 处理瓦片点击
        /// </summary>
        public void HandleTileClick(Vector2Int tilePos)
        {
            if (!isActive) return;
            
            // 检查位置是否可建造
            if (!CanBuildAtPosition(tilePos))
            {
                Debug.LogWarning($"位置 {tilePos} 不可建造！");
                return;
            }
            
            // 获取建筑预制体
            GameObject buildingPrefab = GetBuildingPrefab(selectedBuildingType);
            if (buildingPrefab == null)
            {
                Debug.LogError($"建筑预制体不存在: {selectedBuildingType}");
                return;
            }
            
            // 放置建筑
            editorCore.PlaceObject(tilePos, buildingPrefab, ObjectType.Building);
            
            // 更新建筑数据
            UpdateBuildingData(tilePos, selectedBuildingType);
        }
        
        /// <summary>
        /// 更新建筑数据
        /// </summary>
        void UpdateBuildingData(Vector2Int tilePos, int buildingType)
        {
            var levelData = editorCore.currentLevel;
            if (levelData != null)
            {
                // 创建建筑数据
                BuildingData buildingData = new BuildingData();
                buildingData.position = tilePos;
                buildingData.buildingType = GetBuildingTypeName(buildingType);
                buildingData.level = GetBuildingLevel();
                buildingData.isNeutral = GetIsNeutral();
                buildingData.isCapturable = GetIsCapturable();
                
                // 添加到关卡数据
                levelData.AddBuilding(buildingData);
            }
        }
        
        /// <summary>
        /// 检查位置是否可建造
        /// </summary>
        bool CanBuildAtPosition(Vector2Int tilePos)
        {
            var levelData = editorCore.currentLevel;
            if (levelData == null) return false;
            
            // 检查位置是否在地图范围内
            if (tilePos.x < 0 || tilePos.x >= levelData.mapWidth || 
                tilePos.y < 0 || tilePos.y >= levelData.mapHeight)
            {
                return false;
            }
            
            // 检查地形是否可建造
            var tileData = levelData.mapTiles[tilePos.x, tilePos.y];
            if (!tileData.isBuildable)
            {
                return false;
            }
            
            // 检查是否已有建筑
            if (tileData.objectType == ObjectType.Building)
            {
                return false;
            }
            
            return true;
        }
        
        /// <summary>
        /// 获取建筑预制体
        /// </summary>
        GameObject GetBuildingPrefab(int buildingType)
        {
            if (buildingPrefabs != null && buildingType >= 0 && buildingType < buildingPrefabs.Length)
            {
                return buildingPrefabs[buildingType];
            }
            return null;
        }
        
        /// <summary>
        /// 获取建筑类型名称
        /// </summary>
        string GetBuildingTypeName(int buildingType)
        {
            switch (buildingType)
            {
                case 0: return "BasicTower";
                case 1: return "AdvancedTower";
                case 2: return "Factory";
                case 3: return "ResourceDepot";
                case 4: return "CommandCenter";
                case 5: return "DefenseWall";
                case 6: return "NeutralBuilding";
                default: return "Unknown";
            }
        }
        
        /// <summary>
        /// 获取建筑等级
        /// </summary>
        int GetBuildingLevel()
        {
            if (buildingLevelInput != null && int.TryParse(buildingLevelInput.text, out int level))
            {
                return Mathf.Clamp(level, 1, 5);
            }
            return 1;
        }
        
        /// <summary>
        /// 获取是否中立
        /// </summary>
        bool GetIsNeutral()
        {
            return isNeutralToggle != null && isNeutralToggle.isOn;
        }
        
        /// <summary>
        /// 获取是否可占领
        /// </summary>
        bool GetIsCapturable()
        {
            return isCapturableToggle != null && isCapturableToggle.isOn;
        }
        
        /// <summary>
        /// 获取建筑属性信息
        /// </summary>
        public string GetBuildingInfo(int buildingType)
        {
            string info = $"建筑类型: {GetBuildingTypeName(buildingType)}\n";
            info += $"等级: {GetBuildingLevel()}\n";
            info += $"中立: {(GetIsNeutral() ? "是" : "否")}\n";
            info += $"可占领: {(GetIsCapturable() ? "是" : "否")}";
            
            return info;
        }
        
        /// <summary>
        /// 批量设置建筑
        /// </summary>
        public void SetBuildingArea(Vector2Int startPos, Vector2Int endPos, int buildingType)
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
                    if (CanBuildAtPosition(tilePos))
                    {
                        HandleTileClick(tilePos);
                    }
                }
            }
        }
        
        /// <summary>
        /// 设置建筑属性
        /// </summary>
        public void SetBuildingProperties(int level, bool isNeutral, bool isCapturable)
        {
            if (buildingLevelInput != null)
                buildingLevelInput.text = level.ToString();
            
            if (isNeutralToggle != null)
                isNeutralToggle.isOn = isNeutral;
            
            if (isCapturableToggle != null)
                isCapturableToggle.isOn = isCapturable;
        }
    }
}

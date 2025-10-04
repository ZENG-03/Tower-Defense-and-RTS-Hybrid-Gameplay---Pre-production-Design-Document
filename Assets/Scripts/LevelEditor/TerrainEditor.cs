using UnityEngine;
using UnityEngine.UI;

namespace LevelEditor
{
    /// <summary>
    /// 地形编辑器
    /// 负责地形的编辑和配置
    /// </summary>
    public class TerrainEditor : MonoBehaviour
    {
        [Header("地形配置")]
        public int selectedTerrainType = 0;
        public Toggle[] terrainTypeToggles;
        public Text terrainTypeLabel;
        
        [Header("地形预制体")]
        public GameObject[] terrainPrefabs;
        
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
            if (terrainTypeToggles != null)
            {
                for (int i = 0; i < terrainTypeToggles.Length; i++)
                {
                    int index = i; // 闭包变量
                    terrainTypeToggles[i].onValueChanged.AddListener((value) => {
                        if (value) SetTerrainType(index);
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
            if (terrainTypeToggles != null)
            {
                for (int i = 0; i < terrainTypeToggles.Length; i++)
                {
                    terrainTypeToggles[i].isOn = (i == selectedTerrainType);
                }
            }
            
            if (terrainTypeLabel != null)
            {
                terrainTypeLabel.text = $"地形类型: {GetTerrainTypeName(selectedTerrainType)}";
            }
        }
        
        /// <summary>
        /// 设置地形类型
        /// </summary>
        public void SetTerrainType(int terrainType)
        {
            selectedTerrainType = terrainType;
            UpdateUI();
        }
        
        /// <summary>
        /// 处理瓦片点击
        /// </summary>
        public void HandleTileClick(Vector2Int tilePos)
        {
            if (!isActive) return;
            
            // 获取地形预制体
            GameObject terrainPrefab = GetTerrainPrefab(selectedTerrainType);
            if (terrainPrefab == null)
            {
                Debug.LogError($"地形预制体不存在: {selectedTerrainType}");
                return;
            }
            
            // 放置地形
            editorCore.PlaceObject(tilePos, terrainPrefab, ObjectType.Terrain);
            
            // 更新瓦片数据
            UpdateTileData(tilePos, selectedTerrainType);
        }
        
        /// <summary>
        /// 更新瓦片数据
        /// </summary>
        void UpdateTileData(Vector2Int tilePos, int terrainType)
        {
            var levelData = editorCore.currentLevel;
            if (levelData != null)
            {
                levelData.SetTile(tilePos, ObjectType.Terrain);
                
                // 设置地形属性
                var tileData = levelData.mapTiles[tilePos.x, tilePos.y];
                tileData.terrainType = terrainType;
                tileData.isWalkable = IsTerrainWalkable(terrainType);
                tileData.isBuildable = IsTerrainBuildable(terrainType);
            }
        }
        
        /// <summary>
        /// 获取地形预制体
        /// </summary>
        GameObject GetTerrainPrefab(int terrainType)
        {
            if (terrainPrefabs != null && terrainType >= 0 && terrainType < terrainPrefabs.Length)
            {
                return terrainPrefabs[terrainType];
            }
            return null;
        }
        
        /// <summary>
        /// 获取地形类型名称
        /// </summary>
        string GetTerrainTypeName(int terrainType)
        {
            switch (terrainType)
            {
                case 0: return "草地";
                case 1: return "岩石";
                case 2: return "水域";
                case 3: return "道路";
                case 4: return "森林";
                case 5: return "沙漠";
                default: return "未知";
            }
        }
        
        /// <summary>
        /// 检查地形是否可通行
        /// </summary>
        bool IsTerrainWalkable(int terrainType)
        {
            switch (terrainType)
            {
                case 0: // 草地
                case 3: // 道路
                    return true;
                case 1: // 岩石
                case 2: // 水域
                case 4: // 森林
                case 5: // 沙漠
                    return false;
                default:
                    return true;
            }
        }
        
        /// <summary>
        /// 检查地形是否可建造
        /// </summary>
        bool IsTerrainBuildable(int terrainType)
        {
            switch (terrainType)
            {
                case 0: // 草地
                case 3: // 道路
                    return true;
                case 1: // 岩石
                case 2: // 水域
                case 4: // 森林
                case 5: // 沙漠
                    return false;
                default:
                    return true;
            }
        }
        
        /// <summary>
        /// 批量设置地形
        /// </summary>
        public void SetTerrainArea(Vector2Int startPos, Vector2Int endPos, int terrainType)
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
                    if (IsValidTilePosition(tilePos))
                    {
                        HandleTileClick(tilePos);
                    }
                }
            }
        }
        
        /// <summary>
        /// 检查瓦片位置是否有效
        /// </summary>
        bool IsValidTilePosition(Vector2Int pos)
        {
            var levelData = editorCore.currentLevel;
            return pos.x >= 0 && pos.x < levelData.mapWidth && 
                   pos.y >= 0 && pos.y < levelData.mapHeight;
        }
        
        /// <summary>
        /// 获取地形属性信息
        /// </summary>
        public string GetTerrainInfo(int terrainType)
        {
            string info = $"地形类型: {GetTerrainTypeName(terrainType)}\n";
            info += $"可通行: {(IsTerrainWalkable(terrainType) ? "是" : "否")}\n";
            info += $"可建造: {(IsTerrainBuildable(terrainType) ? "是" : "否")}";
            
            return info;
        }
    }
}

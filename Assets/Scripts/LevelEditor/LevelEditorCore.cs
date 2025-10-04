using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

namespace LevelEditor
{
    /// <summary>
    /// 关卡编辑器核心控制器
    /// 负责管理编辑器的整体状态和操作流程
    /// </summary>
    public class LevelEditorCore : MonoBehaviour
    {
        [Header("编辑器配置")]
        public int mapWidth = 20;
        public int mapHeight = 20;
        public float tileSize = 1.0f;

        [Header("UI引用")]
        public Button saveButton;
        public Button loadButton;
        public Button testButton;
        public Button clearButton;
        public InputField levelNameInput;
        public Dropdown difficultyDropdown;

        [Header("编辑模式")]
        public Toggle terrainModeToggle;
        public Toggle buildingModeToggle;
        public Toggle enemyModeToggle;
        public Toggle resourceModeToggle;

        [Header("预制体引用")]
        public GameObject terrainTilePrefab;
        public GameObject buildingPrefab;
        public GameObject enemyPrefab;
        public GameObject resourcePointPrefab;

        // 编辑器状态（将部分字段设为 public 以供 UI 访问）
        public EditorMode currentMode = EditorMode.Terrain;
        public LevelData currentLevel;
        private Dictionary<Vector2Int, GameObject> placedObjects = new Dictionary<Vector2Int, GameObject>();
        private Vector2Int selectedTile = Vector2Int.zero;

        // 撤销/重做栈（使用 LevelData 的 JSON 快照）
        private Stack<string> undoStack = new Stack<string>();
        private Stack<string> redoStack = new Stack<string>();
        private const int MaxUndoSteps = 50;

        // 网格显示控制（可在编辑器中分配一个网格渲染器对象）
        [Header("网格显示(可选)")]
        public GameObject gridRenderer;
        private bool gridVisible = true;

        // 编辑器工具
        private TerrainEditor terrainEditor;
        private BuildingEditor buildingEditor;
        private EnemyEditor enemyEditor;
        private ResourceEditor resourceEditor;

        void Start()
        {
            InitializeEditor();
            SetupUI();
        }

        /// <summary>
        /// 初始化编辑器
        /// </summary>
        void InitializeEditor()
        {
            // 创建编辑器工具
            terrainEditor = gameObject.AddComponent<TerrainEditor>();
            buildingEditor = gameObject.AddComponent<BuildingEditor>();
            enemyEditor = gameObject.AddComponent<EnemyEditor>();
            resourceEditor = gameObject.AddComponent<ResourceEditor>();

            // 初始化当前关卡
            currentLevel = new LevelData();
            currentLevel.Initialize(mapWidth, mapHeight);

            // 将初始状态压入撤销栈
            PushUndoState();

            // 设置默认模式
            SetEditorMode(EditorMode.Terrain);

            // 确保网格状态与渲染器同步
            if (gridRenderer != null)
                gridRenderer.SetActive(gridVisible);
        }

        /// <summary>
        /// 将当前关卡状态压入撤销栈（调用在会修改关卡的操作之前）
        /// </summary>
        public void PushUndoState()
        {
            if (currentLevel == null) return;
            // 限制撤销栈大小
            string snapshot = JsonUtility.ToJson(currentLevel);
            undoStack.Push(snapshot);
            if (undoStack.Count > MaxUndoSteps)
            {
                // 丢弃最早的快照（简单实现：不能直接移除栈底；可以创建新栈）
                var arr = undoStack.ToArray();
                undoStack.Clear();
                for (int i = 0; i < Mathf.Min(MaxUndoSteps, arr.Length); i++)
                {
                    undoStack.Push(arr[arr.Length - 1 - i]);
                }
            }

            // 对新的操作清空重做栈
            redoStack.Clear();
        }

        /// <summary>
        /// 执行撤销操作（恢复到上一个快照）
        /// </summary>
        public void Undo()
        {
            if (undoStack.Count == 0)
            {
                Debug.Log("无可撤销的操作");
                return;
            }

            // 将当前状态推入重做栈
            if (currentLevel != null)
            {
                string current = JsonUtility.ToJson(currentLevel);
                redoStack.Push(current);
            }

            // 从撤销栈弹出上一个状态并恢复
            string prev = undoStack.Pop();
            try
            {
                LevelData loaded = JsonUtility.FromJson<LevelData>(prev);
                if (loaded != null)
                {
                    currentLevel = loaded;
                    RebuildLevel();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"撤销失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 执行重做操作（恢复到重做栈中的状态）
        /// </summary>
        public void Redo()
        {
            if (redoStack.Count == 0)
            {
                Debug.Log("无可重做的操作");
                return;
            }

            // 将当前状态推入撤销栈
            if (currentLevel != null)
            {
                string current = JsonUtility.ToJson(currentLevel);
                undoStack.Push(current);
            }

            string next = redoStack.Pop();
            try
            {
                LevelData loaded = JsonUtility.FromJson<LevelData>(next);
                if (loaded != null)
                {
                    currentLevel = loaded;
                    RebuildLevel();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"重做失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 切换网格显示
        /// </summary>
        public void ToggleGrid()
        {
            gridVisible = !gridVisible;
            if (gridRenderer != null)
                gridRenderer.SetActive(gridVisible);
        }

        /// <summary>
        /// 查询当前网格是否可见
        /// </summary>
        public bool IsGridVisible()
        {
            return gridVisible;
        }

        /// <summary>
        /// 设置UI事件
        /// </summary>
        void SetupUI()
        {
            saveButton.onClick.AddListener(SaveLevel);
            loadButton.onClick.AddListener(LoadLevel);
            testButton.onClick.AddListener(TestLevel);
            clearButton.onClick.AddListener(ClearLevel);

            terrainModeToggle.onValueChanged.AddListener((value) => {
                if (value) SetEditorMode(EditorMode.Terrain);
            });
            buildingModeToggle.onValueChanged.AddListener((value) => {
                if (value) SetEditorMode(EditorMode.Building);
            });
            enemyModeToggle.onValueChanged.AddListener((value) => {
                if (value) SetEditorMode(EditorMode.Enemy);
            });
            resourceModeToggle.onValueChanged.AddListener((value) => {
                if (value) SetEditorMode(EditorMode.Resource);
            });
        }

        /// <summary>
        /// 设置编辑器模式
        /// </summary>
        public void SetEditorMode(EditorMode mode)
        {
            currentMode = mode;
            UpdateUI();

            // 通知各个编辑器切换模式
            terrainEditor.SetActive(mode == EditorMode.Terrain);
            buildingEditor.SetActive(mode == EditorMode.Building);
            enemyEditor.SetActive(mode == EditorMode.Enemy);
            resourceEditor.SetActive(mode == EditorMode.Resource);
        }

        /// <summary>
        /// 更新UI状态
        /// </summary>
        void UpdateUI()
        {
            terrainModeToggle.isOn = currentMode == EditorMode.Terrain;
            buildingModeToggle.isOn = currentMode == EditorMode.Building;
            enemyModeToggle.isOn = currentMode == EditorMode.Enemy;
            resourceModeToggle.isOn = currentMode == EditorMode.Resource;
        }

        /// <summary>
        /// 处理鼠标点击
        /// </summary>
        void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                Vector2Int tilePos = GetTilePositionFromMouse();
                if (IsValidTilePosition(tilePos))
                {
                    HandleTileClick(tilePos);
                }
            }

            if (Input.GetMouseButtonDown(1))
            {
                Vector2Int tilePos = GetTilePositionFromMouse();
                if (IsValidTilePosition(tilePos))
                {
                    HandleTileRightClick(tilePos);
                }
            }
        }

        /// <summary>
        /// 从鼠标位置获取瓦片坐标
        /// </summary>
        Vector2Int GetTilePositionFromMouse()
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0;

            int x = Mathf.FloorToInt(mousePos.x / tileSize);
            int y = Mathf.FloorToInt(mousePos.y / tileSize);

            return new Vector2Int(x, y);
        }

        /// <summary>
        /// 检查瓦片位置是否有效
        /// </summary>
        bool IsValidTilePosition(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < mapWidth && pos.y >= 0 && pos.y < mapHeight;
        }

        /// <summary>
        /// 处理瓦片点击（在放置之前保存快照以支持撤销）
        /// </summary>
        void HandleTileClick(Vector2Int tilePos)
        {
            selectedTile = tilePos;

            // 在修改之前保存撤销快照
            PushUndoState();

            switch (currentMode)
            {
                case EditorMode.Terrain:
                    terrainEditor.HandleTileClick(tilePos);
                    currentLevel.SetTile(tilePos, ObjectType.Terrain);
                    break;
                case EditorMode.Building:
                    buildingEditor.HandleTileClick(tilePos);
                    // buildingEditor 可能会调用 PlaceObject
                    break;
                case EditorMode.Enemy:
                    enemyEditor.HandleTileClick(tilePos);
                    break;
                case EditorMode.Resource:
                    resourceEditor.HandleTileClick(tilePos);
                    break;
            }
        }

        /// <summary>
        /// 处理瓦片右键点击（删除物体，保存撤销快照）
        /// </summary>
        void HandleTileRightClick(Vector2Int tilePos)
        {
            if (!IsValidTilePosition(tilePos)) return;

            if (placedObjects.ContainsKey(tilePos))
            {
                // 保存快照后再删除
                PushUndoState();

                Destroy(placedObjects[tilePos]);
                placedObjects.Remove(tilePos);

                // 更新关卡数据
                currentLevel.ClearTile(tilePos);
            }
        }

        /// <summary>
        /// 在指定位置放置物体（放置前保存撤销快照）
        /// </summary>
        public void PlaceObject(Vector2Int tilePos, GameObject prefab, ObjectType objectType)
        {
            if (!IsValidTilePosition(tilePos)) return;

            // 放置前保存快照
            PushUndoState();

            // 移除已存在的物体
            if (placedObjects.ContainsKey(tilePos))
            {
                Destroy(placedObjects[tilePos]);
            }

            // 创建新物体
            Vector3 worldPos = new Vector3(tilePos.x * tileSize, tilePos.y * tileSize, 0);
            GameObject newObject = Instantiate(prefab, worldPos, Quaternion.identity);

            // 记录物体
            placedObjects[tilePos] = newObject;

            // 更新关卡数据
            currentLevel.SetTile(tilePos, objectType);
        }

        /// <summary>
        /// 保存关卡
        /// </summary>
        void SaveLevel()
        {
            string levelName = levelNameInput.text;
            if (string.IsNullOrEmpty(levelName))
            {
                Debug.LogError("请输入关卡名称！");
                return;
            }

            currentLevel.levelName = levelName;
            currentLevel.difficulty = difficultyDropdown.value;

            string json = JsonUtility.ToJson(currentLevel, true);
            string filePath = Path.Combine(Application.dataPath, "Resources/Levels", levelName + ".json");

            // 确保目录存在
            Directory.CreateDirectory(Path.GetDirectoryName(filePath));

            File.WriteAllText(filePath, json);
            Debug.Log($"关卡已保存: {filePath}");
        }

        /// <summary>
        /// 加载关卡
        /// </summary>
        void LoadLevel()
        {
            string levelName = levelNameInput.text;
            if (string.IsNullOrEmpty(levelName))
            {
                Debug.LogError("请输入关卡名称！");
                return;
            }

            string filePath = Path.Combine(Application.dataPath, "Resources/Levels", levelName + ".json");

            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                currentLevel = JsonUtility.FromJson<LevelData>(json);

                // 重建场景
                RebuildLevel();

                Debug.Log($"关卡已加载: {filePath}");
            }
            else
            {
                Debug.LogError($"关卡文件不存在: {filePath}");
            }
        }

        /// <summary>
        /// 重建关卡场景
        /// </summary>
        void RebuildLevel()
        {
            // 清除现有物体
            foreach (var obj in placedObjects.Values)
            {
                if (obj != null)
                    Destroy(obj);
            }
            placedObjects.Clear();

            if (currentLevel == null) return;

            // 重建关卡
            for (int x = 0; x < Mathf.Min(mapWidth, currentLevel.mapWidth); x++)
            {
                for (int y = 0; y < Mathf.Min(mapHeight, currentLevel.mapHeight); y++)
                {
                    Vector2Int tilePos = new Vector2Int(x, y);
                    ObjectType objectType = currentLevel.GetTile(tilePos);

                    if (objectType != ObjectType.None)
                    {
                        GameObject prefab = GetPrefabByType(objectType);
                        if (prefab != null)
                        {
                            PlaceObject(tilePos, prefab, objectType);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 将 JSON 导入到当前场景的关卡数据并重建场景（Editor/工具使用）
        /// </summary>
        public void ImportJsonToCurrentLevel(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("导入失败：JSON 内容为空");
                return;
            }

            try
            {
                LevelData loaded = JsonUtility.FromJson<LevelData>(json);
                if (loaded == null)
                {
                    Debug.LogError("导入失败：无法从 JSON 解析为 LevelData");
                    return;
                }

                // 保存当前状态用于撤销
                PushUndoState();

                currentLevel = loaded;

                // 同步地图尺寸（如果 JSON 包含）
                mapWidth = currentLevel.mapWidth;
                mapHeight = currentLevel.mapHeight;

                RebuildLevel();

                Debug.Log("已从 JSON 导入关卡并重建场景");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"导入失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 导出当前关卡为 JSON 字符串
        /// </summary>
        public string GetCurrentLevelJson()
        {
            if (currentLevel == null)
            {
                Debug.LogError("当前没有加载的关卡数据");
                return string.Empty;
            }

            return JsonUtility.ToJson(currentLevel, true);
        }

        /// <summary>
        /// 将当前关卡导出为指定路径的 JSON 文件
        /// </summary>
        public void ExportLevelToJsonFile(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("导出失败：目标路径为空");
                return;
            }

            try
            {
                string json = GetCurrentLevelJson();
                System.IO.File.WriteAllText(path, json);
                Debug.Log($"关卡已导出到: {path}");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"导出失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 根据类型获取预制体
        /// </summary>
        GameObject GetPrefabByType(ObjectType objectType)
        {
            switch (objectType)
            {
                case ObjectType.Terrain:
                    return terrainTilePrefab;
                case ObjectType.Building:
                    return buildingPrefab;
                case ObjectType.Enemy:
                    return enemyPrefab;
                case ObjectType.ResourcePoint:
                    return resourcePointPrefab;
                default:
                    return null;
            }
        }

        /// <summary>
        /// 测试关卡
        /// </summary>
        void TestLevel()
        {
            // 保存当前关卡
            SaveLevel();

            // 切换到游戏场景进行测试
            UnityEngine.SceneManagement.SceneManager.LoadScene("Gameplay");
        }

        /// <summary>
        /// 清除关卡
        /// </summary>
        void ClearLevel()
        {
            // 保存快照以支持撤销
            PushUndoState();

            // 清除所有物体
            foreach (var obj in placedObjects.Values)
            {
                if (obj != null)
                    Destroy(obj);
            }
            placedObjects.Clear();

            // 重置关卡数据
            currentLevel.Initialize(mapWidth, mapHeight);
        }
    }

    /// <summary>
    /// 编辑器模式枚举
    /// </summary>
    public enum EditorMode
    {
        Terrain,    // 地形编辑
        Building,   // 建筑编辑
        Enemy,      // 敌人编辑
        Resource    // 资源点编辑
    }

    /// <summary>
    /// 物体类型枚举
    /// </summary>
    public enum ObjectType
    {
        None,
        Terrain,
        Building,
        Enemy,
        ResourcePoint
    }
}

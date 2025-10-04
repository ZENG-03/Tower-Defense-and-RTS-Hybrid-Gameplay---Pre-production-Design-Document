using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace LevelEditor
{
    /// <summary>
    /// 关卡编辑器UI控制器
    /// 负责管理编辑器的用户界面
    /// </summary>
    public class LevelEditorUI : MonoBehaviour
    {
        [Header("主界面")]
        public GameObject mainPanel;
        public Button newLevelButton;
        public Button loadLevelButton;
        public Button saveLevelButton;
        public Button testLevelButton;
        public Button exitButton;
        
        [Header("编辑面板")]
        public GameObject editPanel;
        public Button terrainModeButton;
        public Button buildingModeButton;
        public Button enemyModeButton;
        public Button resourceModeButton;
        
        [Header("属性面板")]
        public GameObject terrainPanel;
        public GameObject buildingPanel;
        public GameObject enemyPanel;
        public GameObject resourcePanel;
        
        [Header("关卡信息")]
        public InputField levelNameInput;
        public Dropdown difficultyDropdown;
        public InputField mapWidthInput;
        public InputField mapHeightInput;
        public Text currentModeLabel;
        public Text tileInfoLabel;
        
        [Header("工具栏")]
        public Button undoButton;
        public Button redoButton;
        public Button clearButton;
        public Button gridToggleButton;
        public Toggle gridToggle;
        
        [Header("状态栏")]
        public Text statusLabel;
        public Slider progressBar;
        
        [Header("工具栏扩展（EditorOnly）")]
        public Button importJsonButton;
        public Button exportJsonButton;

        private LevelEditorCore editorCore;
        private bool isEditing = false;
        
        void Start()
        {
            editorCore = GetComponent<LevelEditorCore>();
            SetupUI();
            ShowMainPanel();

            // 同步网格开关状态
            if (gridToggle != null && editorCore != null)
            {
                gridToggle.isOn = editorCore.IsGridVisible();
            }
        }
        
        /// <summary>
        /// 设置UI事件
        /// </summary>
        void SetupUI()
        {
            // 主界面按钮
            if (newLevelButton != null)
                newLevelButton.onClick.AddListener(NewLevel);
            
            if (loadLevelButton != null)
                loadLevelButton.onClick.AddListener(LoadLevel);
            
            if (saveLevelButton != null)
                saveLevelButton.onClick.AddListener(SaveLevel);
            
            if (testLevelButton != null)
                testLevelButton.onClick.AddListener(TestLevel);
            
            if (exitButton != null)
                exitButton.onClick.AddListener(ExitEditor);
            
            // 编辑模式按钮
            if (terrainModeButton != null)
                terrainModeButton.onClick.AddListener(() => SetEditMode(EditorMode.Terrain));
            
            if (buildingModeButton != null)
                buildingModeButton.onClick.AddListener(() => SetEditMode(EditorMode.Building));
            
            if (enemyModeButton != null)
                enemyModeButton.onClick.AddListener(() => SetEditMode(EditorMode.Enemy));
            
            if (resourceModeButton != null)
                resourceModeButton.onClick.AddListener(() => SetEditMode(EditorMode.Resource));
            
            // 工具栏按钮
            if (undoButton != null)
                undoButton.onClick.AddListener(Undo);
            
            if (redoButton != null)
                redoButton.onClick.AddListener(Redo);
            
            if (clearButton != null)
                clearButton.onClick.AddListener(ClearLevel);
            
            if (gridToggleButton != null)
                gridToggleButton.onClick.AddListener(ToggleGrid);
            
            // 输入框事件
            if (levelNameInput != null)
                levelNameInput.onEndEdit.AddListener(OnLevelNameChanged);
            
            if (mapWidthInput != null)
                mapWidthInput.onEndEdit.AddListener(OnMapSizeChanged);
            
            if (mapHeightInput != null)
                mapHeightInput.onEndEdit.AddListener(OnMapSizeChanged);
            
            if (difficultyDropdown != null)
                difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);

            // 仅编辑器使用：导入/导出功能
            #if UNITY_EDITOR
            if (importJsonButton != null)
                importJsonButton.onClick.AddListener(ImportFromFile);
            if (exportJsonButton != null)
                exportJsonButton.onClick.AddListener(ExportToFile);
            #endif
        }
        
        /// <summary>
        /// 显示主面板
        /// </summary>
        void ShowMainPanel()
        {
            if (mainPanel != null)
                mainPanel.SetActive(true);
            
            if (editPanel != null)
                editPanel.SetActive(false);
            
            isEditing = false;
        }
        
        /// <summary>
        /// 显示编辑面板
        /// </summary>
        void ShowEditPanel()
        {
            if (mainPanel != null)
                mainPanel.SetActive(false);
            
            if (editPanel != null)
                editPanel.SetActive(true);
            
            isEditing = true;
            UpdateUI();
        }
        
        /// <summary>
        /// 更新UI显示
        /// </summary>
        void UpdateUI()
        {
            if (!isEditing) return;
            
            // 更新当前模式标签
            if (currentModeLabel != null && editorCore != null)
            {
                currentModeLabel.text = $"当前模式: {GetModeName(editorCore.currentMode)}";
            }
            
            // 更新瓦片信息
            if (tileInfoLabel != null)
            {
                Vector2Int mousePos = GetTilePositionFromMouse();
                if (IsValidTilePosition(mousePos))
                {
                    tileInfoLabel.text = $"瓦片位置: {mousePos}";
                }
                else
                {
                    tileInfoLabel.text = "瓦片位置: 无效";
                }
            }
            
            // 更新状态标签
            if (statusLabel != null && editorCore != null && editorCore.currentLevel != null)
            {
                statusLabel.text = $"关卡: {editorCore.currentLevel.levelName} | 模式: {GetModeName(editorCore.currentMode)}";
            }

            // 同步网格开关状态
            if (gridToggle != null && editorCore != null)
            {
                gridToggle.isOn = editorCore.IsGridVisible();
            }
        }
        
        /// <summary>
        /// 获取模式名称
        /// </summary>
        string GetModeName(EditorMode mode)
        {
            switch (mode)
            {
                case EditorMode.Terrain: return "地形编辑";
                case EditorMode.Building: return "建筑编辑";
                case EditorMode.Enemy: return "敌人编辑";
                case EditorMode.Resource: return "资源编辑";
                default: return "未知";
            }
        }
        
        /// <summary>
        /// 从鼠标位置获取瓦片坐标
        /// </summary>
        Vector2Int GetTilePositionFromMouse()
        {
            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0;
            
            int x = Mathf.FloorToInt(mousePos.x / editorCore.tileSize);
            int y = Mathf.FloorToInt(mousePos.y / editorCore.tileSize);
            
            return new Vector2Int(x, y);
        }
        
        /// <summary>
        /// 检查瓦片位置是否有效
        /// </summary>
        bool IsValidTilePosition(Vector2Int pos)
        {
            return pos.x >= 0 && pos.x < editorCore.mapWidth && 
                   pos.y >= 0 && pos.y < editorCore.mapHeight;
        }
        
        /// <summary>
        /// 设置编辑模式
        /// </summary>
        void SetEditMode(EditorMode mode)
        {
            editorCore.SetEditorMode(mode);
            UpdateEditPanels(mode);
            UpdateUI();
        }
        
        /// <summary>
        /// 更新编辑面板显示
        /// </summary>
        void UpdateEditPanels(EditorMode mode)
        {
            // 隐藏所有面板
            if (terrainPanel != null)
                terrainPanel.SetActive(false);
            
            if (buildingPanel != null)
                buildingPanel.SetActive(false);
            
            if (enemyPanel != null)
                enemyPanel.SetActive(false);
            
            if (resourcePanel != null)
                resourcePanel.SetActive(false);
            
            // 显示对应面板
            switch (mode)
            {
                case EditorMode.Terrain:
                    if (terrainPanel != null)
                        terrainPanel.SetActive(true);
                    break;
                case EditorMode.Building:
                    if (buildingPanel != null)
                        buildingPanel.SetActive(true);
                    break;
                case EditorMode.Enemy:
                    if (enemyPanel != null)
                        enemyPanel.SetActive(true);
                    break;
                case EditorMode.Resource:
                    if (resourcePanel != null)
                        resourcePanel.SetActive(true);
                    break;
            }
        }
        
        /// <summary>
        /// 新建关卡
        /// </summary>
        void NewLevel()
        {
            // 重置关卡数据
            editorCore.currentLevel.Initialize(editorCore.mapWidth, editorCore.mapHeight);
            editorCore.ClearLevel();
            
            // 显示编辑面板
            ShowEditPanel();
            
            // 设置默认关卡名称
            if (levelNameInput != null)
                levelNameInput.text = "New Level";
            
            ShowStatus("新建关卡");
        }
        
        /// <summary>
        /// 加载关卡
        /// </summary>
        void LoadLevel()
        {
            // 这里可以添加文件选择对话框
            // 暂时使用输入框中的名称
            if (levelNameInput != null && !string.IsNullOrEmpty(levelNameInput.text))
            {
                editorCore.LoadLevel();
                ShowEditPanel();
                ShowStatus($"加载关卡: {levelNameInput.text}");
            }
            else
            {
                ShowStatus("请输入关卡名称");
            }
        }
        
        /// <summary>
        /// 保存关卡
        /// </summary>
        void SaveLevel()
        {
            if (levelNameInput != null && !string.IsNullOrEmpty(levelNameInput.text))
            {
                editorCore.SaveLevel();
                ShowStatus($"保存关卡: {levelNameInput.text}");
            }
            else
            {
                ShowStatus("请输入关卡名称");
            }
        }
        
        /// <summary>
        /// 测试关卡
        /// </summary>
        void TestLevel()
        {
            if (levelNameInput != null && !string.IsNullOrEmpty(levelNameInput.text))
            {
                editorCore.TestLevel();
                ShowStatus("开始测试关卡");
            }
            else
            {
                ShowStatus("请输入关卡名称");
            }
        }
        
        /// <summary>
        /// 退出编辑器
        /// </summary>
        void ExitEditor()
        {
            // 返回主菜单
            SceneManager.LoadScene("MainMenu");
        }
        
        /// <summary>
        /// 撤销操作（调用 LevelEditorCore 的 Undo）
        /// </summary>
        void Undo()
        {
            if (editorCore != null)
            {
                editorCore.Undo();
                ShowStatus("撤销操作");
                UpdateUI();
            }
        }
        
        /// <summary>
        /// 重做操作（调用 LevelEditorCore 的 Redo）
        /// </summary>
        void Redo()
        {
            if (editorCore != null)
            {
                editorCore.Redo();
                ShowStatus("重做操作");
                UpdateUI();
            }
        }
        
        /// <summary>
        /// 清除关卡
        /// </summary>
        void ClearLevel()
        {
            editorCore.ClearLevel();
            ShowStatus("清除关卡");
        }
        
        /// <summary>
        /// 切换网格显示（调用 LevelEditorCore 的 ToggleGrid 并同步 UI）
        /// </summary>
        void ToggleGrid()
        {
            if (editorCore != null)
            {
                editorCore.ToggleGrid();
                if (gridToggle != null)
                {
                    gridToggle.isOn = editorCore.IsGridVisible();
                }
                ShowStatus($"网格显示: {(editorCore.IsGridVisible() ? "开启" : "关闭")}");
            }
        }
        
        /// <summary>
        /// 关卡名称改变
        /// </summary>
        void OnLevelNameChanged(string levelName)
        {
            if (editorCore.currentLevel != null)
            {
                editorCore.currentLevel.levelName = levelName;
            }
        }

        #if UNITY_EDITOR
        /// <summary>
        /// 从文件系统选择 JSON 导入到当前关卡（仅编辑器）
        /// </summary>
        void ImportFromFile()
        {
            string path = UnityEditor.EditorUtility.OpenFilePanel("选择关卡 JSON 文件", Application.dataPath, "json");
            if (string.IsNullOrEmpty(path))
            {
                ShowStatus("取消导入");
                return;
            }

            try
            {
                string json = System.IO.File.ReadAllText(path);
                editorCore.ImportJsonToCurrentLevel(json);
                ShowEditPanel();
                ShowStatus($"已从文件导入: {System.IO.Path.GetFileName(path)}");
            }
            catch (System.Exception ex)
            {
                ShowStatus($"导入失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 将当前关卡导出为 JSON 到文件系统（仅编辑器）
        /// </summary>
        void ExportToFile()
        {
            string defaultName = (levelNameInput != null && !string.IsNullOrEmpty(levelNameInput.text)) ? levelNameInput.text : "NewLevel";
            string relativePath = UnityEditor.EditorUtility.SaveFilePanel("导出关卡为 JSON", Application.dataPath, defaultName + ".json", "json");
            if (string.IsNullOrEmpty(relativePath))
            {
                ShowStatus("取消导出");
                return;
            }

            try
            {
                editorCore.ExportLevelToJsonFile(relativePath);
                ShowStatus($"已导出: {System.IO.Path.GetFileName(relativePath)}");
            }
            catch (System.Exception ex)
            {
                ShowStatus($"导出失败: {ex.Message}");
            }
        }
        #endif

        /// <summary>
        /// 难度改变
        /// </summary>
        void OnDifficultyChanged(int difficulty)
        {
            if (editorCore.currentLevel != null)
            {
                editorCore.currentLevel.difficulty = difficulty;
                ShowStatus($"难度设置: {GetDifficultyName(difficulty)}");
            }
        }
        
        /// <summary>
        /// 获取难度名称
        /// </summary>
        string GetDifficultyName(int difficulty)
        {
            switch (difficulty)
            {
                case 0: return "简单";
                case 1: return "普通";
                case 2: return "困难";
                case 3: return "地狱";
                default: return "未知";
            }
        }
        
        /// <summary>
        /// 显示状态信息
        /// </summary>
        void ShowStatus(string message)
        {
            if (statusLabel != null)
            {
                statusLabel.text = message;
            }
            Debug.Log($"UI状态: {message}");
        }
        
        /// <summary>
        /// 更新进度条
        /// </summary>
        void UpdateProgress(float progress)
        {
            if (progressBar != null)
            {
                progressBar.value = progress;
            }
        }
        
        void Update()
        {
            if (isEditing)
            {
                UpdateUI();
            }
        }
    }
}

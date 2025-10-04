using UnityEngine;
using UnityEngine.SceneManagement;
using Gameplay;
using Core;

namespace Scenes
{
    /// <summary>
    /// 游戏玩法场景
    /// 负责管理游戏场景的初始化和运行
    /// </summary>
    public class GameplayScene : MonoBehaviour
    {
        [Header("场景配置")]
        public GameplaySceneConfig sceneConfig;
        
        [Header("场景组件")]
        public Camera gameCamera;
        public Transform gameArea;
        public Transform uiRoot;
        
        [Header("管理器引用")]
        public GameplayManager gameplayManager;
        public UnitManager unitManager;
        public BuildingManager buildingManager;
        public ResourceManager resourceManager;
        public AIManager aiManager;
        public WaveManager waveManager;
        
        [Header("场景状态")]
        public bool isInitialized = false;
        public bool isPaused = false;
        
        // 场景事件
        public System.Action OnSceneInitialized;
        public System.Action OnScenePaused;
        public System.Action OnSceneResumed;
        public System.Action OnSceneEnded;
        
        void Start()
        {
            InitializeScene();
        }
        
        /// <summary>
        /// 初始化场景
        /// </summary>
        void InitializeScene()
        {
            // 创建场景配置
            if (sceneConfig == null)
            {
                sceneConfig = CreateDefaultSceneConfig();
            }
            
            // 初始化场景组件
            InitializeSceneComponents();
            
            // 初始化管理器
            InitializeManagers();
            
            // 设置场景
            SetupScene();
            
            isInitialized = true;
            OnSceneInitialized?.Invoke();
            
            Debug.Log("游戏场景初始化完成");
        }
        
        /// <summary>
        /// 创建默认场景配置
        /// </summary>
        GameplaySceneConfig CreateDefaultSceneConfig()
        {
            GameplaySceneConfig config = ScriptableObject.CreateInstance<GameplaySceneConfig>();
            config.InitializeDefault();
            return config;
        }
        
        /// <summary>
        /// 初始化场景组件
        /// </summary>
        void InitializeSceneComponents()
        {
            // 获取或创建游戏相机
            if (gameCamera == null)
            {
                gameCamera = Camera.main;
                if (gameCamera == null)
                {
                    GameObject cameraObj = new GameObject("GameCamera");
                    gameCamera = cameraObj.AddComponent<Camera>();
                    cameraObj.tag = "MainCamera";
                }
            }
            
            // 设置相机
            SetupCamera();
            
            // 获取或创建游戏区域
            if (gameArea == null)
            {
                GameObject gameAreaObj = new GameObject("GameArea");
                gameArea = gameAreaObj.transform;
            }
            
            // 获取或创建UI根节点
            if (uiRoot == null)
            {
                GameObject uiRootObj = new GameObject("UIRoot");
                uiRoot = uiRootObj.transform;
            }
        }
        
        /// <summary>
        /// 设置相机
        /// </summary>
        void SetupCamera()
        {
            if (gameCamera != null)
            {
                // 设置相机为2D模式
                gameCamera.orthographic = true;
                gameCamera.orthographicSize = 10f;
                gameCamera.transform.position = new Vector3(0, 0, -10);
                
                // 设置相机背景色
                gameCamera.backgroundColor = Color.black;
            }
        }
        
        /// <summary>
        /// 初始化管理器
        /// </summary>
        void InitializeManagers()
        {
            // 获取或创建游戏玩法管理器
            if (gameplayManager == null)
            {
                gameplayManager = FindObjectOfType<GameplayManager>();
                if (gameplayManager == null)
                {
                    GameObject gameplayObj = new GameObject("GameplayManager");
                    gameplayManager = gameplayObj.AddComponent<GameplayManager>();
                }
            }
            
            // 获取或创建单位管理器
            if (unitManager == null)
            {
                unitManager = FindObjectOfType<UnitManager>();
                if (unitManager == null)
                {
                    GameObject unitManagerObj = new GameObject("UnitManager");
                    unitManager = unitManagerObj.AddComponent<UnitManager>();
                }
            }
            
            // 获取或创建建筑管理器
            if (buildingManager == null)
            {
                buildingManager = FindObjectOfType<BuildingManager>();
                if (buildingManager == null)
                {
                    GameObject buildingManagerObj = new GameObject("BuildingManager");
                    buildingManager = buildingManagerObj.AddComponent<BuildingManager>();
                }
            }
            
            // 获取或创建资源管理器
            if (resourceManager == null)
            {
                resourceManager = FindObjectOfType<ResourceManager>();
                if (resourceManager == null)
                {
                    GameObject resourceManagerObj = new GameObject("ResourceManager");
                    resourceManager = resourceManagerObj.AddComponent<ResourceManager>();
                }
            }
            
            // 获取或创建AI管理器
            if (aiManager == null)
            {
                aiManager = FindObjectOfType<AIManager>();
                if (aiManager == null)
                {
                    GameObject aiManagerObj = new GameObject("AIManager");
                    aiManager = aiManagerObj.AddComponent<AIManager>();
                }
            }
            
            // 获取或创建波次管理器
            if (waveManager == null)
            {
                waveManager = FindObjectOfType<WaveManager>();
                if (waveManager == null)
                {
                    GameObject waveManagerObj = new GameObject("WaveManager");
                    waveManager = waveManagerObj.AddComponent<WaveManager>();
                }
            }
            
            // 初始化所有管理器
            gameplayManager.Initialize();
            unitManager.Initialize();
            buildingManager.Initialize();
            resourceManager.Initialize();
            aiManager.Initialize();
            waveManager.Initialize();
        }
        
        /// <summary>
        /// 设置场景
        /// </summary>
        void SetupScene()
        {
            // 创建游戏区域
            CreateGameArea();
            
            // 创建UI界面
            CreateUI();
            
            // 设置输入
            SetupInput();
        }
        
        /// <summary>
        /// 创建游戏区域
        /// </summary>
        void CreateGameArea()
        {
            if (gameArea != null)
            {
                // 创建地面
                CreateGround();
                
                // 创建边界
                CreateBoundaries();
                
                // 创建网格
                CreateGrid();
            }
        }
        
        /// <summary>
        /// 创建地面
        /// </summary>
        void CreateGround()
        {
            GameObject ground = null;
            var prefab = Resources.Load<GameObject>("Prefabs/Ground_Plane");
            if (prefab != null)
            {
                ground = Instantiate(prefab, gameArea);
                ground.name = "Ground";
            }
            else
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.SetParent(gameArea);
                ground.transform.localScale = new Vector3(2, 1, 2);
                ground.transform.position = new Vector3(0, 0, 0);

                // 设置地面材质
                Renderer renderer = ground.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Material groundMaterial = new Material(Shader.Find("Standard"));
                    groundMaterial.color = Color.green;
                    renderer.material = groundMaterial;
                }
            }

            try { ground.layer = GameLayers.GetLayerByName(GameLayers.GroundName); } catch { }
        }
        
        /// <summary>
        /// 创建边界
        /// </summary>
        void CreateBoundaries()
        {
            // 创建边界墙
            CreateBoundaryWall("LeftWall", new Vector3(-10, 0, 0), new Vector3(1, 2, 20));
            CreateBoundaryWall("RightWall", new Vector3(10, 0, 0), new Vector3(1, 2, 20));
            CreateBoundaryWall("TopWall", new Vector3(0, 0, 10), new Vector3(20, 2, 1));
            CreateBoundaryWall("BottomWall", new Vector3(0, 0, -10), new Vector3(20, 2, 1));
        }
        
        /// <summary>
        /// 创建边界墙
        /// </summary>
        void CreateBoundaryWall(string name, Vector3 position, Vector3 scale)
        {
            GameObject wall = null;
            var prefab = Resources.Load<GameObject>("Prefabs/BoundaryWall");
            if (prefab != null)
            {
                wall = Instantiate(prefab, position, Quaternion.identity, gameArea);
                wall.name = name;
                wall.transform.localScale = scale;
            }
            else
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = name;
                wall.transform.SetParent(gameArea);
                wall.transform.position = position;
                wall.transform.localScale = scale;

                // 设置墙体材质
                Renderer renderer = wall.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Material wallMaterial = new Material(Shader.Find("Standard"));
                    wallMaterial.color = Color.gray;
                    renderer.material = wallMaterial;
                }

                // 添加碰撞体
                Collider collider = wall.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.isTrigger = false;
                }
            }

            try { wall.layer = GameLayers.GetLayerByName(GameLayers.BuildingName); } catch { }
        }
        
        /// <summary>
        /// 创建网格
        /// </summary>
        void CreateGrid()
        {
            GameObject grid = new GameObject("Grid");
            grid.transform.SetParent(gameArea);
            
            // 创建网格线
            for (int i = -10; i <= 10; i++)
            {
                // 垂直线
                CreateGridLine("VerticalLine_" + i, 
                    new Vector3(i, 0.01f, -10), 
                    new Vector3(i, 0.01f, 10));
                
                // 水平线
                CreateGridLine("HorizontalLine_" + i, 
                    new Vector3(-10, 0.01f, i), 
                    new Vector3(10, 0.01f, i));
            }
        }
        
        /// <summary>
        /// 创建网格线
        /// </summary>
        void CreateGridLine(string name, Vector3 start, Vector3 end)
        {
            GameObject line = new GameObject(name);
            line.transform.SetParent(gameArea);
            
            LineRenderer lineRenderer = line.AddComponent<LineRenderer>();
            lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.color = Color.white;
            lineRenderer.startWidth = 0.05f;
            lineRenderer.endWidth = 0.05f;
            lineRenderer.positionCount = 2;
            lineRenderer.useWorldSpace = true;
            
            lineRenderer.SetPosition(0, start);
            lineRenderer.SetPosition(1, end);
        }
        
        /// <summary>
        /// 创建UI界面
        /// </summary>
        void CreateUI()
        {
            if (uiRoot != null)
            {
                // 创建游戏UI
                CreateGameUI();
                
                // 创建控制面板
                CreateControlPanel();
            }
        }
        
        /// <summary>
        /// 创建游戏UI
        /// </summary>
        void CreateGameUI()
        {
            // 创建资源显示面板
            GameObject resourcePanel = new GameObject("ResourcePanel");
            resourcePanel.transform.SetParent(uiRoot);
            
            // 添加Canvas组件
            Canvas canvas = resourcePanel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            
            // 添加CanvasScaler组件
            UnityEngine.UI.CanvasScaler scaler = resourcePanel.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            // 添加GraphicRaycaster组件
            resourcePanel.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            
            // 创建资源文本
            CreateResourceText(resourcePanel);
        }
        
        /// <summary>
        /// 创建资源文本
        /// </summary>
        void CreateResourceText(GameObject parent)
        {
            // 创建金币文本
            GameObject goldText = new GameObject("GoldText");
            goldText.transform.SetParent(parent.transform);
            
            UnityEngine.UI.Text text = goldText.AddComponent<UnityEngine.UI.Text>();
            text.text = "金币: 1000";
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 24;
            text.color = Color.yellow;
            
            RectTransform rectTransform = text.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0, 1);
            rectTransform.anchorMax = new Vector2(0, 1);
            rectTransform.anchoredPosition = new Vector2(100, -30);
            rectTransform.sizeDelta = new Vector2(200, 30);
            
            // 创建科技点文本
            GameObject techText = new GameObject("TechText");
            techText.transform.SetParent(parent.transform);
            
            UnityEngine.UI.Text techTextComponent = techText.AddComponent<UnityEngine.UI.Text>();
            techTextComponent.text = "科技点: 100";
            techTextComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            techTextComponent.fontSize = 24;
            techTextComponent.color = Color.blue;
            
            RectTransform techRectTransform = techTextComponent.GetComponent<RectTransform>();
            techRectTransform.anchorMin = new Vector2(0, 1);
            techRectTransform.anchorMax = new Vector2(0, 1);
            techRectTransform.anchoredPosition = new Vector2(100, -70);
            techRectTransform.sizeDelta = new Vector2(200, 30);
        }
        
        /// <summary>
        /// 创建控制面板
        /// </summary>
        void CreateControlPanel()
        {
            // 创建控制面板
            GameObject controlPanel = new GameObject("ControlPanel");
            controlPanel.transform.SetParent(uiRoot);
            
            // 添加Canvas组件
            Canvas canvas = controlPanel.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            
            // 添加CanvasScaler组件
            UnityEngine.UI.CanvasScaler scaler = controlPanel.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            // 添加GraphicRaycaster组件
            controlPanel.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            
            // 创建暂停按钮
            CreatePauseButton(controlPanel);
        }
        
        /// <summary>
        /// 创建暂停按钮
        /// </summary>
        void CreatePauseButton(GameObject parent)
        {
            // 创建暂停按钮
            GameObject pauseButton = new GameObject("PauseButton");
            pauseButton.transform.SetParent(parent.transform);
            
            // 添加Image组件
            UnityEngine.UI.Image image = pauseButton.AddComponent<UnityEngine.UI.Image>();
            image.color = Color.white;
            
            // 添加Button组件
            UnityEngine.UI.Button button = pauseButton.AddComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(PauseGame);
            
            // 设置RectTransform
            RectTransform rectTransform = pauseButton.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(1, 1);
            rectTransform.anchorMax = new Vector2(1, 1);
            rectTransform.anchoredPosition = new Vector2(-100, -50);
            rectTransform.sizeDelta = new Vector2(100, 50);
            
            // 创建按钮文本
            GameObject buttonText = new GameObject("Text");
            buttonText.transform.SetParent(pauseButton.transform);
            
            UnityEngine.UI.Text text = buttonText.AddComponent<UnityEngine.UI.Text>();
            text.text = "暂停";
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 18;
            text.color = Color.black;
            text.alignment = TextAnchor.MiddleCenter;
            
            RectTransform textRectTransform = text.GetComponent<RectTransform>();
            textRectTransform.anchorMin = Vector2.zero;
            textRectTransform.anchorMax = Vector2.one;
            textRectTransform.offsetMin = Vector2.zero;
            textRectTransform.offsetMax = Vector2.zero;
        }
        
        /// <summary>
        /// 设置输入
        /// </summary>
        void SetupInput()
        {
            // 设置输入事件
            var inputManager = FindObjectOfType<InputManager>();
            if (inputManager != null)
            {
                inputManager.OnMouseClick += OnMouseClick;
                inputManager.OnKeyDown += OnKeyDown;
            }
        }
        
        /// <summary>
        /// 鼠标点击事件
        /// </summary>
        void OnMouseClick(Vector2 position)
        {
            if (isInitialized && !isPaused)
            {
                // 处理鼠标点击
                Vector3 worldPosition = gameCamera.ScreenToWorldPoint(new Vector3(position.x, position.y, gameCamera.nearClipPlane));
                worldPosition.z = 0;
                
                Debug.Log($"鼠标点击: {worldPosition}");
            }
        }
        
        /// <summary>
        /// 键盘按下事件
        /// </summary>
        void OnKeyDown(KeyCode key)
        {
            if (isInitialized)
            {
                switch (key)
                {
                    case KeyCode.Escape:
                        if (isPaused)
                        {
                            ResumeGame();
                        }
                        else
                        {
                            PauseGame();
                        }
                        break;
                    case KeyCode.R:
                        RestartGame();
                        break;
                }
            }
        }
        
        /// <summary>
        /// 暂停游戏
        /// </summary>
        public void PauseGame()
        {
            if (!isPaused)
            {
                isPaused = true;
                Time.timeScale = 0f;
                OnScenePaused?.Invoke();
                
                Debug.Log("游戏暂停");
            }
        }
        
        /// <summary>
        /// 恢复游戏
        /// </summary>
        public void ResumeGame()
        {
            if (isPaused)
            {
                isPaused = false;
                Time.timeScale = 1f;
                OnSceneResumed?.Invoke();
                
                Debug.Log("游戏恢复");
            }
        }
        
        /// <summary>
        /// 重启游戏
        /// </summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        
        /// <summary>
        /// 结束场景
        /// </summary>
        public void EndScene()
        {
            OnSceneEnded?.Invoke();
            
            // 返回主菜单
            SceneManager.LoadScene("MainMenu");
        }
        
        void Update()
        {
            if (isInitialized && !isPaused)
            {
                // 更新场景逻辑
                UpdateScene();
            }
        }
        
        /// <summary>
        /// 更新场景
        /// </summary>
        void UpdateScene()
        {
            // 更新相机
            UpdateCamera();
            
            // 更新UI
            UpdateUI();
        }
        
        /// <summary>
        /// 更新相机
        /// </summary>
        void UpdateCamera()
        {
            // 相机跟随逻辑
            if (gameCamera != null)
            {
                // 这里可以添加相机跟随逻辑
            }
        }
        
        /// <summary>
        /// 更新UI
        /// </summary>
        void UpdateUI()
        {
            // 更新资源显示
            if (resourceManager != null)
            {
                UpdateResourceDisplay();
            }
        }
        
        /// <summary>
        /// 更新资源显示
        /// </summary>
        void UpdateResourceDisplay()
        {
            // 查找资源文本组件
            UnityEngine.UI.Text goldText = GameObject.Find("GoldText")?.GetComponent<UnityEngine.UI.Text>();
            UnityEngine.UI.Text techText = GameObject.Find("TechText")?.GetComponent<UnityEngine.UI.Text>();
            
            if (goldText != null)
            {
                goldText.text = $"金币: {resourceManager.GetResource(ResourceType.Gold)}";
            }
            
            if (techText != null)
            {
                techText.text = $"科技点: {resourceManager.GetResource(ResourceType.TechPoints)}";
            }
        }
    }
}

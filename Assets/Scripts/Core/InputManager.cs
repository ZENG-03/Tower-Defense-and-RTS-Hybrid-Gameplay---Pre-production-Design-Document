using UnityEngine;
using UnityEngine.InputSystem;
using TD_RTS.Core;

namespace TD_RTS.Core
{
    /// <summary>
    /// 输入管理器
    /// 负责处理所有输入事件，支持鼠标、键盘、触摸
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        [Header("输入配置")]
        public InputConfig inputConfig;
        
        [Header("输入设备")]
        public bool enableMouseInput = true;
        public bool enableKeyboardInput = true;
        public bool enableTouchInput = true;

        [Header("射线检测层（可在运行时覆盖）")]
        public LayerMask groundLayer = Physics.DefaultRaycastLayers;
        public LayerMask unitLayer = Physics.DefaultRaycastLayers;
        public LayerMask buildingLayer = Physics.DefaultRaycastLayers;

        // 选中引用
        private Unit selectedUnit;
        private Building selectedBuilding;

        // 输入状态
        private Vector2 mousePosition;
        private Vector2 mouseDelta;
        private bool isMouseDown;
        private bool isMouseUp;
        private bool isMouseHeld;

        private Vector2 touchPosition;
        private bool isTouchDown;
        private bool isTouchUp;
        private bool isTouchHeld;

        // 键盘输入
        private bool[] keyStates = new bool[256];
        private bool[] keyDownStates = new bool[256];
        private bool[] keyUpStates = new bool[256];

        // 输入事件
        public System.Action<Vector2> OnMouseClick;
        public System.Action<Vector2> OnMouseDown;
        public System.Action<Vector2> OnMouseUp;
        public System.Action<Vector2> OnMouseDrag;
        public System.Action<Vector2> OnMouseMove;

        public System.Action<Vector2> OnTouchClick;
        public System.Action<Vector2> OnTouchDown;
        public System.Action<Vector2> OnTouchUp;
        public System.Action<Vector2> OnTouchDrag;
        public System.Action<Vector2> OnTouchMove;

        public System.Action<KeyCode> OnKeyDown;
        public System.Action<KeyCode> OnKeyUp;
        public System.Action<KeyCode> OnKeyHeld;

        // 设备热切通知
        public System.Action<InputDeviceType, InputDeviceType> OnInputDeviceChanged;

        // 多指手势（双指）
        public System.Action<float> OnPinch; // >0 放大，<0 缩小（按像素距离变化或归一化）
        public System.Action<float> OnRotate; // 角度增量（度）
        public System.Action<Vector2> OnTwoFingerDrag; // 屏幕空间拖拽增量

        // 选择事件（供 UI 系统订阅）
        public System.Action<Unit> OnUnitSelected;
        public System.Action<Building> OnBuildingSelected;

        // 输入系统
        private InputSystem inputSystem;

        // 设备热切
        private InputDeviceType lastDeviceType = InputDeviceType.Mouse;

        // 多指手势状态
        private bool hasTwoFingerGesture;
        private Vector2 prevTouch0Pos;
        private Vector2 prevTouch1Pos;
        private float prevTwoFingerDistance;
        private float prevTwoFingerAngleDeg;
        private Vector2 prevTwoFingerCenter;

        void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(this);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            InitializeInputSystem();
        }

        /// <summary>
        /// 初始化输入系统
        /// </summary>
        void InitializeInputSystem()
        {
            // 创建输入配置
            if (inputConfig == null)
            {
                inputConfig = CreateDefaultInputConfig();
            }
            
            // 初始化输入系统
            inputSystem = new InputSystem();
            
            Debug.Log("输入管理器初始化完成");
        }

        /// <summary>
        /// 创建默认输入配置
        /// </summary>
        InputConfig CreateDefaultInputConfig()
        {
            InputConfig config = ScriptableObject.CreateInstance<InputConfig>();
            config.InitializeDefault();
            return config;
        }

        void Update()
        {
            HandleInput();
            DetectDeviceHotSwap();
        }

        /// <summary>
        /// 处理输入
        /// </summary>
        void HandleInput()
        {
            // 处理鼠标输入
            if (enableMouseInput)
            {
                HandleMouseInput();
            }
            
            // 处理触摸输入
            if (enableTouchInput)
            {
                HandleTouchInput();
            }
            
            // 处理键盘输入
            if (enableKeyboardInput)
            {
                HandleKeyboardInput();
            }
        }

        /// <summary>
        /// 处理鼠标输入
        /// </summary>
        void HandleMouseInput()
        {
            Vector2 currentMousePos = Input.mousePosition;
            // 默认将鼠标位置转换为屏幕射线并使用射线检测来确定点击位置
            Ray ray = Camera.main != null ? Camera.main.ScreenPointToRay(currentMousePos) : new Ray();

            // 鼠标移动
            if (mousePosition != currentMousePos)
            {
                mouseDelta = currentMousePos - mousePosition;
                mousePosition = currentMousePos;

                // 传递屏幕到世界的点（如果摄像机存在）
                if (Camera.main != null)
                {
                    Vector2 worldPos = Camera.main.ScreenToWorldPoint(currentMousePos);
                    OnMouseMove?.Invoke(worldPos);
                }
            }

            // 鼠标按下
            if (Input.GetMouseButtonDown(0))
            {
                isMouseDown = true;
                isMouseHeld = true;
                Vector2 worldPos = Vector2.zero;
                if (Camera.main != null) worldPos = Camera.main.ScreenToWorldPoint(currentMousePos);
                OnMouseDown?.Invoke(worldPos);
            }

            // 鼠标抬起
            if (Input.GetMouseButtonUp(0))
            {
                isMouseUp = true;
                isMouseHeld = false;
                Vector2 worldPos = Vector2.zero;
                if (Camera.main != null) worldPos = Camera.main.ScreenToWorldPoint(currentMousePos);
                OnMouseUp?.Invoke(worldPos);

                if (isMouseDown)
                {
                    // 在抬起时判断射线命中的内容，优先 Building -> Unit -> Ground
                    RaycastHit hit;
                    if (Physics.Raycast(ray, out hit, 1000f, buildingLayer.value))
                    {
                        var b = hit.collider.GetComponentInParent<Building>();
                        if (b != null)
                        {
                            selectedBuilding = b;
                            selectedUnit = null;
                            OnBuildingSelected?.Invoke(b);
                        }
                    }
                    else if (Physics.Raycast(ray, out hit, 1000f, unitLayer.value))
                    {
                        var u = hit.collider.GetComponentInParent<Unit>();
                        if (u != null)
                        {
                            selectedUnit = u;
                            selectedBuilding = null;
                            OnUnitSelected?.Invoke(u);
                        }
                    }
                    else if (Physics.Raycast(ray, out hit, 1000f, groundLayer.value))
                    {
                        // 点击地面
                        Vector2 point = new Vector2(hit.point.x, hit.point.z);
                        OnMouseClick?.Invoke(new Vector2(hit.point.x, hit.point.y));
                    }
                    else
                    {
                        // 无命中，依然传递屏幕到世界点（在正交或没有物理场景的早期）
                        if (Camera.main != null)
                        {
                            Vector2 wp = Camera.main.ScreenToWorldPoint(currentMousePos);
                            OnMouseClick?.Invoke(wp);
                        }
                    }
                }
            }

            // 鼠标拖拽
            if (isMouseHeld && mouseDelta.magnitude > 0.1f)
            {
                Vector2 worldPos = Vector2.zero;
                if (Camera.main != null) worldPos = Camera.main.ScreenToWorldPoint(currentMousePos);
                OnMouseDrag?.Invoke(worldPos);
            }

            // 重置单帧状态
            isMouseDown = false;
            isMouseUp = false;
        }

        /// <summary>
        /// 处理触摸输入
        /// </summary>
        void HandleTouchInput()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                Vector2 worldTouchPos = Camera.main != null ? (Vector2)Camera.main.ScreenToWorldPoint(touch.position) : touch.position;

                // 触摸开始
                if (touch.phase == TouchPhase.Began)
                {
                    isTouchDown = true;
                    isTouchHeld = true;
                    touchPosition = touch.position;
                    OnTouchDown?.Invoke(worldTouchPos);
                }
                
                // 触摸移动
                if (touch.phase == TouchPhase.Moved)
                {
                    touchPosition = touch.position;
                    OnTouchMove?.Invoke(worldTouchPos);
                    
                    if (isTouchHeld)
                    {
                        OnTouchDrag?.Invoke(worldTouchPos);
                    }
                }
                
                // 触摸结束
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    isTouchUp = true;
                    isTouchHeld = false;
                    OnTouchUp?.Invoke(worldTouchPos);
                    
                    if (isTouchDown)
                    {
                        OnTouchClick?.Invoke(worldTouchPos);
                    }
                }
                
                // 重置单帧状态
                isTouchDown = false;
                isTouchUp = false;
            }

            // 双指手势检测（缩放/旋转/拖拽）
            if (Input.touchCount >= 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                Vector2 p0 = t0.position;
                Vector2 p1 = t1.position;
                Vector2 center = (p0 + p1) * 0.5f;

                float dist = Vector2.Distance(p0, p1);
                float angleDeg = Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg;

                if (!hasTwoFingerGesture || t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
                {
                    hasTwoFingerGesture = true;
                    prevTouch0Pos = p0;
                    prevTouch1Pos = p1;
                    prevTwoFingerDistance = dist;
                    prevTwoFingerAngleDeg = angleDeg;
                    prevTwoFingerCenter = center;
                }
                else
                {
                    // 缩放
                    float pinchDelta = dist - prevTwoFingerDistance;
                    if (Mathf.Abs(pinchDelta) > 0.01f)
                    {
                        OnPinch?.Invoke(pinchDelta);
                    }

                    // 旋转（处理角度跳变）
                    float deltaAngle = angleDeg - prevTwoFingerAngleDeg;
                    deltaAngle = Mathf.DeltaAngle(prevTwoFingerAngleDeg, angleDeg);
                    if (Mathf.Abs(deltaAngle) > 0.1f)
                    {
                        OnRotate?.Invoke(deltaAngle);
                    }

                    // 双指中心拖拽
                    Vector2 centerDelta = center - prevTwoFingerCenter;
                    if (centerDelta.sqrMagnitude > 0.01f)
                    {
                        OnTwoFingerDrag?.Invoke(centerDelta);
                    }

                    prevTouch0Pos = p0;
                    prevTouch1Pos = p1;
                    prevTwoFingerDistance = dist;
                    prevTwoFingerAngleDeg = angleDeg;
                    prevTwoFingerCenter = center;
                }
            }
            else
            {
                hasTwoFingerGesture = false;
            }
        }

        /// <summary>
        /// 处理键盘输入
        /// </summary>
        void HandleKeyboardInput()
        {
            // 优先使用KeyBindingSystem处理按键绑定
            if (KeyBindingSystem.Instance != null)
            {
                // KeyBindingSystem会自动处理按键事件
                return;
            }
            
            // 回退到原始按键检测
            for (int i = 0; i < 256; i++)
            {
                KeyCode key = (KeyCode)i;
                bool isPressed = Input.GetKey(key);
                bool wasPressed = keyStates[i];
                
                keyStates[i] = isPressed;
                
                // 按键按下
                if (isPressed && !wasPressed)
                {
                    keyDownStates[i] = true;
                    OnKeyDown?.Invoke(key);
                }
                else
                {
                    keyDownStates[i] = false;
                }
                
                // 按键抬起
                if (!isPressed && wasPressed)
                {
                    keyUpStates[i] = true;
                    OnKeyUp?.Invoke(key);
                }
                else
                {
                    keyUpStates[i] = false;
                }
                
                // 按键持续
                if (isPressed)
                {
                    OnKeyHeld?.Invoke(key);
                }
            }
        }

        /// <summary>
        /// 获取当前被选中的单位（如果有）
        /// </summary>
        public Unit GetSelectedUnit()
        {
            return selectedUnit;
        }

        /// <summary>
        /// 获取当前被选中的建筑
        /// </summary>
        public Building GetSelectedBuilding()
        {
            return selectedBuilding;
        }

        /// <summary>
        /// 获取鼠标位置（世界坐标）
        /// </summary>
        public Vector2 GetMouseWorldPosition()
        {
            return Camera.main.ScreenToWorldPoint(mousePosition);
        }
        
        /// <summary>
        /// 获取鼠标位置（屏幕坐标）
        /// </summary>
        public Vector2 GetMouseScreenPosition()
        {
            return mousePosition;
        }
        
        /// <summary>
        /// 获取触摸位置（世界坐标）
        /// </summary>
        public Vector2 GetTouchWorldPosition()
        {
            if (Input.touchCount > 0)
            {
                return Camera.main.ScreenToWorldPoint(Input.GetTouch(0).position);
            }
            return Vector2.zero;
        }
        
        /// <summary>
        /// 检查鼠标是否按下
        /// </summary>
        public bool IsMouseDown()
        {
            return isMouseDown;
        }
        
        /// <summary>
        /// 检查鼠标是否抬起
        /// </summary>
        public bool IsMouseUp()
        {
            return isMouseUp;
        }
        
        /// <summary>
        /// 检查鼠标是否持续按下
        /// </summary>
        public bool IsMouseHeld()
        {
            return isMouseHeld;
        }
        
        /// <summary>
        /// 检查触摸是否按下
        /// </summary>
        public bool IsTouchDown()
        {
            return isTouchDown;
        }
        
        /// <summary>
        /// 检查触摸是否抬起
        /// </summary>
        public bool IsTouchUp()
        {
            return isTouchUp;
        }
        
        /// <summary>
        /// 检查触摸是否持续按下
        /// </summary>
        public bool IsTouchHeld()
        {
            return isTouchHeld;
        }
        
        /// <summary>
        /// 检查按键是否按下
        /// </summary>
        public bool IsKeyDown(KeyCode key)
        {
            return keyDownStates[(int)key];
        }
        
        /// <summary>
        /// 检查按键是否抬起
        /// </summary>
        public bool IsKeyUp(KeyCode key)
        {
            return keyUpStates[(int)key];
        }
        
        /// <summary>
        /// 检查按键是否持续按下
        /// </summary>
        public bool IsKeyHeld(KeyCode key)
        {
            return keyStates[(int)key];
        }
        
        /// <summary>
        /// 获取输入设备类型
        /// </summary>
        public InputDeviceType GetInputDeviceType()
        {
            if (Input.touchCount > 0)
            {
                return InputDeviceType.Touch;
            }
            else if (Input.mousePresent)
            {
                return InputDeviceType.Mouse;
            }
            else
            {
                return InputDeviceType.Keyboard;
            }
        }

        private void DetectDeviceHotSwap()
        {
            var current = GetInputDeviceType();
            if (current != lastDeviceType)
            {
                var prev = lastDeviceType;
                lastDeviceType = current;
                OnInputDeviceChanged?.Invoke(prev, current);
            }
        }
        
        /// <summary>
        /// 设置输入配置
        /// </summary>
        public void SetInputConfig(InputConfig config)
        {
            inputConfig = config;
        }
        
        /// <summary>
        /// 启用/禁用输入类型
        /// </summary>
        public void SetInputEnabled(InputType inputType, bool enabled)
        {
            switch (inputType)
            {
                case InputType.Mouse:
                    enableMouseInput = enabled;
                    break;
                case InputType.Keyboard:
                    enableKeyboardInput = enabled;
                    break;
                case InputType.Touch:
                    enableTouchInput = enabled;
                    break;
            }
        }
        
        /// <summary>
        /// 检查按键绑定是否按下
        /// </summary>
        public bool IsKeyBindingDown(string actionName)
        {
            if (KeyBindingSystem.Instance != null)
            {
                return KeyBindingSystem.Instance.IsKeyDown(actionName);
            }
            return false;
        }
        
        /// <summary>
        /// 检查按键绑定是否持续按下
        /// </summary>
        public bool IsKeyBindingPressed(string actionName)
        {
            if (KeyBindingSystem.Instance != null)
            {
                return KeyBindingSystem.Instance.IsKeyPressed(actionName);
            }
            return false;
        }
        
        /// <summary>
        /// 检查按键绑定是否抬起
        /// </summary>
        public bool IsKeyBindingUp(string actionName)
        {
            if (KeyBindingSystem.Instance != null)
            {
                return KeyBindingSystem.Instance.IsKeyUp(actionName);
            }
            return false;
        }
    }
    
    /// <summary>
    /// 输入设备类型
    /// </summary>
    public enum InputDeviceType
    {
        Mouse,
        Keyboard,
        Touch,
        Gamepad
    }
    
    /// <summary>
    /// 输入类型
    /// </summary>
    public enum InputType
    {
        Mouse,
        Keyboard,
        Touch
    }
}

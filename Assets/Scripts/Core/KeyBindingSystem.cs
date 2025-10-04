using UnityEngine;
using System.Collections.Generic;
using System;
using TD_RTS.Core;

namespace TD_RTS.Core
{
    /// <summary>
    /// 按键绑定系统 - 支持玩家自定义按键绑定
    /// </summary>
    public class KeyBindingSystem : MonoBehaviour
    {
        [System.Serializable]
        public class KeyBinding
        {
            public string actionName;
            public KeyCode primaryKey;
            public KeyCode secondaryKey;
            public string description;
            public bool isModifier;
            
            public KeyBinding(string name, KeyCode primary, KeyCode secondary = KeyCode.None, string desc = "")
            {
                actionName = name;
                primaryKey = primary;
                secondaryKey = secondary;
                description = desc;
                isModifier = false;
            }
        }
        
        [System.Serializable]
        public class KeyBindingCategory
        {
            public string categoryName;
            public List<KeyBinding> bindings;
            
            public KeyBindingCategory(string name)
            {
                categoryName = name;
                bindings = new List<KeyBinding>();
            }
        }
        
        [Header("按键绑定配置")]
        public List<KeyBindingCategory> keyBindingCategories = new List<KeyBindingCategory>();
        
        [Header("系统设置")]
        public bool enableKeyBinding = true;
        public bool saveToPlayerPrefs = true;
        public string playerPrefsKey = "KeyBindings";
        
        // 事件系统
        public static event Action<string> OnKeyActionTriggered;
        public static event Action<KeyBinding> OnKeyBindingChanged;
        public static event Action<string, InputDeviceType> OnRebindingStarted;
        public static event Action<string, KeyCode, InputDeviceType> OnRebindingCompleted;
        
        // 单例
        public static KeyBindingSystem Instance { get; private set; }
        
        // 内部状态
        private Dictionary<string, KeyBinding> actionToBinding = new Dictionary<string, KeyBinding>();
        private Dictionary<KeyCode, string> keyToAction = new Dictionary<KeyCode, string>();
        private bool isRebinding = false;
        private string rebindingAction = "";
        private float rebindingTimeout = 5f;
        private float rebindingTimer = 0f;
        private InputDeviceType rebindingDevice = InputDeviceType.Keyboard;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeDefaultBindings();
                LoadKeyBindings();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            if (!enableKeyBinding) return;
            
            if (isRebinding)
            {
                HandleRebinding();
            }
            else
            {
                CheckKeyInputs();
            }
        }
        
        private void InitializeDefaultBindings()
        {
            // 移动控制
            var movementCategory = new KeyBindingCategory("移动控制");
            movementCategory.bindings.Add(new KeyBinding("MoveUp", KeyCode.W, KeyCode.UpArrow, "向上移动"));
            movementCategory.bindings.Add(new KeyBinding("MoveDown", KeyCode.S, KeyCode.DownArrow, "向下移动"));
            movementCategory.bindings.Add(new KeyBinding("MoveLeft", KeyCode.A, KeyCode.LeftArrow, "向左移动"));
            movementCategory.bindings.Add(new KeyBinding("MoveRight", KeyCode.D, KeyCode.RightArrow, "向右移动"));
            keyBindingCategories.Add(movementCategory);
            
            // 单位控制
            var unitCategory = new KeyBindingCategory("单位控制");
            unitCategory.bindings.Add(new KeyBinding("SelectAll", KeyCode.F1, KeyCode.None, "选择所有单位"));
            unitCategory.bindings.Add(new KeyBinding("SelectWorkers", KeyCode.F2, KeyCode.None, "选择工人"));
            unitCategory.bindings.Add(new KeyBinding("SelectArmy", KeyCode.F3, KeyCode.None, "选择军队"));
            unitCategory.bindings.Add(new KeyBinding("StopUnits", KeyCode.S, KeyCode.None, "停止单位"));
            unitCategory.bindings.Add(new KeyBinding("AttackMove", KeyCode.A, KeyCode.None, "攻击移动"));
            keyBindingCategories.Add(unitCategory);
            
            // 建筑控制
            var buildingCategory = new KeyBindingCategory("建筑控制");
            buildingCategory.bindings.Add(new KeyBinding("BuildBarracks", KeyCode.B, KeyCode.None, "建造兵营"));
            buildingCategory.bindings.Add(new KeyBinding("BuildFactory", KeyCode.F, KeyCode.None, "建造工厂"));
            buildingCategory.bindings.Add(new KeyBinding("BuildBase", KeyCode.N, KeyCode.None, "建造基地"));
            buildingCategory.bindings.Add(new KeyBinding("CancelBuild", KeyCode.Escape, KeyCode.None, "取消建造"));
            keyBindingCategories.Add(buildingCategory);
            
            // 生产控制
            var productionCategory = new KeyBindingCategory("生产控制");
            productionCategory.bindings.Add(new KeyBinding("ProduceScout", KeyCode.Q, KeyCode.None, "生产斥候"));
            productionCategory.bindings.Add(new KeyBinding("ProduceEngineer", KeyCode.E, KeyCode.None, "生产工程师"));
            productionCategory.bindings.Add(new KeyBinding("ProduceTank", KeyCode.T, KeyCode.None, "生产坦克"));
            productionCategory.bindings.Add(new KeyBinding("ProduceFighter", KeyCode.G, KeyCode.None, "生产战斗机"));
            keyBindingCategories.Add(productionCategory);
            
            // 界面控制
            var uiCategory = new KeyBindingCategory("界面控制");
            uiCategory.bindings.Add(new KeyBinding("ToggleMinimap", KeyCode.M, KeyCode.None, "切换小地图"));
            uiCategory.bindings.Add(new KeyBinding("ToggleUI", KeyCode.F12, KeyCode.None, "切换UI显示"));
            uiCategory.bindings.Add(new KeyBinding("OpenSettings", KeyCode.Escape, KeyCode.None, "打开设置"));
            uiCategory.bindings.Add(new KeyBinding("QuickSave", KeyCode.F5, KeyCode.None, "快速保存"));
            uiCategory.bindings.Add(new KeyBinding("QuickLoad", KeyCode.F9, KeyCode.None, "快速加载"));
            keyBindingCategories.Add(uiCategory);
            
            // 调试控制
            var debugCategory = new KeyBindingCategory("调试控制");
            debugCategory.bindings.Add(new KeyBinding("ToggleDebug", KeyCode.F11, KeyCode.None, "切换调试模式"));
            debugCategory.bindings.Add(new KeyBinding("TogglePhysicsDebug", KeyCode.F10, KeyCode.None, "切换物理调试"));
            debugCategory.bindings.Add(new KeyBinding("ToggleAIDebug", KeyCode.F8, KeyCode.None, "切换AI调试"));
            keyBindingCategories.Add(debugCategory);
        }
        
        private void LoadKeyBindings()
        {
            if (!saveToPlayerPrefs) return;
            
            string savedBindings = PlayerPrefs.GetString(playerPrefsKey, "");
            if (!string.IsNullOrEmpty(savedBindings))
            {
                try
                {
                    var loadedCategories = JsonUtility.FromJson<KeyBindingCategory[]>(savedBindings);
                    if (loadedCategories != null)
                    {
                        keyBindingCategories = new List<KeyBindingCategory>(loadedCategories);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"KeyBindingSystem: 加载按键绑定失败: {e.Message}");
                }
            }
            
            RebuildActionMappings();
        }
        
        public void SaveKeyBindings()
        {
            if (!saveToPlayerPrefs) return;
            
            try
            {
                string json = JsonUtility.ToJson(keyBindingCategories.ToArray());
                PlayerPrefs.SetString(playerPrefsKey, json);
                PlayerPrefs.Save();
                Debug.Log("KeyBindingSystem: 按键绑定已保存");
            }
            catch (Exception e)
            {
                Debug.LogError($"KeyBindingSystem: 保存按键绑定失败: {e.Message}");
            }
        }
        
        private void RebuildActionMappings()
        {
            actionToBinding.Clear();
            keyToAction.Clear();
            
            foreach (var category in keyBindingCategories)
            {
                foreach (var binding in category.bindings)
                {
                    actionToBinding[binding.actionName] = binding;
                    
                    if (binding.primaryKey != KeyCode.None)
                    {
                        keyToAction[binding.primaryKey] = binding.actionName;
                    }
                    
                    if (binding.secondaryKey != KeyCode.None)
                    {
                        keyToAction[binding.secondaryKey] = binding.actionName;
                    }
                }
            }
        }
        
        private void CheckKeyInputs()
        {
            foreach (var kvp in keyToAction)
            {
                if (Input.GetKeyDown(kvp.Key))
                {
                    OnKeyActionTriggered?.Invoke(kvp.Value);
                }
            }
        }
        
        private void HandleRebinding()
        {
            rebindingTimer += Time.deltaTime;
            
            if (rebindingTimer >= rebindingTimeout)
            {
                CancelRebinding();
                return;
            }
            
            // 检测按键输入
            if (Input.anyKeyDown)
            {
                foreach (KeyCode keyCode in System.Enum.GetValues(typeof(KeyCode)))
                {
                    if (Input.GetKeyDown(keyCode))
                    {
                        if (keyCode == KeyCode.Escape)
                        {
                            CancelRebinding();
                            return;
                        }
                        
                        SetKeyBinding(rebindingAction, keyCode);
                        CompleteRebinding();
                        OnRebindingCompleted?.Invoke(rebindingAction, keyCode, rebindingDevice);
                        return;
                    }
                }
            }
        }
        
        public void StartRebinding(string actionName)
        {
            if (isRebinding) return;
            
            rebindingAction = actionName;
            isRebinding = true;
            rebindingTimer = 0f;
            // 记录当前设备类型（若有输入管理器）
            if (InputManager.Instance != null)
            {
                rebindingDevice = InputManager.Instance.GetInputDeviceType();
            }
            else
            {
                rebindingDevice = Input.touchCount > 0 ? InputDeviceType.Touch : (Input.mousePresent ? InputDeviceType.Mouse : InputDeviceType.Keyboard);
            }
            
            Debug.Log($"KeyBindingSystem: 开始重新绑定按键 '{actionName}'，按任意键或ESC取消");
            OnRebindingStarted?.Invoke(actionName, rebindingDevice);
        }
        
        public void CancelRebinding()
        {
            isRebinding = false;
            rebindingAction = "";
            rebindingTimer = 0f;
            
            Debug.Log("KeyBindingSystem: 取消按键重新绑定");
        }
        
        private void CompleteRebinding()
        {
            isRebinding = false;
            rebindingAction = "";
            rebindingTimer = 0f;
            
            SaveKeyBindings();
            Debug.Log($"KeyBindingSystem: 按键重新绑定完成");
        }
        
        public void SetKeyBinding(string actionName, KeyCode newKey, bool isPrimary = true)
        {
            if (!actionToBinding.TryGetValue(actionName, out KeyBinding binding))
            {
                Debug.LogWarning($"KeyBindingSystem: 未找到动作 '{actionName}'");
                return;
            }
            
            // 检查按键是否已被使用
            if (keyToAction.ContainsKey(newKey) && keyToAction[newKey] != actionName)
            {
                Debug.LogWarning($"KeyBindingSystem: 按键 '{newKey}' 已被动作 '{keyToAction[newKey]}' 使用");
                return;
            }
            
            // 移除旧的映射
            if (isPrimary && binding.primaryKey != KeyCode.None)
            {
                keyToAction.Remove(binding.primaryKey);
            }
            else if (!isPrimary && binding.secondaryKey != KeyCode.None)
            {
                keyToAction.Remove(binding.secondaryKey);
            }
            
            // 设置新的按键
            if (isPrimary)
            {
                binding.primaryKey = newKey;
            }
            else
            {
                binding.secondaryKey = newKey;
            }
            
            // 添加新的映射
            keyToAction[newKey] = actionName;
            
            OnKeyBindingChanged?.Invoke(binding);
        }
        
        public KeyBinding GetKeyBinding(string actionName)
        {
            return actionToBinding.TryGetValue(actionName, out KeyBinding binding) ? binding : null;
        }
        
        public bool IsKeyPressed(string actionName)
        {
            if (!actionToBinding.TryGetValue(actionName, out KeyBinding binding))
                return false;
            
            return Input.GetKey(binding.primaryKey) || Input.GetKey(binding.secondaryKey);
        }
        
        public bool IsKeyDown(string actionName)
        {
            if (!actionToBinding.TryGetValue(actionName, out KeyBinding binding))
                return false;
            
            return Input.GetKeyDown(binding.primaryKey) || Input.GetKeyDown(binding.secondaryKey);
        }
        
        public bool IsKeyUp(string actionName)
        {
            if (!actionToBinding.TryGetValue(actionName, out KeyBinding binding))
                return false;
            
            return Input.GetKeyUp(binding.primaryKey) || Input.GetKeyUp(binding.secondaryKey);
        }
        
        public void ResetToDefaults()
        {
            keyBindingCategories.Clear();
            InitializeDefaultBindings();
            RebuildActionMappings();
            SaveKeyBindings();
            
            Debug.Log("KeyBindingSystem: 已重置为默认按键绑定");
        }
        
        public bool IsRebinding => isRebinding;
        public string RebindingAction => rebindingAction;
        public float RebindingProgress => rebindingTimer / rebindingTimeout;
    }
}

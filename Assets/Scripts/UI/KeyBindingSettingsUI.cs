using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 按键绑定设置UI界面
    /// </summary>
    public class KeyBindingSettingsUI : MonoBehaviour
    {
        [Header("UI组件")]
        public Transform categoryContainer;
        public Transform bindingContainer;
        public GameObject categoryPrefab;
        public GameObject bindingPrefab;
        public Button resetButton;
        public Button saveButton;
        public Button cancelButton;
        public TextMeshProUGUI statusText;
        
        [Header("重新绑定UI")]
        public GameObject rebindingPanel;
        public TextMeshProUGUI rebindingText;
        public Slider rebindingProgress;
        public Button cancelRebindingButton;
        
        private KeyBindingSystem keyBindingSystem;
        private List<KeyBindingItem> bindingItems = new List<KeyBindingItem>();
        private string currentRebindingAction = "";
        
        private void Start()
        {
            keyBindingSystem = KeyBindingSystem.Instance;
            if (keyBindingSystem == null)
            {
                Debug.LogError("KeyBindingSettingsUI: KeyBindingSystem 未找到");
                return;
            }
            
            SetupUI();
            RefreshUI();
        }
        
        private void SetupUI()
        {
            // 设置按钮事件
            if (resetButton != null)
                resetButton.onClick.AddListener(OnResetClicked);
            
            if (saveButton != null)
                saveButton.onClick.AddListener(OnSaveClicked);
            
            if (cancelButton != null)
                cancelButton.onClick.AddListener(OnCancelClicked);
            
            if (cancelRebindingButton != null)
                cancelRebindingButton.onClick.AddListener(OnCancelRebindingClicked);
            
            // 订阅事件
            KeyBindingSystem.OnKeyBindingChanged += OnKeyBindingChanged;
        }
        
        private void OnDestroy()
        {
            // 取消订阅事件
            KeyBindingSystem.OnKeyBindingChanged -= OnKeyBindingChanged;
        }
        
        private void Update()
        {
            // 更新重新绑定进度
            if (keyBindingSystem.IsRebinding)
            {
                UpdateRebindingUI();
            }
        }
        
        private void RefreshUI()
        {
            ClearUI();
            CreateCategoryUI();
        }
        
        private void ClearUI()
        {
            // 清理现有UI
            if (categoryContainer != null)
            {
                foreach (Transform child in categoryContainer)
                {
                    Destroy(child.gameObject);
                }
            }
            
            if (bindingContainer != null)
            {
                foreach (Transform child in bindingContainer)
                {
                    Destroy(child.gameObject);
                }
            }
            
            bindingItems.Clear();
        }
        
        private void CreateCategoryUI()
        {
            if (categoryContainer == null || keyBindingSystem == null) return;
            
            foreach (var category in keyBindingSystem.keyBindingCategories)
            {
                // 创建分类标题
                if (categoryPrefab != null)
                {
                    GameObject categoryObj = Instantiate(categoryPrefab, categoryContainer);
                    var categoryText = categoryObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (categoryText != null)
                    {
                        categoryText.text = category.categoryName;
                    }
                }
                
                // 创建绑定项
                foreach (var binding in category.bindings)
                {
                    CreateBindingItem(binding);
                }
            }
        }
        
        private void CreateBindingItem(KeyBindingSystem.KeyBinding binding)
        {
            if (bindingPrefab == null || bindingContainer == null) return;
            
            GameObject bindingObj = Instantiate(bindingPrefab, bindingContainer);
            var bindingItem = bindingObj.GetComponent<KeyBindingItem>();
            
            if (bindingItem == null)
            {
                bindingItem = bindingObj.AddComponent<KeyBindingItem>();
            }
            
            bindingItem.Initialize(binding, this);
            bindingItems.Add(bindingItem);
        }
        
        private void UpdateRebindingUI()
        {
            if (rebindingPanel != null)
            {
                rebindingPanel.SetActive(true);
                
                if (rebindingText != null)
                {
                    rebindingText.text = $"重新绑定: {keyBindingSystem.RebindingAction}\n按任意键或ESC取消";
                }
                
                if (rebindingProgress != null)
                {
                    rebindingProgress.value = keyBindingSystem.RebindingProgress;
                }
            }
        }
        
        private void HideRebindingUI()
        {
            if (rebindingPanel != null)
            {
                rebindingPanel.SetActive(false);
            }
        }
        
        public void StartRebinding(string actionName)
        {
            if (keyBindingSystem == null) return;
            
            currentRebindingAction = actionName;
            keyBindingSystem.StartRebinding(actionName);
        }
        
        private void OnKeyBindingChanged(KeyBindingSystem.KeyBinding binding)
        {
            // 更新对应的UI项
            foreach (var item in bindingItems)
            {
                if (item.Binding.actionName == binding.actionName)
                {
                    item.UpdateDisplay();
                    break;
                }
            }
        }
        
        private void OnResetClicked()
        {
            if (keyBindingSystem == null) return;
            
            keyBindingSystem.ResetToDefaults();
            RefreshUI();
            ShowStatus("已重置为默认按键绑定", Color.green);
        }
        
        private void OnSaveClicked()
        {
            if (keyBindingSystem == null) return;
            
            keyBindingSystem.SaveKeyBindings();
            ShowStatus("按键绑定已保存", Color.green);
        }
        
        private void OnCancelClicked()
        {
            // 重新加载设置
            keyBindingSystem.LoadKeyBindings();
            RefreshUI();
            ShowStatus("已取消更改", Color.yellow);
        }
        
        private void OnCancelRebindingClicked()
        {
            if (keyBindingSystem == null) return;
            
            keyBindingSystem.CancelRebinding();
            HideRebindingUI();
        }
        
        private void ShowStatus(string message, Color color)
        {
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = color;
                
                // 3秒后清除状态
                Invoke(nameof(ClearStatus), 3f);
            }
        }
        
        private void ClearStatus()
        {
            if (statusText != null)
            {
                statusText.text = "";
            }
        }
    }
    
    /// <summary>
    /// 单个按键绑定项的UI组件
    /// </summary>
    public class KeyBindingItem : MonoBehaviour
    {
        [Header("UI组件")]
        public TextMeshProUGUI actionNameText;
        public TextMeshProUGUI descriptionText;
        public Button primaryKeyButton;
        public Button secondaryKeyButton;
        public TextMeshProUGUI primaryKeyText;
        public TextMeshProUGUI secondaryKeyText;
        
        private KeyBindingSystem.KeyBinding binding;
        private KeyBindingSettingsUI parentUI;
        
        public KeyBindingSystem.KeyBinding Binding => binding;
        
        public void Initialize(KeyBindingSystem.KeyBinding bindingData, KeyBindingSettingsUI parent)
        {
            binding = bindingData;
            parentUI = parent;
            
            SetupUI();
            UpdateDisplay();
        }
        
        private void SetupUI()
        {
            // 设置按钮事件
            if (primaryKeyButton != null)
            {
                primaryKeyButton.onClick.AddListener(() => OnPrimaryKeyClicked());
            }
            
            if (secondaryKeyButton != null)
            {
                secondaryKeyButton.onClick.AddListener(() => OnSecondaryKeyClicked());
            }
        }
        
        private void UpdateDisplay()
        {
            if (binding == null) return;
            
            // 更新文本显示
            if (actionNameText != null)
            {
                actionNameText.text = binding.actionName;
            }
            
            if (descriptionText != null)
            {
                descriptionText.text = binding.description;
            }
            
            if (primaryKeyText != null)
            {
                primaryKeyText.text = binding.primaryKey != KeyCode.None ? binding.primaryKey.ToString() : "未设置";
            }
            
            if (secondaryKeyText != null)
            {
                secondaryKeyText.text = binding.secondaryKey != KeyCode.None ? binding.secondaryKey.ToString() : "未设置";
            }
        }
        
        private void OnPrimaryKeyClicked()
        {
            if (parentUI != null)
            {
                parentUI.StartRebinding(binding.actionName);
            }
        }
        
        private void OnSecondaryKeyClicked()
        {
            if (parentUI != null)
            {
                parentUI.StartRebinding(binding.actionName);
            }
        }
    }
}

using UnityEngine;
using System.Collections.Generic;
using System;

namespace TD_RTS.UI
{
    /// <summary>
    /// UI主题系统 - 统一管理UI样式和主题
    /// </summary>
    public class UIThemeSystem : MonoBehaviour
    {
        [Header("主题配置")]
        public UITheme currentTheme = UITheme.Default;
        public bool enableThemeSwitching = true;
        public bool autoApplyTheme = true;
        
        [Header("主题数据")]
        public UIThemeData defaultTheme;
        public UIThemeData darkTheme;
        public UIThemeData lightTheme;
        public UIThemeData customTheme;
        
        // 单例模式
        public static UIThemeSystem Instance { get; private set; }
        
        // 主题变更事件
        public event Action<UITheme> OnThemeChanged;
        
        // 当前主题数据
        private UIThemeData currentThemeData;
        
        // 注册的UI元素
        private List<IThemedUIElement> themedElements = new List<IThemedUIElement>();
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeThemeSystem();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            if (autoApplyTheme)
            {
                ApplyTheme(currentTheme);
            }
        }
        
        /// <summary>
        /// 初始化主题系统
        /// </summary>
        private void InitializeThemeSystem()
        {
            // 设置默认主题数据
            if (defaultTheme == null)
            {
                defaultTheme = CreateDefaultTheme();
            }
            
            if (darkTheme == null)
            {
                darkTheme = CreateDarkTheme();
            }
            
            if (lightTheme == null)
            {
                lightTheme = CreateLightTheme();
            }
            
            currentThemeData = GetThemeData(currentTheme);
        }
        
        /// <summary>
        /// 应用主题
        /// </summary>
        public void ApplyTheme(UITheme theme)
        {
            if (!enableThemeSwitching) return;
            
            currentTheme = theme;
            currentThemeData = GetThemeData(theme);
            
            // 应用主题到所有注册的UI元素
            foreach (var element in themedElements)
            {
                if (element != null)
                {
                    element.ApplyTheme(currentThemeData);
                }
            }
            
            OnThemeChanged?.Invoke(theme);
            
            Debug.Log($"UIThemeSystem: 应用主题 {theme}");
        }
        
        /// <summary>
        /// 注册主题化UI元素
        /// </summary>
        public void RegisterThemedElement(IThemedUIElement element)
        {
            if (element != null && !themedElements.Contains(element))
            {
                themedElements.Add(element);
                
                // 立即应用当前主题
                if (currentThemeData != null)
                {
                    element.ApplyTheme(currentThemeData);
                }
            }
        }
        
        /// <summary>
        /// 注销主题化UI元素
        /// </summary>
        public void UnregisterThemedElement(IThemedUIElement element)
        {
            if (element != null)
            {
                themedElements.Remove(element);
            }
        }
        
        /// <summary>
        /// 获取主题数据
        /// </summary>
        private UIThemeData GetThemeData(UITheme theme)
        {
            switch (theme)
            {
                case UITheme.Default:
                    return defaultTheme;
                case UITheme.Dark:
                    return darkTheme;
                case UITheme.Light:
                    return lightTheme;
                case UITheme.Custom:
                    return customTheme;
                default:
                    return defaultTheme;
            }
        }
        
        /// <summary>
        /// 创建默认主题
        /// </summary>
        private UIThemeData CreateDefaultTheme()
        {
            return new UIThemeData
            {
                themeName = "Default",
                primaryColor = new Color(0.2f, 0.6f, 1f, 1f),
                secondaryColor = new Color(0.8f, 0.8f, 0.8f, 1f),
                backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.9f),
                textColor = new Color(1f, 1f, 1f, 1f),
                accentColor = new Color(1f, 0.8f, 0.2f, 1f),
                errorColor = new Color(1f, 0.3f, 0.3f, 1f),
                successColor = new Color(0.3f, 1f, 0.3f, 1f),
                warningColor = new Color(1f, 0.8f, 0.2f, 1f),
                borderColor = new Color(0.5f, 0.5f, 0.5f, 1f),
                shadowColor = new Color(0f, 0f, 0f, 0.5f),
                placeholderColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
                buttonHoverColor = new Color(0.3f, 0.7f, 1f, 1f),
                buttonPressedColor = new Color(0.1f, 0.5f, 0.9f, 1f),
                fontSize = 14,
                titleFontSize = 18,
                smallFontSize = 12,
                borderRadius = 4f,
                shadowDistance = new Vector2(2f, -2f),
                animationDuration = 0.2f
            };
        }
        
        /// <summary>
        /// 创建深色主题
        /// </summary>
        private UIThemeData CreateDarkTheme()
        {
            return new UIThemeData
            {
                themeName = "Dark",
                primaryColor = new Color(0.3f, 0.7f, 1f, 1f),
                secondaryColor = new Color(0.6f, 0.6f, 0.6f, 1f),
                backgroundColor = new Color(0.05f, 0.05f, 0.05f, 0.95f),
                textColor = new Color(0.9f, 0.9f, 0.9f, 1f),
                accentColor = new Color(1f, 0.7f, 0.1f, 1f),
                errorColor = new Color(1f, 0.4f, 0.4f, 1f),
                successColor = new Color(0.4f, 0.9f, 0.4f, 1f),
                warningColor = new Color(1f, 0.7f, 0.1f, 1f),
                borderColor = new Color(0.3f, 0.3f, 0.3f, 1f),
                shadowColor = new Color(0f, 0f, 0f, 0.7f),
                placeholderColor = new Color(0.4f, 0.4f, 0.4f, 0.6f),
                buttonHoverColor = new Color(0.4f, 0.8f, 1f, 1f),
                buttonPressedColor = new Color(0.2f, 0.6f, 0.9f, 1f),
                fontSize = 14,
                titleFontSize = 18,
                smallFontSize = 12,
                borderRadius = 4f,
                shadowDistance = new Vector2(2f, -2f),
                animationDuration = 0.2f
            };
        }
        
        /// <summary>
        /// 创建浅色主题
        /// </summary>
        private UIThemeData CreateLightTheme()
        {
            return new UIThemeData
            {
                themeName = "Light",
                primaryColor = new Color(0.1f, 0.5f, 0.9f, 1f),
                secondaryColor = new Color(0.4f, 0.4f, 0.4f, 1f),
                backgroundColor = new Color(0.95f, 0.95f, 0.95f, 0.9f),
                textColor = new Color(0.1f, 0.1f, 0.1f, 1f),
                accentColor = new Color(0.9f, 0.6f, 0.1f, 1f),
                errorColor = new Color(0.9f, 0.2f, 0.2f, 1f),
                successColor = new Color(0.2f, 0.8f, 0.2f, 1f),
                warningColor = new Color(0.9f, 0.6f, 0.1f, 1f),
                borderColor = new Color(0.7f, 0.7f, 0.7f, 1f),
                shadowColor = new Color(0f, 0f, 0f, 0.3f),
                placeholderColor = new Color(0.6f, 0.6f, 0.6f, 0.5f),
                buttonHoverColor = new Color(0.2f, 0.6f, 1f, 1f),
                buttonPressedColor = new Color(0.1f, 0.4f, 0.8f, 1f),
                fontSize = 14,
                titleFontSize = 18,
                smallFontSize = 12,
                borderRadius = 4f,
                shadowDistance = new Vector2(1f, -1f),
                animationDuration = 0.2f
            };
        }
        
        /// <summary>
        /// 获取当前主题数据
        /// </summary>
        public UIThemeData GetCurrentThemeData()
        {
            return currentThemeData;
        }
        
        /// <summary>
        /// 获取指定主题数据
        /// </summary>
        public UIThemeData GetThemeData(UITheme theme)
        {
            return GetThemeData(theme);
        }
        
        /// <summary>
        /// 设置自定义主题
        /// </summary>
        public void SetCustomTheme(UIThemeData themeData)
        {
            customTheme = themeData;
            if (currentTheme == UITheme.Custom)
            {
                ApplyTheme(UITheme.Custom);
            }
        }
        
        /// <summary>
        /// 获取所有可用主题
        /// </summary>
        public List<UITheme> GetAvailableThemes()
        {
            return new List<UITheme>
            {
                UITheme.Default,
                UITheme.Dark,
                UITheme.Light,
                UITheme.Custom
            };
        }
    }
    
    /// <summary>
    /// UI主题枚举
    /// </summary>
    public enum UITheme
    {
        Default,
        Dark,
        Light,
        Custom
    }
    
    /// <summary>
    /// UI主题数据结构
    /// </summary>
    [System.Serializable]
    public class UIThemeData
    {
        [Header("主题信息")]
        public string themeName;
        
        [Header("颜色配置")]
        public Color primaryColor;
        public Color secondaryColor;
        public Color backgroundColor;
        public Color textColor;
        public Color accentColor;
        public Color errorColor;
        public Color successColor;
        public Color warningColor;
        public Color borderColor;
        public Color shadowColor;
        public Color placeholderColor;
        public Color buttonHoverColor;
        public Color buttonPressedColor;
        
        [Header("字体配置")]
        public int fontSize;
        public int titleFontSize;
        public int smallFontSize;
        
        [Header("样式配置")]
        public float borderRadius;
        public Vector2 shadowDistance;
        public float animationDuration;
    }
    
    /// <summary>
    /// 主题化UI元素接口
    /// </summary>
    public interface IThemedUIElement
    {
        void ApplyTheme(UIThemeData themeData);
    }
}

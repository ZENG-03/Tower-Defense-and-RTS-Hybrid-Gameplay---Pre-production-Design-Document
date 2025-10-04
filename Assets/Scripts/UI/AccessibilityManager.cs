using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 无障碍设计管理器
/// 管理游戏的无障碍功能，包括屏幕阅读器、键盘导航、高对比度等
/// </summary>
public class AccessibilityManager : MonoBehaviour
{
    [Header("无障碍配置")]
    public bool enableAccessibility = true;
    public bool enableDebugMode = false;
    public float accessibilityUpdateInterval = 1f; // 无障碍更新间隔（秒）

    [Header("视觉无障碍")]
    public bool enableHighContrast = false;
    public bool enableLargeText = false;
    public bool enableColorBlindSupport = false;
    public ColorBlindType colorBlindType = ColorBlindType.None;

    [Header("听觉无障碍")]
    public bool enableSubtitles = true;
    public bool enableAudioDescriptions = false;
    public float subtitleDuration = 3f;

    [Header("运动无障碍")]
    public bool enableReducedMotion = false;
    public float motionScale = 1f;

    [Header("输入无障碍")]
    public bool enableKeyboardNavigation = true;
    public bool enableStickyKeys = false;
    public float keyRepeatDelay = 0.5f;
    public float keyRepeatRate = 0.1f;

    // 单例模式
    private static AccessibilityManager _instance;
    public static AccessibilityManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AccessibilityManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AccessibilityManager");
                    _instance = go.AddComponent<AccessibilityManager>();
                }
            }
            return _instance;
        }
    }

    // 无障碍组件
    private ScreenReader screenReader;
    private KeyboardNavigation keyboardNavigation;
    private HighContrastMode highContrastMode;
    private SubtitleSystem subtitleSystem;
    private AudioDescriptionSystem audioDescriptionSystem;

    // UI元素
    private List<AccessibleUIElement> accessibleElements = new List<AccessibleUIElement>();
    private Selectable currentSelectedElement;

    // 用户偏好设置
    private AccessibilityPreferences userPreferences = new AccessibilityPreferences();

    // 事件系统
    public static System.Action<AccessibilityPreferences> OnAccessibilitySettingsChanged;
    public static System.Action<string> OnScreenReaderAnnouncement;
    public static System.Action<string> OnSubtitleDisplayed;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }

        InitializeAccessibility();
    }

    void Start()
    {
        LoadAccessibilityPreferences();
        ApplyAccessibilitySettings();
        StartAccessibilityUpdates();
    }

    void Update()
    {
        if (enableAccessibility)
        {
            UpdateAccessibility();
        }
    }

    /// <summary>
    /// 初始化无障碍系统
    /// </summary>
    void InitializeAccessibility()
    {
        // 初始化屏幕阅读器
        screenReader = new ScreenReader();

        // 初始化键盘导航
        keyboardNavigation = new KeyboardNavigation();

        // 初始化高对比度模式
        highContrastMode = new HighContrastMode();

        // 初始化字幕系统
        subtitleSystem = new SubtitleSystem();

        // 初始化音频描述系统
        audioDescriptionSystem = new AudioDescriptionSystem();

        // 注册默认的无障碍UI元素
        RegisterDefaultAccessibleElements();
    }

    /// <summary>
    /// 注册默认的无障碍UI元素
    /// </summary>
    void RegisterDefaultAccessibleElements()
    {
        // 这里会自动发现场景中的UI元素并注册
        // 简化实现
    }

    /// <summary>
    /// 注册无障碍UI元素
    /// </summary>
    public void RegisterAccessibleElement(AccessibleUIElement element)
    {
        if (!accessibleElements.Contains(element))
        {
            accessibleElements.Add(element);
            element.InitializeAccessibility();
        }
    }

    /// <summary>
    /// 注销无障碍UI元素
    /// </summary>
    public void UnregisterAccessibleElement(AccessibleUIElement element)
    {
        accessibleElements.Remove(element);
    }

    /// <summary>
    /// 应用高对比度模式
    /// </summary>
    public void SetHighContrastMode(bool enabled)
    {
        enableHighContrast = enabled;
        highContrastMode.ApplyHighContrast(enabled);

        foreach (AccessibleUIElement element in accessibleElements)
        {
            element.ApplyHighContrast(enabled);
        }

        userPreferences.highContrastEnabled = enabled;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 设置大字体模式
    /// </summary>
    public void SetLargeTextMode(bool enabled)
    {
        enableLargeText = enabled;

        foreach (AccessibleUIElement element in accessibleElements)
        {
            element.ApplyLargeText(enabled);
        }

        userPreferences.largeTextEnabled = enabled;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 设置色盲支持
    /// </summary>
    public void SetColorBlindSupport(ColorBlindType type)
    {
        colorBlindType = type;
        enableColorBlindSupport = (type != ColorBlindType.None);

        foreach (AccessibleUIElement element in accessibleElements)
        {
            element.ApplyColorBlindSupport(type);
        }

        userPreferences.colorBlindType = type;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 设置字幕
    /// </summary>
    public void SetSubtitlesEnabled(bool enabled)
    {
        enableSubtitles = enabled;
        subtitleSystem.SetEnabled(enabled);

        userPreferences.subtitlesEnabled = enabled;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 设置音频描述
    /// </summary>
    public void SetAudioDescriptionsEnabled(bool enabled)
    {
        enableAudioDescriptions = enabled;
        audioDescriptionSystem.SetEnabled(enabled);

        userPreferences.audioDescriptionsEnabled = enabled;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 设置减少动画
    /// </summary>
    public void SetReducedMotion(bool enabled, float scale = 1f)
    {
        enableReducedMotion = enabled;
        motionScale = scale;

        foreach (AccessibleUIElement element in accessibleElements)
        {
            element.ApplyReducedMotion(enabled, scale);
        }

        userPreferences.reducedMotionEnabled = enabled;
        userPreferences.motionScale = scale;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 设置键盘导航
    /// </summary>
    public void SetKeyboardNavigationEnabled(bool enabled)
    {
        enableKeyboardNavigation = enabled;
        keyboardNavigation.SetEnabled(enabled);

        userPreferences.keyboardNavigationEnabled = enabled;
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 显示字幕
    /// </summary>
    public void ShowSubtitle(string text, float duration = -1f)
    {
        if (enableSubtitles)
        {
            float actualDuration = duration > 0 ? duration : subtitleDuration;
            subtitleSystem.ShowSubtitle(text, actualDuration);
            OnSubtitleDisplayed?.Invoke(text);
        }
    }

    /// <summary>
    /// 屏幕阅读器朗读
    /// </summary>
    public void AnnounceToScreenReader(string text)
    {
        if (screenReader != null)
        {
            screenReader.Announce(text);
            OnScreenReaderAnnouncement?.Invoke(text);
        }
    }

    /// <summary>
    /// 播放音频描述
    /// </summary>
    public void PlayAudioDescription(AudioClip clip, string text = null)
    {
        if (enableAudioDescriptions && audioDescriptionSystem != null)
        {
            audioDescriptionSystem.PlayDescription(clip, text);
        }
    }

    /// <summary>
    /// 获取当前选中的UI元素
    /// </summary>
    public Selectable GetCurrentSelectedElement()
    {
        return currentSelectedElement;
    }

    /// <summary>
    /// 设置当前选中的UI元素
    /// </summary>
    public void SetCurrentSelectedElement(Selectable element)
    {
        if (currentSelectedElement != element)
        {
            currentSelectedElement = element;

            if (element != null && screenReader != null)
            {
                // 朗读选中元素的信息
                string elementInfo = GetElementAccessibilityInfo(element);
                AnnounceToScreenReader($"选中: {elementInfo}");
            }
        }
    }

    /// <summary>
    /// 获取元素的无障碍信息
    /// </summary>
    string GetElementAccessibilityInfo(Selectable element)
    {
        if (element == null) return "无选中元素";

        // 检查是否有TextMeshPro组件
        TextMeshProUGUI tmpText = element.GetComponentInChildren<TextMeshProUGUI>();
        if (tmpText != null)
        {
            return tmpText.text;
        }

        // 检查是否有Unity Text组件
        Text unityText = element.GetComponentInChildren<Text>();
        if (unityText != null)
        {
            return unityText.text;
        }

        // 返回元素名称
        return element.name;
    }

    /// <summary>
    /// 更新无障碍系统
    /// </summary>
    void UpdateAccessibility()
    {
        // 更新键盘导航
        if (enableKeyboardNavigation && keyboardNavigation != null)
        {
            keyboardNavigation.UpdateNavigation();
        }

        // 更新字幕系统
        if (subtitleSystem != null)
        {
            subtitleSystem.UpdateSubtitles();
        }

        // 更新音频描述系统
        if (audioDescriptionSystem != null)
        {
            audioDescriptionSystem.UpdateDescriptions();
        }
    }

    /// <summary>
    /// 加载无障碍偏好设置
    /// </summary>
    private void LoadAccessibilityPreferences()
    {
        // 从PlayerPrefs加载设置
        userPreferences.highContrastEnabled = PlayerPrefs.GetInt("Accessibility_HighContrast", 0) == 1;
        userPreferences.largeTextEnabled = PlayerPrefs.GetInt("Accessibility_LargeText", 0) == 1;
        userPreferences.colorBlindType = (ColorBlindType)PlayerPrefs.GetInt("Accessibility_ColorBlind", 0);
        userPreferences.subtitlesEnabled = PlayerPrefs.GetInt("Accessibility_Subtitles", 1) == 1;
        userPreferences.audioDescriptionsEnabled = PlayerPrefs.GetInt("Accessibility_AudioDesc", 0) == 1;
        userPreferences.reducedMotionEnabled = PlayerPrefs.GetInt("Accessibility_ReducedMotion", 0) == 1;
        userPreferences.motionScale = PlayerPrefs.GetFloat("Accessibility_MotionScale", 1f);
        userPreferences.keyboardNavigationEnabled = PlayerPrefs.GetInt("Accessibility_KeyboardNav", 1) == 1;

        // 应用加载的设置
        enableHighContrast = userPreferences.highContrastEnabled;
        enableLargeText = userPreferences.largeTextEnabled;
        colorBlindType = userPreferences.colorBlindType;
        enableColorBlindSupport = colorBlindType != ColorBlindType.None;
        enableSubtitles = userPreferences.subtitlesEnabled;
        enableAudioDescriptions = userPreferences.audioDescriptionsEnabled;
        enableReducedMotion = userPreferences.reducedMotionEnabled;
        motionScale = userPreferences.motionScale;
        enableKeyboardNavigation = userPreferences.keyboardNavigationEnabled;
    }

    /// <summary>
    /// 保存无障碍偏好设置
    /// </summary>
    private void SaveAccessibilityPreferences()
    {
        PlayerPrefs.SetInt("Accessibility_HighContrast", enableHighContrast ? 1 : 0);
        PlayerPrefs.SetInt("Accessibility_LargeText", enableLargeText ? 1 : 0);
        PlayerPrefs.SetInt("Accessibility_ColorBlind", (int)colorBlindType);
        PlayerPrefs.SetInt("Accessibility_Subtitles", enableSubtitles ? 1 : 0);
        PlayerPrefs.SetInt("Accessibility_AudioDesc", enableAudioDescriptions ? 1 : 0);
        PlayerPrefs.SetInt("Accessibility_ReducedMotion", enableReducedMotion ? 1 : 0);
        PlayerPrefs.SetFloat("Accessibility_MotionScale", motionScale);
        PlayerPrefs.SetInt("Accessibility_KeyboardNav", enableKeyboardNavigation ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 应用无障碍设置
    /// </summary>
    private void ApplyAccessibilitySettings()
    {
        SetHighContrastMode(enableHighContrast);
        SetLargeTextMode(enableLargeText);
        SetColorBlindSupport(colorBlindType);
        SetSubtitlesEnabled(enableSubtitles);
        SetAudioDescriptionsEnabled(enableAudioDescriptions);
        SetReducedMotion(enableReducedMotion, motionScale);
        SetKeyboardNavigationEnabled(enableKeyboardNavigation);
    }

    /// <summary>
    /// 获取用户偏好设置
    /// </summary>
    public AccessibilityPreferences GetUserPreferences()
    {
        return userPreferences;
    }

    /// <summary>
    /// 重置无障碍设置
    /// </summary>
    public void ResetAccessibilitySettings()
    {
        userPreferences = new AccessibilityPreferences();
        ApplyAccessibilitySettings();
        SaveAccessibilityPreferences();

        OnAccessibilitySettingsChanged?.Invoke(userPreferences);
    }

    /// <summary>
    /// 开始无障碍更新
    /// </summary>
    private void StartAccessibilityUpdates()
    {
        InvokeRepeating("UpdateAccessibility", 0f, accessibilityUpdateInterval);
    }
}

// 无障碍相关数据结构和组件
[System.Serializable]
public class AccessibilityPreferences
{
    public bool highContrastEnabled = false;
    public bool largeTextEnabled = false;
    public ColorBlindType colorBlindType = ColorBlindType.None;
    public bool subtitlesEnabled = true;
    public bool audioDescriptionsEnabled = false;
    public bool reducedMotionEnabled = false;
    public float motionScale = 1f;
    public bool keyboardNavigationEnabled = true;
}

// 屏幕阅读器
public class ScreenReader
{
    public void Announce(string text)
    {
        // 在实际实现中，这里会调用平台特定的屏幕阅读器API
        Debug.Log($"屏幕阅读器: {text}");
    }
}

// 键盘导航
public class KeyboardNavigation
{
    private bool enabled = true;

    public void SetEnabled(bool enabled)
    {
        this.enabled = enabled;
    }

    public void UpdateNavigation()
    {
        if (!enabled) return;

        // 处理Tab键导航
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            // 移动到下一个可选择元素
            // 简化实现
        }

        // 处理方向键导航
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
            Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            // 在UI元素间导航
            // 简化实现
        }
    }
}

// 高对比度模式
public class HighContrastMode
{
    public void ApplyHighContrast(bool enabled)
    {
        if (enabled)
        {
            // 应用高对比度主题
            // 简化实现
        }
        else
        {
            // 恢复正常主题
            // 简化实现
        }
    }
}

// 字幕系统
public class SubtitleSystem
{
    private bool enabled = true;
    private string currentSubtitle = "";
    private float subtitleTimer = 0f;

    public void SetEnabled(bool enabled)
    {
        this.enabled = enabled;
    }

    public void ShowSubtitle(string text, float duration)
    {
        if (!enabled) return;

        currentSubtitle = text;
        subtitleTimer = duration;

        // 显示字幕UI
        // 简化实现
        Debug.Log($"字幕: {text}");
    }

    public void UpdateSubtitles()
    {
        if (subtitleTimer > 0)
        {
            subtitleTimer -= Time.deltaTime;
            if (subtitleTimer <= 0)
            {
                currentSubtitle = "";
                // 隐藏字幕UI
            }
        }
    }
}

// 音频描述系统
public class AudioDescriptionSystem
{
    private bool enabled = false;
    private AudioSource audioSource;

    public AudioDescriptionSystem()
    {
        // 创建音频源
        GameObject go = new GameObject("AudioDescriptionSource");
        audioSource = go.AddComponent<AudioSource>();
    }

    public void SetEnabled(bool enabled)
    {
        this.enabled = enabled;
    }

    public void PlayDescription(AudioClip clip, string text = null)
    {
        if (!enabled || audioSource == null) return;

        audioSource.clip = clip;
        audioSource.Play();

        if (!string.IsNullOrEmpty(text))
        {
            // 显示音频描述文本
            Debug.Log($"音频描述: {text}");
        }
    }

    public void UpdateDescriptions()
    {
        // 更新音频描述状态
    }
}

// 无障碍UI元素接口
public interface AccessibleUIElement
{
    void InitializeAccessibility();
    void ApplyHighContrast(bool enabled);
    void ApplyLargeText(bool enabled);
    void ApplyColorBlindSupport(ColorBlindType type);
    void ApplyReducedMotion(bool enabled, float scale);
}

// 枚举定义
public enum ColorBlindType
{
    None,
    Protanopia,    // 红色盲
    Deuteranopia,  // 绿色盲
    Tritanopia,    // 蓝色盲
    Achromatopsia  // 全色盲
}
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System;
using System.Collections;

namespace TD_RTS.Core
{
    /// <summary>
    /// 本地化管理器，支持运行时缺失键回退和分析跟踪
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        [Header("配置")]
        public string defaultLanguage = "en_US";
        public string currentLanguage = "en_US";
        public bool enableRuntimeFallback = true;
        public bool enableAnalyticsTracking = true;
        public string fallbackKeyPrefix = "MISSING_";
        
        [Header("调试")]
        public bool logMissingKeys = true;
        public bool logAnalyticsEvents = false;

        private Dictionary<string, string> currentLocalizationData;
        private Dictionary<string, string> fallbackLocalizationData;
        private Dictionary<string, int> missingKeyCounts = new Dictionary<string, int>();
        private Dictionary<string, int> analyticsEvents = new Dictionary<string, int>();

        public static LocalizationManager Instance { get; private set; }

        public System.Action<string> OnLanguageChanged;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeLocalization();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeLocalization()
        {
            // 加载默认语言
            LoadLanguage(defaultLanguage);
            
            // 设置当前语言
            SetLanguage(currentLanguage);
        }

        /// <summary>
        /// 设置当前语言
        /// </summary>
        public void SetLanguage(string languageCode)
        {
            if (currentLanguage == languageCode) return;
            
            currentLanguage = languageCode;
            LoadLanguage(languageCode);
            
            OnLanguageChanged?.Invoke(languageCode);
            
            if (logAnalyticsEvents)
            {
                Debug.Log($"[LocalizationManager] 语言切换为: {languageCode}");
            }
            
            // 发送分析事件
            if (enableAnalyticsTracking)
            {
                TrackAnalyticsEvent("language_changed", new Dictionary<string, object>
                {
                    {"language", languageCode},
                    {"timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}
                });
            }
        }

        /// <summary>
        /// 获取本地化文本
        /// </summary>
        public string GetText(string key, params object[] parameters)
        {
            string text = GetLocalizedText(key);
            
            // 如果启用运行时回退且文本为key本身（表示未找到）
            if (enableRuntimeFallback && text == key)
            {
                text = GetFallbackText(key);
                
                // 记录缺失键
                if (logMissingKeys)
                {
                    Debug.LogWarning($"[LocalizationManager] 缺失键: {key} (语言: {currentLanguage})");
                }
                
                // 统计缺失键
                if (!missingKeyCounts.ContainsKey(key))
                {
                    missingKeyCounts[key] = 0;
                }
                missingKeyCounts[key]++;
                
                // 发送分析事件
                if (enableAnalyticsTracking)
                {
                    TrackAnalyticsEvent("missing_localization_key", new Dictionary<string, object>
                    {
                        {"key", key},
                        {"language", currentLanguage},
                        {"count", missingKeyCounts[key]}
                    });
                }
            }
            
            // 参数替换
            if (parameters != null && parameters.Length > 0)
            {
                text = FormatText(text, parameters);
            }
            
            return text;
        }

        /// <summary>
        /// 获取本地化文本（无参数）
        /// </summary>
        public string GetText(string key)
        {
            return GetText(key, null);
        }

        /// <summary>
        /// 检查键是否存在
        /// </summary>
        public bool HasKey(string key)
        {
            return currentLocalizationData != null && currentLocalizationData.ContainsKey(key);
        }

        /// <summary>
        /// 获取所有可用的语言
        /// </summary>
        public List<string> GetAvailableLanguages()
        {
            var languages = new List<string>();
            string localizationPath = Path.Combine(Application.streamingAssetsPath, "Localization");
            
            if (Directory.Exists(localizationPath))
            {
                var files = Directory.GetFiles(localizationPath, "*.json");
                foreach (var file in files)
                {
                    string fileName = Path.GetFileNameWithoutExtension(file);
                    languages.Add(fileName);
                }
            }
            
            return languages;
        }

        /// <summary>
        /// 获取缺失键统计
        /// </summary>
        public Dictionary<string, int> GetMissingKeyStats()
        {
            return new Dictionary<string, int>(missingKeyCounts);
        }

        /// <summary>
        /// 获取分析事件统计
        /// </summary>
        public Dictionary<string, int> GetAnalyticsStats()
        {
            return new Dictionary<string, int>(analyticsEvents);
        }

        /// <summary>
        /// 重置统计信息
        /// </summary>
        public void ResetStats()
        {
            missingKeyCounts.Clear();
            analyticsEvents.Clear();
        }

        private void LoadLanguage(string languageCode)
        {
            // 尝试从StreamingAssets加载
            string filePath = Path.Combine(Application.streamingAssetsPath, "Localization", $"{languageCode}.json");
            
            if (File.Exists(filePath))
            {
                try
                {
                    string jsonContent = File.ReadAllText(filePath);
                    currentLocalizationData = ParseLocalizationJson(jsonContent);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LocalizationManager] 加载语言文件失败: {filePath}, 错误: {e.Message}");
                    currentLocalizationData = new Dictionary<string, string>();
                }
            }
            else
            {
                // 尝试从Resources加载
                var localizationSO = Resources.Load<LocalizationSO>($"Localization/{languageCode}");
                if (localizationSO != null)
                {
                    currentLocalizationData = new Dictionary<string, string>();
                    foreach (var entry in localizationSO.entries)
                    {
                        currentLocalizationData[entry.key] = entry.value;
                    }
                }
                else
                {
                    Debug.LogWarning($"[LocalizationManager] 未找到语言文件: {languageCode}");
                    currentLocalizationData = new Dictionary<string, string>();
                }
            }
            
            // 加载回退语言（默认语言）
            if (languageCode != defaultLanguage)
            {
                LoadFallbackLanguage();
            }
        }

        private void LoadFallbackLanguage()
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, "Localization", $"{defaultLanguage}.json");
            
            if (File.Exists(filePath))
            {
                try
                {
                    string jsonContent = File.ReadAllText(filePath);
                    fallbackLocalizationData = ParseLocalizationJson(jsonContent);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LocalizationManager] 加载回退语言文件失败: {filePath}, 错误: {e.Message}");
                    fallbackLocalizationData = new Dictionary<string, string>();
                }
            }
            else
            {
                var localizationSO = Resources.Load<LocalizationSO>($"Localization/{defaultLanguage}");
                if (localizationSO != null)
                {
                    fallbackLocalizationData = new Dictionary<string, string>();
                    foreach (var entry in localizationSO.entries)
                    {
                        fallbackLocalizationData[entry.key] = entry.value;
                    }
                }
                else
                {
                    fallbackLocalizationData = new Dictionary<string, string>();
                }
            }
        }

        private string GetLocalizedText(string key)
        {
            if (currentLocalizationData != null && currentLocalizationData.ContainsKey(key))
            {
                return currentLocalizationData[key];
            }
            
            return key; // 返回key本身表示未找到
        }

        private string GetFallbackText(string key)
        {
            if (fallbackLocalizationData != null && fallbackLocalizationData.ContainsKey(key))
            {
                return fallbackLocalizationData[key];
            }
            
            // 如果回退语言也没有，返回带前缀的key
            return $"{fallbackKeyPrefix}{key}";
        }

        private string FormatText(string text, object[] parameters)
        {
            try
            {
                // 支持 {0}, {1} 格式的参数替换
                return string.Format(text, parameters);
            }
            catch (Exception e)
            {
                Debug.LogError($"[LocalizationManager] 文本格式化失败: {text}, 参数: {string.Join(", ", parameters)}, 错误: {e.Message}");
                return text;
            }
        }

        private Dictionary<string, string> ParseLocalizationJson(string jsonContent)
        {
            var data = new Dictionary<string, string>();
            
            try
            {
                // 简单的JSON解析（实际项目中建议使用Newtonsoft.Json）
                var jsonObject = JsonUtility.FromJson<LocalizationJsonData>(jsonContent);
                
                if (jsonObject.entries != null)
                {
                    foreach (var entry in jsonObject.entries)
                    {
                        data[entry.key] = entry.value;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[LocalizationManager] JSON解析失败: {e.Message}");
            }
            
            return data;
        }

        private void TrackAnalyticsEvent(string eventName, Dictionary<string, object> parameters)
        {
            if (!enableAnalyticsTracking) return;
            
            // 统计事件
            if (!analyticsEvents.ContainsKey(eventName))
            {
                analyticsEvents[eventName] = 0;
            }
            analyticsEvents[eventName]++;
            
            if (logAnalyticsEvents)
            {
                Debug.Log($"[LocalizationManager] 分析事件: {eventName}, 参数: {string.Join(", ", parameters)}");
            }
            
            // 这里可以集成到实际的分析系统（如Firebase Analytics）
            // FirebaseAnalytics.LogEvent(eventName, parameters);
        }

        // 编辑器调试方法
        [ContextMenu("显示统计信息")]
        private void ShowStats()
        {
            Debug.Log($"[LocalizationManager] 当前语言: {currentLanguage}");
            Debug.Log($"[LocalizationManager] 缺失键数: {missingKeyCounts.Count}");
            Debug.Log($"[LocalizationManager] 分析事件数: {analyticsEvents.Count}");
            
            foreach (var kvp in missingKeyCounts)
            {
                Debug.Log($"[LocalizationManager] 缺失键: {kvp.Key} (次数: {kvp.Value})");
            }
        }
    }

    [System.Serializable]
    public class LocalizationJsonData
    {
        public LocalizationJsonEntry[] entries;
    }

    [System.Serializable]
    public class LocalizationJsonEntry
    {
        public string key;
        public string value;
    }
}

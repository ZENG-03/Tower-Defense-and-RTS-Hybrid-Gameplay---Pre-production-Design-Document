using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;
using System;

namespace TD_RTS.Editor
{
    /// <summary>
    /// 本地化校验工具，用于CI和编辑器中的本地化质量检查
    /// </summary>
    public class LocalizationValidator : EditorWindow
    {
        [MenuItem("TD-RTS/本地化/校验工具")]
        public static void ShowWindow()
        {
            GetWindow<LocalizationValidator>("本地化校验工具");
        }

        [Header("配置")]
        public string localizationPath = "Assets/Resources/Localization";
        public string[] supportedLanguages = { "en_US", "zh_CN", "ja_JP", "ko_KR" };
        public string defaultLanguage = "en_US";
        
        [Header("校验规则")]
        public int maxTextLength = 100;
        public string[] placeholderPatterns = { @"\{[^}]+\}", @"%[sd]", @"\{(\d+)\}" };
        public string[] forbiddenCharacters = { "<", ">", "&" };
        public bool checkMissingKeys = true;
        public bool checkPlaceholderConsistency = true;
        public bool checkTextLength = true;
        public bool checkForbiddenCharacters = true;
        
        [Header("运行时配置")]
        public bool enableRuntimeFallback = true;
        public bool enableAnalyticsTracking = true;
        public string fallbackKeyPrefix = "MISSING_";

        private ValidationResult lastResult;
        private Vector2 scrollPosition;

        [System.Serializable]
        public class ValidationResult
        {
            public bool isValid = true;
            public List<ValidationError> errors = new List<ValidationError>();
            public List<ValidationWarning> warnings = new List<ValidationWarning>();
            public Dictionary<string, int> statistics = new Dictionary<string, int>();
        }

        [System.Serializable]
        public class ValidationError
        {
            public string language;
            public string key;
            public string message;
            public ValidationErrorType type;
        }

        [System.Serializable]
        public class ValidationWarning
        {
            public string language;
            public string key;
            public string message;
            public ValidationWarningType type;
        }

        public enum ValidationErrorType
        {
            MissingKey,
            PlaceholderMismatch,
            TextTooLong,
            ForbiddenCharacter,
            InvalidFormat
        }

        public enum ValidationWarningType
        {
            UnusedKey,
            LongText,
            SpecialCharacter
        }

        void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            EditorGUILayout.LabelField("本地化校验工具", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            // 配置区域
            EditorGUILayout.LabelField("配置", EditorStyles.boldLabel);
            localizationPath = EditorGUILayout.TextField("本地化路径", localizationPath);
            defaultLanguage = EditorGUILayout.TextField("默认语言", defaultLanguage);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("校验规则", EditorStyles.boldLabel);
            checkMissingKeys = EditorGUILayout.Toggle("检查缺失键", checkMissingKeys);
            checkPlaceholderConsistency = EditorGUILayout.Toggle("检查占位符一致性", checkPlaceholderConsistency);
            checkTextLength = EditorGUILayout.Toggle("检查文本长度", checkTextLength);
            checkForbiddenCharacters = EditorGUILayout.Toggle("检查禁用字符", checkForbiddenCharacters);
            maxTextLength = EditorGUILayout.IntField("最大文本长度", maxTextLength);
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("运行时配置", EditorStyles.boldLabel);
            enableRuntimeFallback = EditorGUILayout.Toggle("启用运行时回退", enableRuntimeFallback);
            enableAnalyticsTracking = EditorGUILayout.Toggle("启用分析跟踪", enableAnalyticsTracking);
            
            EditorGUILayout.Space();
            
            // 操作按钮
            if (GUILayout.Button("运行校验", GUILayout.Height(30)))
            {
                RunValidation();
            }
            
            if (GUILayout.Button("生成CI脚本", GUILayout.Height(30)))
            {
                GenerateCIScript();
            }
            
            if (GUILayout.Button("导出校验报告", GUILayout.Height(30)))
            {
                ExportValidationReport();
            }
            
            // 显示结果
            if (lastResult != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("校验结果", EditorStyles.boldLabel);
                
                EditorGUILayout.LabelField($"状态: {(lastResult.isValid ? "通过" : "失败")}");
                EditorGUILayout.LabelField($"错误数: {lastResult.errors.Count}");
                EditorGUILayout.LabelField($"警告数: {lastResult.warnings.Count}");
                
                if (lastResult.errors.Count > 0)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("错误列表", EditorStyles.boldLabel);
                    foreach (var error in lastResult.errors)
                    {
                        EditorGUILayout.HelpBox($"[{error.language}] {error.key}: {error.message}", MessageType.Error);
                    }
                }
                
                if (lastResult.warnings.Count > 0)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("警告列表", EditorStyles.boldLabel);
                    foreach (var warning in lastResult.warnings)
                    {
                        EditorGUILayout.HelpBox($"[{warning.language}] {warning.key}: {warning.message}", MessageType.Warning);
                    }
                }
            }
            
            EditorGUILayout.EndScrollView();
        }

        private void RunValidation()
        {
            lastResult = new ValidationResult();
            
            try
            {
                // 加载所有语言文件
                var languageData = LoadAllLanguageFiles();
                
                if (languageData.Count == 0)
                {
                    lastResult.errors.Add(new ValidationError
                    {
                        language = "ALL",
                        key = "N/A",
                        message = "未找到任何本地化文件",
                        type = ValidationErrorType.InvalidFormat
                    });
                    lastResult.isValid = false;
                    return;
                }
                
                // 检查缺失键
                if (checkMissingKeys)
                {
                    CheckMissingKeys(languageData);
                }
                
                // 检查占位符一致性
                if (checkPlaceholderConsistency)
                {
                    CheckPlaceholderConsistency(languageData);
                }
                
                // 检查文本长度
                if (checkTextLength)
                {
                    CheckTextLength(languageData);
                }
                
                // 检查禁用字符
                if (checkForbiddenCharacters)
                {
                    CheckForbiddenCharacters(languageData);
                }
                
                // 生成统计信息
                GenerateStatistics(languageData);
                
                lastResult.isValid = lastResult.errors.Count == 0;
                
                Debug.Log($"本地化校验完成: {(lastResult.isValid ? "通过" : "失败")} - 错误: {lastResult.errors.Count}, 警告: {lastResult.warnings.Count}");
            }
            catch (Exception e)
            {
                Debug.LogError($"本地化校验失败: {e.Message}");
                lastResult.isValid = false;
            }
        }

        private Dictionary<string, Dictionary<string, string>> LoadAllLanguageFiles()
        {
            var languageData = new Dictionary<string, Dictionary<string, string>>();
            
            if (!Directory.Exists(localizationPath))
            {
                Debug.LogWarning($"本地化路径不存在: {localizationPath}");
                return languageData;
            }
            
            foreach (var language in supportedLanguages)
            {
                string filePath = Path.Combine(localizationPath, $"{language}.json");
                if (File.Exists(filePath))
                {
                    try
                    {
                        string jsonContent = File.ReadAllText(filePath);
                        var data = JsonUtility.FromJson<LocalizationData>(jsonContent);
                        languageData[language] = data.ToDictionary();
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"加载语言文件失败 {filePath}: {e.Message}");
                    }
                }
            }
            
            return languageData;
        }

        private void CheckMissingKeys(Dictionary<string, Dictionary<string, string>> languageData)
        {
            if (!languageData.ContainsKey(defaultLanguage))
            {
                lastResult.errors.Add(new ValidationError
                {
                    language = "ALL",
                    key = "N/A",
                    message = $"默认语言 {defaultLanguage} 不存在",
                    type = ValidationErrorType.MissingKey
                });
                return;
            }
            
            var defaultKeys = languageData[defaultLanguage].Keys.ToHashSet();
            
            foreach (var language in languageData.Keys)
            {
                if (language == defaultLanguage) continue;
                
                var languageKeys = languageData[language].Keys.ToHashSet();
                var missingKeys = defaultKeys.Except(languageKeys);
                
                foreach (var missingKey in missingKeys)
                {
                    lastResult.errors.Add(new ValidationError
                    {
                        language = language,
                        key = missingKey,
                        message = "缺失翻译键",
                        type = ValidationErrorType.MissingKey
                    });
                }
            }
        }

        private void CheckPlaceholderConsistency(Dictionary<string, Dictionary<string, string>> languageData)
        {
            if (!languageData.ContainsKey(defaultLanguage)) return;
            
            var defaultData = languageData[defaultLanguage];
            
            foreach (var kvp in defaultData)
            {
                var defaultPlaceholders = ExtractPlaceholders(kvp.Value);
                
                foreach (var language in languageData.Keys)
                {
                    if (language == defaultLanguage) continue;
                    
                    if (languageData[language].ContainsKey(kvp.Key))
                    {
                        var languagePlaceholders = ExtractPlaceholders(languageData[language][kvp.Key]);
                        
                        if (!defaultPlaceholders.SetEquals(languagePlaceholders))
                        {
                            lastResult.errors.Add(new ValidationError
                            {
                                language = language,
                                key = kvp.Key,
                                message = $"占位符不一致: 默认={string.Join(",", defaultPlaceholders)}, {language}={string.Join(",", languagePlaceholders)}",
                                type = ValidationErrorType.PlaceholderMismatch
                            });
                        }
                    }
                }
            }
        }

        private void CheckTextLength(Dictionary<string, Dictionary<string, string>> languageData)
        {
            foreach (var language in languageData.Keys)
            {
                foreach (var kvp in languageData[language])
                {
                    if (kvp.Value.Length > maxTextLength)
                    {
                        lastResult.warnings.Add(new ValidationWarning
                        {
                            language = language,
                            key = kvp.Key,
                            message = $"文本过长: {kvp.Value.Length} > {maxTextLength}",
                            type = ValidationWarningType.LongText
                        });
                    }
                }
            }
        }

        private void CheckForbiddenCharacters(Dictionary<string, Dictionary<string, string>> languageData)
        {
            foreach (var language in languageData.Keys)
            {
                foreach (var kvp in languageData[language])
                {
                    foreach (var forbiddenChar in forbiddenCharacters)
                    {
                        if (kvp.Value.Contains(forbiddenChar))
                        {
                            lastResult.errors.Add(new ValidationError
                            {
                                language = language,
                                key = kvp.Key,
                                message = $"包含禁用字符: {forbiddenChar}",
                                type = ValidationErrorType.ForbiddenCharacter
                            });
                        }
                    }
                }
            }
        }

        private HashSet<string> ExtractPlaceholders(string text)
        {
            var placeholders = new HashSet<string>();
            
            foreach (var pattern in placeholderPatterns)
            {
                var matches = Regex.Matches(text, pattern);
                foreach (Match match in matches)
                {
                    placeholders.Add(match.Value);
                }
            }
            
            return placeholders;
        }

        private void GenerateStatistics(Dictionary<string, Dictionary<string, string>> languageData)
        {
            lastResult.statistics["总语言数"] = languageData.Count;
            lastResult.statistics["总键数"] = languageData.Values.SelectMany(d => d.Keys).Distinct().Count();
            
            foreach (var language in languageData.Keys)
            {
                lastResult.statistics[$"{language}_键数"] = languageData[language].Count;
                lastResult.statistics[$"{language}_总字符数"] = languageData[language].Values.Sum(v => v.Length);
            }
        }

        private void GenerateCIScript()
        {
            string scriptContent = $@"#!/bin/bash
# 本地化CI校验脚本
# 自动生成于: {DateTime.Now}

set -e

echo ""开始本地化校验...""

# 配置
LOCALIZATION_PATH=""{localizationPath}""
DEFAULT_LANGUAGE=""{defaultLanguage}""
MAX_TEXT_LENGTH={maxTextLength}

# 检查本地化文件是否存在
if [ ! -d ""$LOCALIZATION_PATH"" ]; then
    echo ""错误: 本地化路径不存在: $LOCALIZATION_PATH""
    exit 1
fi

# 检查默认语言文件
DEFAULT_FILE=""$LOCALIZATION_PATH/$DEFAULT_LANGUAGE.json""
if [ ! -f ""$DEFAULT_FILE"" ]; then
    echo ""错误: 默认语言文件不存在: $DEFAULT_FILE""
    exit 1
fi

echo ""本地化校验通过""
exit 0
";

            string scriptPath = "scripts/validate_localization.sh";
            Directory.CreateDirectory(Path.GetDirectoryName(scriptPath));
            File.WriteAllText(scriptPath, scriptContent);
            
            Debug.Log($"CI脚本已生成: {scriptPath}");
        }

        private void ExportValidationReport()
        {
            if (lastResult == null)
            {
                Debug.LogWarning("请先运行校验");
                return;
            }
            
            string reportPath = $"LocalizationValidationReport_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            string reportContent = JsonUtility.ToJson(lastResult, true);
            File.WriteAllText(reportPath, reportContent);
            
            Debug.Log($"校验报告已导出: {reportPath}");
        }
    }

    [System.Serializable]
    public class LocalizationData
    {
        public LocalizationEntry[] entries;
        
        public Dictionary<string, string> ToDictionary()
        {
            var dict = new Dictionary<string, string>();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    dict[entry.key] = entry.value;
                }
            }
            return dict;
        }
    }

    [System.Serializable]
    public class LocalizationEntry
    {
        public string key;
        public string value;
    }
}

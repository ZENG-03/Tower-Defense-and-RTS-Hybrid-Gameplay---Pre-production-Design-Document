using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.IO;
using System.Linq;

namespace TD_RTS.Editor
{
    /// <summary>
    /// 本地化验证器 - 在编辑器中检查本地化文件的一致性和完整性
    /// </summary>
    public class I18nValidator : EditorWindow
    {
        private Vector2 scrollPosition;
        private List<string> validationResults = new List<string>();
        private bool showWarnings = true;
        private bool showErrors = true;
        private bool autoValidate = true;
        
        // 配置参数
        private int maxUITextLength = 50;
        private int maxDescriptionLength = 200;
        private int maxErrorMessageLength = 100;
        
        [MenuItem("TD_RTS/本地化验证器")]
        public static void ShowWindow()
        {
            var window = GetWindow<I18nValidator>("本地化验证器");
            window.minSize = new Vector2(600, 400);
            window.Show();
        }
        
        private void OnEnable()
        {
            if (autoValidate)
            {
                ValidateAll();
            }
        }
        
        private void OnGUI()
        {
            EditorGUILayout.BeginVertical();
            
            // 配置区域
            DrawConfigurationSection();
            
            EditorGUILayout.Space();
            
            // 控制按钮
            DrawControlButtons();
            
            EditorGUILayout.Space();
            
            // 结果显示
            DrawResultsSection();
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawConfigurationSection()
        {
            EditorGUILayout.LabelField("配置", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            
            autoValidate = EditorGUILayout.Toggle("自动验证", autoValidate);
            showErrors = EditorGUILayout.Toggle("显示错误", showErrors);
            showWarnings = EditorGUILayout.Toggle("显示警告", showWarnings);
            
            EditorGUILayout.Space();
            
            EditorGUILayout.LabelField("长度限制", EditorStyles.boldLabel);
            maxUITextLength = EditorGUILayout.IntField("UI文本最大长度", maxUITextLength);
            maxDescriptionLength = EditorGUILayout.IntField("描述文本最大长度", maxDescriptionLength);
            maxErrorMessageLength = EditorGUILayout.IntField("错误消息最大长度", maxErrorMessageLength);
            
            if (EditorGUI.EndChangeCheck() && autoValidate)
            {
                ValidateAll();
            }
        }
        
        private void DrawControlButtons()
        {
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("验证所有", GUILayout.Height(30)))
            {
                ValidateAll();
            }
            
            if (GUILayout.Button("验证占位符", GUILayout.Height(30)))
            {
                ValidatePlaceholders();
            }
            
            if (GUILayout.Button("验证长度", GUILayout.Height(30)))
            {
                ValidateLengths();
            }
            
            if (GUILayout.Button("检查硬编码", GUILayout.Height(30)))
            {
                CheckHardcodedStrings();
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawResultsSection()
        {
            EditorGUILayout.LabelField("验证结果", EditorStyles.boldLabel);
            
            if (validationResults.Count == 0)
            {
                EditorGUILayout.HelpBox("点击上方按钮开始验证", MessageType.Info);
                return;
            }
            
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            foreach (var result in validationResults)
            {
                MessageType messageType = MessageType.Info;
                
                if (result.StartsWith("❌"))
                {
                    messageType = MessageType.Error;
                    if (!showErrors) continue;
                }
                else if (result.StartsWith("⚠️"))
                {
                    messageType = MessageType.Warning;
                    if (!showWarnings) continue;
                }
                else if (result.StartsWith("✅"))
                {
                    messageType = MessageType.Info;
                }
                
                EditorGUILayout.HelpBox(result, messageType);
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void ValidateAll()
        {
            validationResults.Clear();
            
            ValidatePlaceholders();
            ValidateLengths();
            CheckHardcodedStrings();
            ValidateJsonSchema();
            
            if (validationResults.Count == 0)
            {
                validationResults.Add("✅ 所有验证通过!");
            }
        }
        
        public void ValidatePlaceholders()
        {
            validationResults.Add("🔍 检查占位符一致性...");
            
            // 检查 ui_tokens.json
            string uiTokensPath = "ui_tokens.json";
            if (File.Exists(uiTokensPath))
            {
                try
                {
                    string jsonContent = File.ReadAllText(uiTokensPath);
                    // 使用简单的字符串解析，因为 JsonUtility 不支持 Dictionary
                    var lines = jsonContent.Split('\n');
                    
                    foreach (string line in lines)
                    {
                        if (line.Contains(":"))
                        {
                            var parts = line.Split(':');
                            if (parts.Length >= 2)
                            {
                                string key = parts[0].Trim().Trim('"', ' ', '\t');
                                string value = string.Join(":", parts.Skip(1)).Trim().Trim('"', ',', ' ', '\t');
                                
                                var placeholders = Regex.Matches(value, @"\{[^}]+\}");
                                
                                foreach (Match match in placeholders)
                                {
                                    string placeholder = match.Value;
                                    if (!Regex.IsMatch(placeholder, @"^\{[a-zA-Z_][a-zA-Z0-9_]*\}$"))
                                    {
                                        validationResults.Add($"❌ ui_tokens.json: 无效占位符格式 '{placeholder}' 在键 '{key}'");
                                    }
                                }
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    validationResults.Add($"❌ ui_tokens.json: 解析错误 - {e.Message}");
                }
            }
            else
            {
                validationResults.Add("⚠️ ui_tokens.json 文件不存在");
            }
        }
        
        public void ValidateLengths()
        {
            validationResults.Add("🔍 检查文本长度限制...");
            
            string uiTokensPath = "ui_tokens.json";
            if (File.Exists(uiTokensPath))
            {
                try
                {
                    string jsonContent = File.ReadAllText(uiTokensPath);
                    var lines = jsonContent.Split('\n');
                    
                    foreach (string line in lines)
                    {
                        if (line.Contains(":"))
                        {
                            var parts = line.Split(':');
                            if (parts.Length >= 2)
                            {
                                string key = parts[0].Trim().Trim('"', ' ', '\t');
                                string value = string.Join(":", parts.Skip(1)).Trim().Trim('"', ',', ' ', '\t');
                                int length = value.Length;
                                
                                string keyLower = key.ToLower();
                                
                                if (keyLower.Contains("button") || keyLower.Contains("label"))
                                {
                                    if (length > maxUITextLength)
                                    {
                                        validationResults.Add($"❌ UI文本过长 ({length} > {maxUITextLength}): '{key}' = '{value}'");
                                    }
                                }
                                else if (keyLower.Contains("description") || keyLower.Contains("desc"))
                                {
                                    if (length > maxDescriptionLength)
                                    {
                                        validationResults.Add($"⚠️ 描述文本过长 ({length} > {maxDescriptionLength}): '{key}' = '{value}'");
                                    }
                                }
                                else if (keyLower.Contains("error") || keyLower.Contains("warning"))
                                {
                                    if (length > maxErrorMessageLength)
                                    {
                                        validationResults.Add($"❌ 错误消息过长 ({length} > {maxErrorMessageLength}): '{key}' = '{value}'");
                                    }
                                }
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    validationResults.Add($"❌ ui_tokens.json: 解析错误 - {e.Message}");
                }
            }
        }
        
        public void CheckHardcodedStrings()
        {
            validationResults.Add("🔍 检查硬编码中文字符串...");
            
            string[] scriptFiles = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
            int hardcodedCount = 0;
            
            foreach (string filePath in scriptFiles)
            {
                try
                {
                    string content = File.ReadAllText(filePath);
                    string[] lines = content.Split('\n');
                    
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        
                        // 查找包含中文字符的字符串
                        if (Regex.IsMatch(line, @"""[^""]*[\u4e00-\u9fff]+[^""]*"""))
                        {
                            // 检查是否使用了本地化
                            if (!line.Contains("LocalizationSO") && !line.Contains("GetLocalizedText"))
                            {
                                hardcodedCount++;
                                string relativePath = filePath.Replace(Application.dataPath, "Assets");
                                validationResults.Add($"❌ {relativePath}:{i + 1}: 发现硬编码中文字符串，应使用本地化: {line.Trim()}");
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    validationResults.Add($"❌ {filePath}: 读取错误 - {e.Message}");
                }
            }
            
            if (hardcodedCount == 0)
            {
                validationResults.Add("✅ 未发现硬编码中文字符串");
            }
        }
        
        private void ValidateJsonSchema()
        {
            validationResults.Add("🔍 验证 JSON Schema...");
            
            string schemaPath = "ui_config_schema.json";
            string tokensPath = "ui_tokens.json";
            
            if (File.Exists(schemaPath) && File.Exists(tokensPath))
            {
                try
                {
                    string schemaContent = File.ReadAllText(schemaPath);
                    string tokensContent = File.ReadAllText(tokensPath);
                    
                    // 简单的 JSON 格式验证
                    try
                    {
                        JsonUtility.FromJson<object>(schemaContent);
                        validationResults.Add("✅ Schema JSON 格式验证通过");
                    }
                    catch (System.Exception e)
                    {
                        validationResults.Add($"❌ Schema JSON 格式错误: {e.Message}");
                    }
                    
                    try
                    {
                        JsonUtility.FromJson<object>(tokensContent);
                        validationResults.Add("✅ Tokens JSON 格式验证通过");
                    }
                    catch (System.Exception e)
                    {
                        validationResults.Add($"❌ Tokens JSON 格式错误: {e.Message}");
                    }
                }
                catch (System.Exception e)
                {
                    validationResults.Add($"❌ JSON Schema 验证失败: {e.Message}");
                }
            }
            else
            {
                validationResults.Add("⚠️ Schema 或 Tokens 文件不存在");
            }
        }
    }
    
    /// <summary>
    /// 本地化验证的菜单项
    /// </summary>
    public static class I18nValidationMenu
    {
        [MenuItem("TD_RTS/本地化/验证占位符")]
        public static void ValidatePlaceholders()
        {
            var window = GetWindow<I18nValidator>("本地化验证器");
            window.ValidatePlaceholders();
            window.Show();
        }
        
        [MenuItem("TD_RTS/本地化/验证长度限制")]
        public static void ValidateLengths()
        {
            var window = GetWindow<I18nValidator>("本地化验证器");
            window.ValidateLengths();
            window.Show();
        }
        
        [MenuItem("TD_RTS/本地化/检查硬编码字符串")]
        public static void CheckHardcodedStrings()
        {
            var window = GetWindow<I18nValidator>("本地化验证器");
            window.CheckHardcodedStrings();
            window.Show();
        }
    }
}

// 文件: Assets/Editor/SchemaToSoGenerator.cs
// 说明: 将项目中的 JSON schema（位于 02-技术实现文档）转换为可序列化的 ScriptableObject / C# 类的编辑器工具。
// 用法: 在 Editor 中打开工具窗口，选择 schema 文件并生成对应的类文件到 Assets/Scripts/LevelEditor/Generated。
// 注意: 生成器为保守实现，支持基础类型与嵌套对象；生成结果可能需要手动审阅以满足项目具体需求。

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Simple Schema -> ScriptableObject generator for project JSON schemas located in 02-技术实现文档.
/// This generator is intentionally conservative (handles string/integer/number/boolean/object/array) and creates nested [Serializable] classes.
/// For patternProperties it creates KeyValue[] pairs.
/// Generated files are placed under Assets/Scripts/LevelEditor/Generated
/// </summary>
public class SchemaToSoGenerator : EditorWindow
{
    private string schemaFolderPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "02-技术实现文档"));
    private string outputFolder = "Assets/Scripts/LevelEditor/Generated";
    private string[] schemaFiles = new string[0];
    private bool[] selected;

    [MenuItem("Tools/Level Editor/Generate SO From Schema")]
    public static void Open()
    {
        GetWindow<SchemaToSoGenerator>("Schema -> SO");
    }

    void OnEnable()
    {
        RefreshSchemaList();
    }

    void RefreshSchemaList()
    {
        if (!Directory.Exists(schemaFolderPath))
        {
            schemaFiles = new string[0];
            selected = new bool[0];
            return;
        }
        schemaFiles = Directory.GetFiles(schemaFolderPath, "*_schema.json", SearchOption.TopDirectoryOnly);
        if (schemaFiles.Length == 0)
        {
            // also include descriptor.json
            schemaFiles = Directory.GetFiles(schemaFolderPath, "*.json", SearchOption.TopDirectoryOnly);
        }
        selected = new bool[schemaFiles.Length];
        for (int i = 0; i < selected.Length; i++) selected[i] = true;
    }

    void OnGUI()
    {
        GUILayout.Label("Schema -> ScriptableObject Generator", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Schema folder", GUILayout.Width(100));
        EditorGUILayout.LabelField(schemaFolderPath);
        if (GUILayout.Button("Open Folder", GUILayout.Width(100)))
        {
            EditorUtility.RevealInFinder(schemaFolderPath);
        }
        if (GUILayout.Button("Refresh", GUILayout.Width(80))) RefreshSchemaList();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Found schemas:", EditorStyles.boldLabel);
        if (schemaFiles.Length == 0)
        {
            EditorGUILayout.HelpBox("No schema files found in the expected folder. Make sure 02-技术实现文档 contains your schema JSON.", MessageType.Warning);
        }
        else
        {
            for (int i = 0; i < schemaFiles.Length; i++)
            {
                EditorGUILayout.BeginHorizontal();
                selected[i] = EditorGUILayout.ToggleLeft(Path.GetFileName(schemaFiles[i]), selected[i]);
                EditorGUILayout.EndHorizontal();
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Output folder (in project)", GUILayout.Width(150));
        outputFolder = EditorGUILayout.TextField(outputFolder);
        if (GUILayout.Button("Generate Selected"))
        {
            GenerateSelected();
        }
    }

    void GenerateSelected()
    {
        EnsureOutputFolderExists();
        int genCount = 0;
        for (int i = 0; i < schemaFiles.Length; i++)
        {
            if (!selected[i]) continue;
            try
            {
                if (GenerateFromSchemaFile(schemaFiles[i])) genCount++;
            }
            catch (Exception ex)
            {
                Debug.LogError($"生成失败 {schemaFiles[i]}: {ex.Message}");
            }
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("完成", $"已生成 {genCount} 个类文件到 {outputFolder}", "OK");
    }

    void EnsureOutputFolderExists()
    {
        if (!AssetDatabase.IsValidFolder(outputFolder))
        {
            string[] parts = outputFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }

    bool GenerateFromSchemaFile(string schemaPath)
    {
        // 读取文件原始文本
        string raw = File.ReadAllText(schemaPath);
        // title or filename as class name
        // 优先读取 schema 内的 "title" 字段作为类名的基础；若不存在则用文件名并替换非法字符。
        string title = ExtractJsonStringValue(raw, "title");
        if (string.IsNullOrEmpty(title))
        {
            title = Path.GetFileNameWithoutExtension(schemaPath);
            title = Regex.Replace(title, "[^a-zA-Z0-9_]", "_");
        }

        // 生成两个类型名：一个用于 ScriptableObject (ClassNameSO)，一个用于数据承载类 (ClassNameData)
        // 这种分离便于在 SO 中保留原始 JSON 文本并把解析后的结构放到 data 字段中
        string className = ToPascalCase(title) + "SO";
        string dataClassName = ToPascalCase(title) + "Data";

        // parse top-level properties block
        // 这里寻找 JSON 顶层的 "properties" 块作为对象字段定义入口；注意该方法为简单字符串解析，非完整 JSON 解析器
        string propsBlock = ExtractTopLevelPropertiesBlock(raw);
        if (string.IsNullOrEmpty(propsBlock))
        {
            Debug.LogWarning($"无法找到 properties 块: {schemaPath}");
            return false;
        }

        var nestedClasses = new Dictionary<string, List<string>>(); // className -> list of field declarations

        // recursively build the main data class
        BuildClassFromProperties(dataClassName, propsBlock, nestedClasses);

        // build the final file content
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("using System;");
        sb.AppendLine("using UnityEngine;");
        sb.AppendLine();
        sb.AppendLine($"[CreateAssetMenu(fileName = \"{className}\", menuName = \"Game/{className}\", order = 300)]");
        sb.AppendLine($"public class {className} : ScriptableObject");
        sb.AppendLine("{");
        sb.AppendLine("    [TextArea(6,12)]");
        sb.AppendLine("    public string rawJson;");
        sb.AppendLine();
        sb.AppendLine($"    public {dataClassName} data;");
        sb.AppendLine();

        // emit nested classes (including data class last)
        foreach (var kv in nestedClasses)
        {
            string nclass = kv.Key;
            var fields = kv.Value;
            sb.AppendLine("    [Serializable]");
            sb.AppendLine("    public class " + nclass);
            sb.AppendLine("    {");
            if (fields.Count == 0)
            {
                sb.AppendLine("        // (no fields)");
            }
            else
            {
                foreach (var f in fields)
                {
                    sb.AppendLine("        " + f);
                }
            }
            sb.AppendLine("    }");
            sb.AppendLine();
        }

        sb.AppendLine("}");

        // write file
        string outPath = Path.Combine(outputFolder, className + ".cs");
        File.WriteAllText(outPath, sb.ToString());
        Debug.Log($"已生成 {outPath}");
        return true;
    }

    void BuildClassFromProperties(string className, string propsBlock, Dictionary<string, List<string>> nestedClasses)
    {
        // 已生成则直接返回，防止递归重复
        if (nestedClasses.ContainsKey(className)) return; // already built
        var fields = new List<string>();

        // find each property name and its object body
        // 使用正则寻找 "name": { ... } 形式的属性定义块；此处基于约定 schema 的写法，解析并非万无一失
        var matches = Regex.Matches(propsBlock, "\"(?<name>[a-zA-Z0-9_]+)\"\s*:\s*\\{", RegexOptions.Singleline);
        foreach (Match m in matches)
        {
            string propName = m.Groups["name"].Value;
            int start = m.Index + m.Length - 1;
            int end = FindMatchingBrace(propsBlock, start);
            if (end < 0) continue;
            string body = propsBlock.Substring(start + 1, end - start - 1);

            // determine type
            // 默认 string，随后根据 "type" 字段进行映射
            string fieldType = "string";
            var typeMatch = Regex.Match(body, "\"type\"\s*:\s*(?<t>\"[a-zA-Z0-9_]+\"|\[.*?\])", RegexOptions.Singleline);
            if (typeMatch.Success)
            {
                string t = typeMatch.Groups["t"].Value.Trim();
                if (t.StartsWith("\"")) t = t.Trim('"');

                if (t == "string") fieldType = "string";
                else if (t == "integer") fieldType = "int";
                else if (t == "number") fieldType = "float";
                else if (t == "boolean") fieldType = "bool";
                else if (t == "object")
                {
                    // nested object -> create nested class
                    // 对象类型会递归提取其 properties 并生成嵌套类，字段类型为嵌套类名
                    string nestedClassName = ToPascalCase(propName);
                    // find nested properties
                    string nestedProps = ExtractTopLevelPropertiesBlock(body);
                    if (!string.IsNullOrEmpty(nestedProps))
                    {
                        BuildClassFromProperties(nestedClassName, nestedProps, nestedClasses);
                        fieldType = nestedClassName;
                    }
                    else
                    {
                        // 如果对象没有 properties，则创建空类占位
                        fieldType = nestedClassName;
                        nestedClasses[nestedClassName] = new List<string>();
                    }
                }
                else if (t == "array")
                {
                    // 数组处理：查找 items.type 或 items.properties
                    var itemsMatch = Regex.Match(body, "\"items\"\s*:\s*\\{(?<items>.*?)\}", RegexOptions.Singleline);
                    if (itemsMatch.Success)
                    {
                        string itemsBody = itemsMatch.Groups["items"].Value;
                        var itTypeMatch = Regex.Match(itemsBody, "\"type\"\s*:\s*\"(?<it>[a-zA-Z0-9_]+)\"", RegexOptions.Singleline);
                        if (itTypeMatch.Success)
                        {
                            string it = itTypeMatch.Groups["it"].Value;
                            if (it == "string") fieldType = "string[]";
                            else if (it == "integer") fieldType = "int[]";
                            else if (it == "number") fieldType = "float[]";
                            else if (it == "object")
                            {
                                // 数组元素为对象：创建 item 类并递归生成
                                string itemClass = ToPascalCase(propName) + "Item";
                                string nestedProps = ExtractTopLevelPropertiesBlock(itemsBody);
                                if (!string.IsNullOrEmpty(nestedProps)) BuildClassFromProperties(itemClass, nestedProps, nestedClasses);
                                fieldType = itemClass + "[]";
                            }
                            else fieldType = "string[]";
                        }
                        else
                        {
                            // items 无明确 type，退化为 string[] 以保证生成代码可编译
                            fieldType = "string[]";
                        }
                    }
                    else
                    {
                        // 无 items 定义，使用 string[] 作为兜底类型
                        fieldType = "string[]";
                    }
                }
                else
                {
                    // 未知类型兜底为 string
                    fieldType = "string";
                }
            }
            else
            {
                // fallback detect patternProperties
                // 如果包含 patternProperties（动态键），则生成 KeyValue[] 作为近似表示
                if (body.Contains("patternProperties"))
                {
                    // make array of key/value
                    fieldType = "KeyValue[]";
                    if (!nestedClasses.ContainsKey("KeyValue"))
                    {
                        // KeyValue 的字段类型这里简单示例：key 为 string，value 为 int（可根据 schema 扩展）
                        nestedClasses["KeyValue"] = new List<string>() { "public string key;", "public int value;" };
                    }
                }
                else
                {
                    fieldType = "string";
                }
            }

            string fieldName = ToCamelCase(propName);
            fields.Add($"public {fieldType} {fieldName};");
        }

        // store
        nestedClasses[className] = fields;
    }

    string ExtractJsonStringValue(string raw, string key)
    {
        // 从原始 JSON 文本中用正则寻找指定的 string 字段值（例如 title）
        // 限制：此方法对复杂嵌套或包含转义字符的字符串解析不完美，但对常见 schema 的 title 字段已足够
        var m = Regex.Match(raw, "\"" + key + "\"\s*:\s*\"(?<v>.*?)\"");
        if (m.Success) return m.Groups["v"].Value;
        return null;
    }

    string ExtractTopLevelPropertiesBlock(string raw)
    {
        // 简单字符串搜索：找到第一个 "properties" 出现处并返回它后面的花括号内容
        // 注意：该函数不是严格的 JSON 解析，可能在复杂嵌套或注释等情况下失效
        int idx = raw.IndexOf("\"properties\"");
        if (idx < 0) return null;
        int brace = raw.IndexOf('{', idx);
        if (brace < 0) return null;
        int end = FindMatchingBrace(raw, brace);
        if (end < 0) return null;
        return raw.Substring(brace + 1, end - brace - 1);
    }

    int FindMatchingBrace(string s, int start)
    {
        // 从 start 位置的 '{' 开始，向后遍历并计数匹配的 '}'，返回匹配的 '}' 的索引
        // 该实现忽略字符串/转义等情况（假定 schema 文件格式标准且属性块内不包含未转义的花括号）
        int depth = 0;
        for (int i = start; i < s.Length; i++)
        {
            if (s[i] == '{') depth++;
            else if (s[i] == '}')
            {
                depth--;
                if (depth == 0) return i;
            }
        }
        return -1;
    }

    string ToPascalCase(string s)
    {
        // 将字符串转为 PascalCase，非字母数字字符被视为分隔符
        var parts = Regex.Split(s, "[^a-zA-Z0-9]");
        var sb = new System.Text.StringBuilder();
        foreach (var p in parts)
        {
            if (string.IsNullOrEmpty(p)) continue;
            sb.Append(char.ToUpper(p[0]) + p.Substring(1));
        }
        return sb.ToString();
    }

    string ToCamelCase(string s)
    {
        // 基于 PascalCase 生成 camelCase（首字母小写）
        var p = ToPascalCase(s);
        if (string.IsNullOrEmpty(p)) return s;
        return char.ToLower(p[0]) + p.Substring(1);
    }
}

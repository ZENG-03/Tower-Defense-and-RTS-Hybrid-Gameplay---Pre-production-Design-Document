// 关卡编辑器闭环：按 schema 的导入/导出、校验与预览、错误定位
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Schema;

public class LevelSchemaValidatorWindow : EditorWindow
{
    private string jsonPath = "";
    private string schemaPath = "";
    private string lastJson = "";
    private Vector2 errorScroll;
    private List<string> errors = new List<string>();
    private List<string> warnings = new List<string>();

    private const string DefaultSchemaFolder = "02-技术实现文档";

    [MenuItem("Tools/Level Editor/Schema Validator")]
    public static void Open()
    {
        GetWindow<LevelSchemaValidatorWindow>("Level Schema Validator");
    }

    void OnGUI()
    {
        GUILayout.Label("关卡Schema校验与导入/导出", EditorStyles.boldLabel);

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("选择JSON文件", GUILayout.Width(120)))
        {
            var p = EditorUtility.OpenFilePanel("Select Level JSON", Application.dataPath, "json");
            if (!string.IsNullOrEmpty(p)) jsonPath = p;
        }
        jsonPath = EditorGUILayout.TextField("", jsonPath);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("选择Schema文件", GUILayout.Width(120)))
        {
            var start = Path.GetFullPath(Path.Combine(Application.dataPath, "..", DefaultSchemaFolder));
            var p = EditorUtility.OpenFilePanel("Select Schema JSON", start, "json");
            if (!string.IsNullOrEmpty(p)) schemaPath = p;
        }
        schemaPath = EditorGUILayout.TextField("", schemaPath);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("校验JSON"))
        {
            ValidateJson();
        }
        if (GUILayout.Button("导入到编辑器预览"))
        {
            ImportToEditor();
        }
        if (GUILayout.Button("从编辑器导出并校验"))
        {
            ExportFromEditorAndValidate();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        GUILayout.Label("校验结果", EditorStyles.boldLabel);
        errorScroll = EditorGUILayout.BeginScrollView(errorScroll, GUILayout.MinHeight(150));
        if (errors.Count == 0 && warnings.Count == 0 && !string.IsNullOrEmpty(lastJson))
        {
            EditorGUILayout.HelpBox("✓ 通过校验", MessageType.Info);
        }
        else
        {
            foreach (var w in warnings)
            {
                DrawErrorItem(w, MessageType.Warning);
            }
            foreach (var e in errors)
            {
                DrawErrorItem(e, MessageType.Error);
            }
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        if (GUILayout.Button("尝试定位所选错误 (tiles[x,y])"))
        {
            TryLocateSelectedError();
        }
    }

    private void DrawErrorItem(string text, MessageType type)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.HelpBox(text, type);
        if (GUILayout.Button("定位", GUILayout.Width(60)))
        {
            LocateError(text);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void ValidateJson()
    {
        errors.Clear();
        warnings.Clear();
        lastJson = "";

        if (!File.Exists(jsonPath)) { EditorUtility.DisplayDialog("错误", "未选择或找不到 JSON 文件", "OK"); return; }
        string json = File.ReadAllText(jsonPath);
        lastJson = json;

        // 解析基础正确性
        JObject obj;
        try
        {
            obj = JObject.Parse(json);
        }
        catch (System.Exception ex)
        {
            errors.Add("JSON解析失败: " + ex.Message);
            return;
        }

        // Schema 严格校验（可选）
        if (!string.IsNullOrEmpty(schemaPath) && File.Exists(schemaPath))
        {
            try
            {
                var schemaText = File.ReadAllText(schemaPath);
                var schema = JSchema.Parse(schemaText);
                IList<string> validationErrors;
                bool valid = obj.IsValid(schema, out validationErrors);
                if (!valid)
                {
                    foreach (var e in validationErrors) errors.Add(e);
                }
            }
            catch (System.Exception ex)
            {
                errors.Add("Schema校验异常: " + ex.Message);
            }
        }
        else
        {
            warnings.Add("未提供Schema，跳过严格校验");
        }
    }

    private void ImportToEditor()
    {
        if (string.IsNullOrEmpty(lastJson))
        {
            if (!File.Exists(jsonPath)) { EditorUtility.DisplayDialog("错误", "请先选择 JSON 文件并校验", "OK"); return; }
            lastJson = File.ReadAllText(jsonPath);
        }
        var editor = Object.FindObjectOfType<LevelEditor.LevelEditorCore>();
        if (editor == null)
        {
            EditorUtility.DisplayDialog("提示", "场景中未找到 LevelEditorCore，无法预览导入。", "OK");
            return;
        }
        editor.ImportJsonToCurrentLevel(lastJson);
        EditorGUIUtility.PingObject(editor.gameObject);
        SceneView.lastActiveSceneView?.Focus();
    }

    private void ExportFromEditorAndValidate()
    {
        var editor = Object.FindObjectOfType<LevelEditor.LevelEditorCore>();
        if (editor == null)
        {
            EditorUtility.DisplayDialog("提示", "场景中未找到 LevelEditorCore，无法导出。", "OK");
            return;
        }
        string temp = Path.Combine(Application.dataPath, "../Temp_LevelExport.json");
        editor.ExportLevelToJsonFile(temp);
        jsonPath = Path.GetFullPath(temp);
        ValidateJson();
    }

    private void TryLocateSelectedError()
    {
        // 无法获取 Editor 内选择的具体文本，这里提供一个对最近错误逐条尝试的定位示例
        if (errors.Count == 0) return;
        LocateError(errors[0]);
    }

    private void LocateError(string errorText)
    {
        // 简单解析 tiles[<index>] 或 tiles[<x>].y 等提示，尝试在编辑器中高亮（此处以日志与聚焦为主）
        // 更精确的网格高亮可以在 LevelEditorCore 中扩展一个 HighlightTile(x,y) API 再调用。
        var editor = Object.FindObjectOfType<LevelEditor.LevelEditorCore>();
        if (editor == null)
        {
            EditorUtility.DisplayDialog("提示", "场景中未找到 LevelEditorCore，无法定位。", "OK");
            return;
        }
        EditorGUIUtility.PingObject(editor.gameObject);
        SceneView.lastActiveSceneView?.Focus();
        Debug.LogWarning("尝试定位错误: " + errorText);
    }
}
#endif



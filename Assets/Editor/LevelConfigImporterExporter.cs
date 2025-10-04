// 文件: Assets/Editor/LevelConfigImporterExporter.cs
// 说明: 编辑器工具，提供 LevelConfig 的导入/导出（JSON <-> ScriptableObject）功能，便于在编辑器和外部工具之间交换关卡数据。
// 注意: 操作可能覆盖现有资源，运行前请备份或使用版本控制。

using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;

public class LevelConfigImporterExporter : EditorWindow
{
    private const string JsonExtension = ".json";
    private const string ScriptableObjectExtension = ".asset";
    private const string MenuItemPath = "Tools/Level Config Importer Exporter";
    private const string DefaultFileName = "NewLevelConfig";

    private LevelConfig selectedConfig;
    private string jsonFilePath;
    private string scriptableObjectFilePath;

    [MenuItem(MenuItemPath)]
    public static void ShowWindow()
    {
        GetWindow<LevelConfigImporterExporter>("Level Config Importer Exporter");
    }

    private void OnGUI()
    {
        GUILayout.Label("Level Config Importer Exporter", EditorStyles.boldLabel);

        selectedConfig = (LevelConfig)EditorGUILayout.ObjectField("Level Config", selectedConfig, typeof(LevelConfig), false);

        if (selectedConfig != null)
        {
            jsonFilePath = EditorGUILayout.TextField("JSON File Path", jsonFilePath);
            scriptableObjectFilePath = EditorGUILayout.TextField("ScriptableObject File Path", scriptableObjectFilePath);

            if (GUILayout.Button("Export to JSON"))
            {
                ExportToJson();
            }

            if (GUILayout.Button("Import from JSON"))
            {
                ImportFromJson();
            }

            if (GUILayout.Button("Create ScriptableObject"))
            {
                CreateScriptableObject();
            }
        }
    }

    private void ExportToJson()
    {
        if (selectedConfig == null)
        {
            Debug.LogError("No LevelConfig selected for export.");
            return;
        }

        string path = EditorUtility.SaveFilePanel("Export LevelConfig to JSON", "", selectedConfig.name + JsonExtension, JsonExtension);
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = JsonUtility.ToJson(selectedConfig, true);
            File.WriteAllText(path, json);
            AssetDatabase.Refresh();

            Debug.Log($"Exported LevelConfig to JSON: {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error exporting LevelConfig to JSON: {ex.Message}");
        }
    }

    private void ImportFromJson()
    {
        if (selectedConfig == null)
        {
            Debug.LogError("No LevelConfig selected for import.");
            return;
        }

        string path = EditorUtility.OpenFilePanel("Import LevelConfig from JSON", "", JsonExtension);
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = File.ReadAllText(path);
            JsonUtility.FromJsonOverwrite(json, selectedConfig);
            EditorUtility.SetDirty(selectedConfig);
            AssetDatabase.SaveAssets();

            Debug.Log($"Imported LevelConfig from JSON: {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error importing LevelConfig from JSON: {ex.Message}");
        }
    }

    private void CreateScriptableObject()
    {
        string path = EditorUtility.SaveFilePanel("Create LevelConfig ScriptableObject", "Assets/", DefaultFileName + ScriptableObjectExtension, ScriptableObjectExtension);
        if (string.IsNullOrEmpty(path)) return;

        path = FileUtil.GetProjectRelativePath(path);

        try
        {
            LevelConfig config = ScriptableObject.CreateInstance<LevelConfig>();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Created new LevelConfig ScriptableObject: {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error creating LevelConfig ScriptableObject: {ex.Message}");
        }
    }
}

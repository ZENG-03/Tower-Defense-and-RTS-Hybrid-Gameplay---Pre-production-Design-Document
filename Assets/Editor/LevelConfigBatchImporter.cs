// 文件: Assets/Editor/LevelConfigBatchImporter.cs
// 说明: 编辑器批量导入工具，用于将多个 LevelConfig JSON 批量导入为 ScriptableObject 资源。
// 注意: 批量操作可能会覆盖现有资源，建议在版本控制下运行或先备份数据。

using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;

public class LevelConfigBatchImporter : EditorWindow
{
    private string jsonFolderPath = "Assets/LevelConfigs";
    private string scriptableObjectFolderPath = "Assets/ScriptableObjects/LevelConfigs";
    private Vector2 scrollPos;
    private List<string> jsonFiles = new List<string>();
    private bool isProcessing = false;

    [MenuItem("Tools/Level Config Batch Importer")]
    public static void ShowWindow()
    {
        GetWindow<LevelConfigBatchImporter>("Level Config Batch Importer");
    }

    private void OnEnable()
    {
        LoadJsonFiles();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("批量导入 LevelConfig JSON", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        jsonFolderPath = EditorGUILayout.TextField("JSON 文件夹路径", jsonFolderPath);
        scriptableObjectFolderPath = EditorGUILayout.TextField("ScriptableObject 文件夹路径", scriptableObjectFolderPath);

        if (GUILayout.Button("选择 JSON 文件夹"))
        {
            jsonFolderPath = EditorUtility.OpenFolderPanel("选择 JSON 文件夹", jsonFolderPath, "");
            LoadJsonFiles();
        }

        if (GUILayout.Button("选择 ScriptableObject 文件夹"))
        {
            scriptableObjectFolderPath = EditorUtility.OpenFolderPanel("选择 ScriptableObject 文件夹", scriptableObjectFolderPath, "");
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("待导入的 JSON 文件", EditorStyles.label);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(200));
        foreach (var file in jsonFiles)
        {
            EditorGUILayout.LabelField(Path.GetFileName(file));
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        if (isProcessing)
        {
            EditorGUILayout.LabelField("正在处理，请稍候...", EditorStyles.boldLabel);
        }
        else
        {
            if (GUILayout.Button("开始导入"))
            {
                if (EditorUtility.DisplayDialog("确认导入", "即将导入所有 JSON 文件为 ScriptableObject，是否继续？", "继续", "取消"))
                {
                    isProcessing = true;
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        ProcessJsonFiles();
                        isProcessing = false;
                    });
                }
            }
        }
    }

    private void LoadJsonFiles()
    {
        jsonFiles.Clear();
        if (Directory.Exists(jsonFolderPath))
        {
            jsonFiles = Directory.GetFiles(jsonFolderPath, "*.json", SearchOption.TopDirectoryOnly).ToList();
        }
        else
        {
            Debug.LogWarning("JSON 文件夹路径不存在: " + jsonFolderPath);
        }
    }

    private void ProcessJsonFiles()
    {
        foreach (var file in jsonFiles)
        {
            ImportJsonFile(file);
        }
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("导入完成", "所有 JSON 文件已成功导入为 ScriptableObject！", "确定");
    }

    private void ImportJsonFile(string filePath)
    {
        try
        {
            string jsonContent = File.ReadAllText(filePath);
            LevelConfig config = JsonUtility.FromJson<LevelConfig>(jsonContent);

            string fileName = Path.GetFileNameWithoutExtension(filePath);
            string assetPath = Path.Combine(scriptableObjectFolderPath, fileName + ".asset");

            AssetDatabase.CreateAsset(config, assetPath);
            Debug.Log("导入成功: " + assetPath);
        }
        catch (Exception ex)
        {
            Debug.LogError("导入失败: " + filePath + " - " + ex.Message);
        }
    }
}

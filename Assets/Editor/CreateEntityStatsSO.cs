#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using TD_RTS.Core;
using UnityEditor.SceneManagement;

public static class CreateEntityStatsSO
{
    [MenuItem("Assets/Create/TD_RTS/EntityStats (example)")]
    public static void CreateExample()
    {
        // 创建一个示例的 EntityStatsSO，用于快速生成示例数据并在 Project 窗口选中
        var asset = ScriptableObject.CreateInstance<EntityStatsSO>();
        asset.id = "example_infantry";
        asset.displayNameKey = "example_infantry_name";
        asset.costGold = 10;
        asset.costTech = 0;
        asset.buildTime = 3f;
        asset.maxHealth = 50;

        string path = "Assets/EntityStats_example.asset";
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;
        Debug.Log($"Created EntityStatsSO at {path}");
    }

    [MenuItem("Assets/Create/TD_RTS/EntityStats From Selected Prefab", true)]
    private static bool ValidateCreateFromSelected()
    {
        // Enable menu item only when a prefab GameObject is selected in Project window
        var obj = Selection.activeObject as GameObject;
        return obj != null;
    }

    [MenuItem("Assets/Create/TD_RTS/EntityStats From Selected Prefab")]
    public static void CreateFromSelectedPrefab()
    {
        // 从选中的预制体生成对应的 EntityStatsSO（自动填充部分字段，供设计快速导入）
        var go = Selection.activeObject as GameObject;
        if (go == null)
        {
            EditorUtility.DisplayDialog("Create EntityStatsSO", "Please select a prefab (GameObject) in the Project window.", "OK");
            return;
        }

        var asset = ScriptableObject.CreateInstance<EntityStatsSO>();
        // 使用 prefab 名称生成 id/displayNameKey，并将 prefab 引用保存在 SO 中
        asset.id = go.name.ToLower() + "_stats";
        asset.displayNameKey = go.name;
        asset.prefab = go;
        asset.costGold = 50;
        asset.costTech = 0;
        asset.buildTime = 5f;
        asset.maxHealth = 100;

        // 将生成的 SO 放在与 prefab 相同的目录下，便于管理
        string folder = "Assets";
        var path = AssetDatabase.GetAssetPath(go);
        if (!string.IsNullOrEmpty(path))
        {
            var dir = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) folder = dir;
        }

        string assetPath = AssetDatabase.GenerateUniqueAssetPath(System.IO.Path.Combine(folder, go.name + "_EntityStats.asset"));
        AssetDatabase.CreateAsset(asset, assetPath);
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = asset;
        Debug.Log($"Created EntityStatsSO for prefab {go.name} at {assetPath}");
    }
}
#endif

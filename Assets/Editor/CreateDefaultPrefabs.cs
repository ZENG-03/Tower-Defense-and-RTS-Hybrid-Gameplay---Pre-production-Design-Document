using UnityEditor;
using UnityEngine;

public static class CreateDefaultPrefabs
{
    [MenuItem("Tools/Prefabs/Create Default Prefabs (Placeholder)")]
    public static void CreatePlaceholders()
    {
        Debug.Log("[CreateDefaultPrefabs] Placeholder: create default prefabs here.");
       // 示例：创建一个空的游戏对象并将其作为预制体保存到Assets/Prefabs目录下（开发者应根据实际情况进行调整）
        var go = new GameObject("Placeholder_Prefab");
        string folder = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }
        var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Placeholder_Prefab.prefab");
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        Debug.Log($"[CreateDefaultPrefabs] Created placeholder prefab at {path}");
    }
}

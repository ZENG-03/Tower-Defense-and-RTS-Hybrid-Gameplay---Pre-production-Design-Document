#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CreateDefaultCombatConfig
{
    [MenuItem("Tools/Combat System/Create Default CombatSystemConfig (Resources)")]
    public static void Create()
    {
        string path = "Assets/Resources";
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string assetPath = path + "/DefaultCombatSystemConfig.asset";
        var existing = AssetDatabase.LoadAssetAtPath<CombatSystemConfig>(assetPath);
        if (existing != null)
        {
            Debug.Log("Default CombatSystemConfig already exists at: " + assetPath);
            Selection.activeObject = existing;
            return;
        }

        var config = ScriptableObject.CreateInstance<CombatSystemConfig>();
        config.ResetToDefaults();
        AssetDatabase.CreateAsset(config, assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = config;
        Debug.Log("Created Default CombatSystemConfig at: " + assetPath);
    }
}
#endif

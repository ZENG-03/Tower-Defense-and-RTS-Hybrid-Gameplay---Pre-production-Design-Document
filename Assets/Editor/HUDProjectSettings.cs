#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 项目层级的 HUD 设置（可纳入版本控制），包含贴图缓存上限等可被团队共享的配置。
/// 资产路径：Assets/Editor/HUDProjectSettings.asset
/// </summary>
public class HUDProjectSettings : ScriptableObject
{
    public int spriteCacheLimit = 32;
    public int spritePpu = 100;

    // 工具：创建或加载设置资产
    public const string assetPath = "Assets/Editor/HUDProjectSettings.asset";

    public static HUDProjectSettings LoadOrCreate()
    {
        var s = AssetDatabase.LoadAssetAtPath<HUDProjectSettings>(assetPath);
        if (s == null)
        {
            s = ScriptableObject.CreateInstance<HUDProjectSettings>();
            if (!AssetDatabase.IsValidFolder("Assets/Editor")) AssetDatabase.CreateFolder("Assets", "Editor");
            AssetDatabase.CreateAsset(s, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("HUDProjectSettings created at " + assetPath);
        }
        return s;
    }

    [MenuItem("Tools/HUD/Create Project Settings Asset")]
    public static void CreateSettingsMenu()
    {
        LoadOrCreate();
        EditorUtility.DisplayDialog("HUD Settings", "HUDProjectSettings asset created/loaded at " + assetPath, "OK");
    }
}
#endif


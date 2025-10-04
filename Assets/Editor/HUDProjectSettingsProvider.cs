#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// 将 HUDProjectSettings 暴露到 Project Settings（Edit -> Project Settings -> HUD Settings）
// 使团队可在统一位置管理 spriteCacheLimit / spritePpu 并纳入版本控制的 ScriptableObject。
class HUDProjectSettingsProvider : SettingsProvider
{
    const string k_Path = "Project/HUD Settings";
    HUDProjectSettings settings;

    public HUDProjectSettingsProvider(string path, SettingsScope scope = SettingsScope.Project) : base(path, scope) { }

    public override void OnGUI(string searchContext)
    {
        if (settings == null) settings = HUDProjectSettings.LoadOrCreate();

        EditorGUILayout.LabelField("HUD 项目设置", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUI.BeginChangeCheck();
        settings.spriteCacheLimit = EditorGUILayout.IntField("贴图缓存上限", settings.spriteCacheLimit);
        settings.spritePpu = EditorGUILayout.IntField("Sprite Pixels Per Unit", settings.spritePpu);
        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("打开 HUD 预设设置 窗口"))
        {
            HUDPrefabSettingsWindow.ShowWindow();
        }
    }

    [SettingsProvider]
    public static SettingsProvider CreateHUDSettingsProvider()
    {
        var provider = new HUDProjectSettingsProvider(k_Path, SettingsScope.Project);
        return provider;
    }
}
#endif


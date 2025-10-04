#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

// 编辑器工具：创建默认的 TransportInterceptConfig 模板 asset（位于 Assets/Resources）
public static class CreateDefaultAssets
{
    [MenuItem("Tools/Create Default Transport Assets")]
    public static void CreateDefaults()
    {
        string resourcesFolder = "Assets/Resources";
        if (!AssetDatabase.IsValidFolder(resourcesFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string path = resourcesFolder + "/DefaultTransportInterceptConfig.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TransportInterceptConfig>(path);
        if (existing != null)
        {
            Debug.Log("Default TransportInterceptConfig already exists at " + path);
            Selection.activeObject = existing;
            return;
        }

        var config = ScriptableObject.CreateInstance<TransportInterceptConfig>();
        // set a conservative default curve: low probability until high risk
        config.probabilityCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.6f, 0.05f), new Keyframe(0.9f, 0.5f), new Keyframe(1f, 1f));
        config.multiplier = 1f;

        AssetDatabase.CreateAsset(config, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Created DefaultTransportInterceptConfig at " + path);
        Selection.activeObject = config;
    }
}
#endif

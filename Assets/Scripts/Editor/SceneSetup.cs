using UnityEngine;
using UnityEditor;

public static class SceneSetup
{
    [MenuItem("Tools/Combat System/Setup Scene with CombatDetectionSystem")]
    public static void SetupScene()
    {
        // 查找现有系统
        var existing = Object.FindObjectOfType<CombatDetectionSystem>();
        if (existing != null)
        {
            Selection.activeObject = existing.gameObject;
            EditorUtility.DisplayDialog("Combat System", "CombatDetectionSystem already exists in the scene and has been selected.", "OK");
            return;
        }

        // 创建GameObject
        var go = new GameObject("CombatDetectionSystem");
        var system = go.AddComponent<CombatDetectionSystem>();

        // 尝试从Resources加载默认配置
        var config = Resources.Load<CombatSystemConfig>("DefaultCombatSystemConfig");
        if (config != null)
        {
            // 将配置应用到系统
            system.gridCellSize = config.gridCellSize;
            system.maxDetectionPerFrame = config.maxDetectionPerFrame;
            system.detectionUpdateInterval = config.detectionUpdateInterval;
            system.useSmartCaching = config.useSmartCaching;
            system.cacheValidDuration = config.cacheValidDuration;
            system.unitLayerMask = config.unitLayerMask;
            system.obstacleLayerMask = config.obstacleLayerMask;

            Selection.activeObject = go;
            EditorUtility.DisplayDialog("Combat System", "Created CombatDetectionSystem and applied DefaultCombatSystemConfig.", "OK");
        }
        else
        {
            // 提示创建默认配置
            bool create = EditorUtility.DisplayDialog("Combat System", "DefaultCombatSystemConfig not found in Resources. Create it now?", "Create", "Cancel");
            if (create)
            {
                // 调用创建菜单项
                CreateDefaultCombatConfig.Create();
                var createdConfig = Resources.Load<CombatSystemConfig>("DefaultCombatSystemConfig");
                if (createdConfig != null)
                {
                    system.gridCellSize = createdConfig.gridCellSize;
                    system.maxDetectionPerFrame = createdConfig.maxDetectionPerFrame;
                    system.detectionUpdateInterval = createdConfig.detectionUpdateInterval;
                    system.useSmartCaching = createdConfig.useSmartCaching;
                    system.cacheValidDuration = createdConfig.cacheValidDuration;
                    system.unitLayerMask = createdConfig.unitLayerMask;
                    system.obstacleLayerMask = createdConfig.obstacleLayerMask;
                    Selection.activeObject = go;
                    EditorUtility.DisplayDialog("Combat System", "Created config and applied to CombatDetectionSystem.", "OK");
                }
                else
                {
                    EditorUtility.DisplayDialog("Combat System", "Failed to create DefaultCombatSystemConfig. Please create it manually via Tools > Combat System > Create Default CombatSystemConfig (Resources).", "OK");
                }
            }
            else
            {
                Selection.activeObject = go;
                EditorUtility.DisplayDialog("Combat System", "Created CombatDetectionSystem. Please assign a CombatSystemConfig asset in the inspector.", "OK");
            }
        }
    }
}

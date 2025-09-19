using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 战斗系统场景校验工具，帮助检查场景配置是否正确
/// </summary>
public class CombatSystemValidator : EditorWindow
{
    private CombatSystemConfig config;
    private Vector2 scrollPosition;
    private bool showDetails = false;

    private List<ValidationResult> validationResults = new List<ValidationResult>();

    private struct ValidationResult
    {
        public string category;
        public string message;
        public ValidationType type;
        public GameObject relatedObject;
    }

    private enum ValidationType
    {
        Info,
        Warning,
        Error
    }

    [MenuItem("Tools/Combat System/Scene Validator")]
    public static void ShowWindow()
    {
        GetWindow<CombatSystemValidator>("Combat System Validator");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Combat System Scene Validator", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // 配置选择
        EditorGUILayout.LabelField("Configuration", EditorStyles.boldLabel);
        config = (CombatSystemConfig)EditorGUILayout.ObjectField("Combat Config", config, typeof(CombatSystemConfig), false);

        if (config == null)
        {
            EditorGUILayout.HelpBox("Please assign a CombatSystemConfig asset to validate the scene.", MessageType.Warning);
            if (GUILayout.Button("Create Default Config"))
            {
                CreateDefaultConfig();
            }
            return;
        }

        EditorGUILayout.Space();

        // 验证按钮
        if (GUILayout.Button("Validate Scene", GUILayout.Height(30)))
        {
            ValidateScene();
        }

        EditorGUILayout.Space();

        // 显示验证结果
        if (validationResults.Count > 0)
        {
            EditorGUILayout.LabelField("Validation Results", EditorStyles.boldLabel);

            showDetails = EditorGUILayout.Foldout(showDetails, $"Details ({validationResults.Count} items)");

            if (showDetails)
            {
                scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(300));

                foreach (var result in validationResults)
                {
                    DrawValidationResult(result);
                }

                EditorGUILayout.EndScrollView();
            }
        }

        EditorGUILayout.Space();

        // 快速修复按钮
        EditorGUILayout.LabelField("Quick Fixes", EditorStyles.boldLabel);

        if (GUILayout.Button("Setup Combat Detection System"))
        {
            SetupCombatDetectionSystem();
        }

        if (GUILayout.Button("Setup Layer Masks"))
        {
            SetupLayerMasks();
        }

        if (GUILayout.Button("Validate All Units"))
        {
            ValidateAllUnits();
        }
    }

    private void ValidateScene()
    {
        validationResults.Clear();

        ValidateCombatDetectionSystem();
        ValidateUnits();
        ValidateLayerSetup();
        ValidatePhysicsSettings();
        ValidatePerformanceSettings();

        Debug.Log($"Scene validation completed. Found {GetErrorCount()} errors, {GetWarningCount()} warnings.");
    }

    private void ValidateCombatDetectionSystem()
    {
        var combatSystem = FindObjectOfType<CombatDetectionSystem>();

        if (combatSystem == null)
        {
            AddResult("Combat System", "CombatDetectionSystem not found in scene. Combat detection will not work.",
                     ValidationType.Error, null);
            return;
        }

        AddResult("Combat System", "CombatDetectionSystem found and active.",
                 ValidationType.Info, combatSystem.gameObject);

        // 检查配置
        if (combatSystem.gridCellSize != config.gridCellSize)
        {
            AddResult("Combat System", $"Grid cell size mismatch. System: {combatSystem.gridCellSize}, Config: {config.gridCellSize}",
                     ValidationType.Warning, combatSystem.gameObject);
        }

        if (combatSystem.unitLayerMask == 0)
        {
            AddResult("Combat System", "Unit layer mask is not set. Unit detection will not work.",
                     ValidationType.Error, combatSystem.gameObject);
        }
    }

    private void ValidateUnits()
    {
        var units = FindObjectsOfType<Unit>();

        if (units.Length == 0)
        {
            AddResult("Units", "No units found in scene.", ValidationType.Warning, null);
            return;
        }

        AddResult("Units", $"Found {units.Length} units in scene.", ValidationType.Info, null);

        int unitsWithoutHealth = 0;
        int unitsWithoutCollider = 0;
        int unitsWithWrongLayer = 0;

        foreach (var unit in units)
        {
            // 检查HealthComponent
            if (unit.GetComponent<HealthComponent>() == null)
            {
                unitsWithoutHealth++;
            }

            // 检查Collider
            if (unit.GetComponent<Collider>() == null)
            {
                unitsWithoutCollider++;
                AddResult("Units", $"Unit {unit.name} has no Collider component.",
                         ValidationType.Error, unit.gameObject);
            }

            // 检查Layer
            if (!IsInLayerMask(unit.gameObject.layer, config.unitLayerMask))
            {
                unitsWithWrongLayer++;
            }
        }

        if (unitsWithoutHealth > 0)
        {
            AddResult("Units", $"{unitsWithoutHealth} units missing HealthComponent.",
                     ValidationType.Warning, null);
        }

        if (unitsWithWrongLayer > 0)
        {
            AddResult("Units", $"{unitsWithWrongLayer} units not on unit layer mask.",
                     ValidationType.Warning, null);
        }
    }

    private void ValidateLayerSetup()
    {
        // 检查物理层设置
        if (config.unitLayerMask == 0)
        {
            AddResult("Layers", "Unit layer mask is empty.", ValidationType.Error, null);
        }

        if (config.obstacleLayerMask == 0)
        {
            AddResult("Layers", "Obstacle layer mask is empty.", ValidationType.Warning, null);
        }

        // 检查层冲突
        if ((config.unitLayerMask & config.obstacleLayerMask) != 0)
        {
            AddResult("Layers", "Unit and obstacle layer masks overlap. This may cause issues.",
                     ValidationType.Warning, null);
        }
    }

    private void ValidatePhysicsSettings()
    {
        // 检查物理设置
        var physics = Physics.defaultMaxDepenetrationVelocity;
        if (physics < 1f)
        {
            AddResult("Physics", "Physics depenetration velocity is very low. May cause performance issues.",
                     ValidationType.Warning, null);
        }
    }

    private void ValidatePerformanceSettings()
    {
        var units = FindObjectsOfType<Unit>();

        if (units.Length > 100 && config.maxDetectionPerFrame < 20)
        {
            AddResult("Performance", $"Scene has {units.Length} units but max detection per frame is only {config.maxDetectionPerFrame}. Consider increasing.",
                     ValidationType.Warning, null);
        }

        if (config.detectionUpdateInterval > 0.2f)
        {
            AddResult("Performance", "Detection update interval is high. May cause delayed responses.",
                     ValidationType.Warning, null);
        }
    }

    private void DrawValidationResult(ValidationResult result)
    {
        Color originalColor = GUI.color;

        switch (result.type)
        {
            case ValidationType.Error:
                GUI.color = Color.red;
                break;
            case ValidationType.Warning:
                GUI.color = Color.yellow;
                break;
            case ValidationType.Info:
                GUI.color = Color.green;
                break;
        }

        EditorGUILayout.BeginHorizontal("box");

        EditorGUILayout.LabelField($"[{result.category}]", GUILayout.Width(100));
        EditorGUILayout.LabelField(result.message);

        if (result.relatedObject != null)
        {
            if (GUILayout.Button("Select", GUILayout.Width(60)))
            {
                Selection.activeObject = result.relatedObject;
            }
        }

        EditorGUILayout.EndHorizontal();

        GUI.color = originalColor;
    }

    private void AddResult(string category, string message, ValidationType type, GameObject relatedObject)
    {
        validationResults.Add(new ValidationResult
        {
            category = category,
            message = message,
            type = type,
            relatedObject = relatedObject
        });
    }

    private int GetErrorCount()
    {
        int count = 0;
        foreach (var result in validationResults)
        {
            if (result.type == ValidationType.Error) count++;
        }
        return count;
    }

    private int GetWarningCount()
    {
        int count = 0;
        foreach (var result in validationResults)
        {
            if (result.type == ValidationType.Warning) count++;
        }
        return count;
    }

    private bool IsInLayerMask(int layer, LayerMask layerMask)
    {
        return (layerMask & (1 << layer)) != 0;
    }

    private void CreateDefaultConfig()
    {
        var configAsset = ScriptableObject.CreateInstance<CombatSystemConfig>();
        configAsset.ResetToDefaults();

        AssetDatabase.CreateAsset(configAsset, "Assets/DefaultCombatSystemConfig.asset");
        AssetDatabase.SaveAssets();

        config = configAsset;

        Debug.Log("Created default CombatSystemConfig at Assets/DefaultCombatSystemConfig.asset");
    }

    private void SetupCombatDetectionSystem()
    {
        var existing = FindObjectOfType<CombatDetectionSystem>();
        if (existing != null)
        {
            Debug.Log("CombatDetectionSystem already exists in scene.");
            return;
        }

        var go = new GameObject("CombatDetectionSystem");
        var system = go.AddComponent<CombatDetectionSystem>();

        // 应用配置
        system.gridCellSize = config.gridCellSize;
        system.maxDetectionPerFrame = config.maxDetectionPerFrame;
        system.detectionUpdateInterval = config.detectionUpdateInterval;
        system.unitLayerMask = config.unitLayerMask;
        system.obstacleLayerMask = config.obstacleLayerMask;

        Debug.Log("Created CombatDetectionSystem in scene.");
    }

    private void SetupLayerMasks()
    {
        // 创建推荐的层设置
        EditorGUILayout.HelpBox("Recommended layer setup:\n" +
                               "Layer 8: Units\n" +
                               "Layer 9: Obstacles\n" +
                               "Layer 10: Projectiles", MessageType.Info);
    }

    private void ValidateAllUnits()
    {
        var units = FindObjectsOfType<Unit>();
        int fixed = 0;

        foreach (var unit in units)
        {
            bool needsFix = false;

            // 添加缺失的组件
            if (unit.GetComponent<HealthComponent>() == null)
            {
                unit.gameObject.AddComponent<HealthComponent>();
                needsFix = true;
            }

            if (unit.GetComponent<Collider>() == null)
            {
                unit.gameObject.AddComponent<BoxCollider>();
                needsFix = true;
            }

            if (needsFix) fixed++;
        }

        Debug.Log($"Fixed {fixed} units by adding missing components.");
    }
}

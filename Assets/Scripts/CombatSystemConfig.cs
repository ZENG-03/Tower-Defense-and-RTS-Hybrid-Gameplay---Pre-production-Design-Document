using UnityEngine;

/// <summary>
/// 战斗系统配置，使用ScriptableObject便于编辑器调参
/// </summary>
[CreateAssetMenu(fileName = "CombatSystemConfig", menuName = "Game Config/Combat System Config")]
public class CombatSystemConfig : ScriptableObject
{
    [Header("攻击检测配置")]
    public bool enableLineOfSightCheck = true;
    public LayerMask obstacleLayerMask = -1;
    public LayerMask unitLayerMask = -1;
    public float gridCellSize = 1.0f;

    [Header("性能优化配置")]
    [Range(5, 50)]
    public int maxDetectionPerFrame = 15;
    [Range(0.01f, 0.5f)]
    public float detectionUpdateInterval = 0.08f;
    public bool useSmartCaching = true;
    [Range(0.1f, 2f)]
    public float cacheValidDuration = 0.5f;

    [Header("视线检测配置")]
    public AdvancedLineOfSightConfig losConfig = new AdvancedLineOfSightConfig();

    [Header("飞行系统配置")]
    [Range(1.0f, 3.0f)]
    public float flySpeedMultiplierDefault = 1.4f;
    [Range(50f, 500f)]
    public float maxFuelDefault = 120f;
    [Range(0.5f, 3.0f)]
    public float fuelConsumptionDefault = 1.2f;
    [Range(1.0f, 2.0f)]
    public float antiAirVulnerabilityDefault = 1.3f;

    [Header("AI配置")]
    [Range(0.1f, 1.0f)]
    public float antiAirThresholdLow = 0.2f;
    [Range(0.2f, 0.8f)]
    public float antiAirThresholdMedium = 0.45f;
    [Range(0.5f, 1.0f)]
    public float antiAirThresholdHigh = 0.7f;

    [Header("数值平衡")]
    [Range(0.5f, 3.0f)]
    public float damageMultiplier = 1.0f;
    [Range(0.5f, 2.0f)]
    public float rangeMultiplier = 1.0f;
    [Range(0.5f, 2.0f)]
    public float cooldownMultiplier = 1.0f;

    /// <summary>
    /// 验证配置的有效性
    /// </summary>
    public bool ValidateConfig()
    {
        if (gridCellSize <= 0)
        {
            Debug.LogError("Grid cell size must be positive!");
            return false;
        }

        if (maxDetectionPerFrame <= 0)
        {
            Debug.LogError("Max detection per frame must be positive!");
            return false;
        }

        if (detectionUpdateInterval <= 0)
        {
            Debug.LogError("Detection update interval must be positive!");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 重置为默认值
    /// </summary>
    [ContextMenu("Reset to Defaults")]
    public void ResetToDefaults()
    {
        enableLineOfSightCheck = true;
        gridCellSize = 1.0f;
        maxDetectionPerFrame = 15;
        detectionUpdateInterval = 0.08f;
        useSmartCaching = true;
        cacheValidDuration = 0.5f;

        flySpeedMultiplierDefault = 1.4f;
        maxFuelDefault = 120f;
        fuelConsumptionDefault = 1.2f;
        antiAirVulnerabilityDefault = 1.3f;

        antiAirThresholdLow = 0.2f;
        antiAirThresholdMedium = 0.45f;
        antiAirThresholdHigh = 0.7f;

        damageMultiplier = 1.0f;
        rangeMultiplier = 1.0f;
        cooldownMultiplier = 1.0f;
    }

    void OnValidate()
    {
        // 确保阈值的逻辑顺序
        if (antiAirThresholdMedium <= antiAirThresholdLow)
            antiAirThresholdMedium = antiAirThresholdLow + 0.1f;

        if (antiAirThresholdHigh <= antiAirThresholdMedium)
            antiAirThresholdHigh = antiAirThresholdMedium + 0.1f;
    }
}

using UnityEngine;
using Samples;

/// <summary>
/// 配置检查运行器
/// 在Play模式下快速验证配置是否正确加载
/// </summary>
public class RunConfigCheck : MonoBehaviour
{
    [Header("配置检查")]
    public bool runOnStart = true;
    public bool showDetailedInfo = true;
    
    private void Start()
    {
        if (runOnStart)
        {
            RunConfigurationCheck();
        }
    }
    
    /// <summary>
    /// 运行配置检查
    /// </summary>
    [ContextMenu("运行配置检查")]
    public void RunConfigurationCheck()
    {
        Debug.Log("=== 配置检查开始 ===");
        
        // 检查Assault配置
        CheckAssaultConfig();
        
        // 检查难度配置
        CheckDifficultyConfig();
        
        Debug.Log("=== 配置检查完成 ===");
    }
    
    /// <summary>
    /// 检查Assault配置
    /// </summary>
    private void CheckAssaultConfig()
    {
        Debug.Log("--- 检查 AssaultConfig ---");
        
        var assaultConfig = ConfigLoader.LoadAssaultConfig();
        
        Debug.Log($"rallySafeRadius: {assaultConfig.rallySafeRadius}");
        Debug.Log($"bombEvadeSpreadRadius: {assaultConfig.bombEvadeSpreadRadius}");
        Debug.Log($"scoutRecheckInterval: {assaultConfig.scoutRecheckInterval}");
        
        if (showDetailedInfo)
        {
            Debug.Log($"Assault配置加载成功 - 集结点安全半径: {assaultConfig.rallySafeRadius}格");
        }
    }
    
    /// <summary>
    /// 检查难度配置
    /// </summary>
    private void CheckDifficultyConfig()
    {
        Debug.Log("--- 检查 DifficultyConfig ---");
        
        var difficultyConfig = ConfigLoader.LoadDifficultyConfig();
        
        // 检查各难度等级
        CheckDifficultyLevel("Easy", difficultyConfig.Easy);
        CheckDifficultyLevel("Normal", difficultyConfig.Normal);
        CheckDifficultyLevel("Hard", difficultyConfig.Hard);
        CheckDifficultyLevel("Hell", difficultyConfig.Hell);
        
        if (showDetailedInfo)
        {
            Debug.Log($"难度配置加载成功 - 共4个难度等级");
        }
    }
    
    /// <summary>
    /// 检查单个难度等级
    /// </summary>
    private void CheckDifficultyLevel(string levelName, DifficultyLevel level)
    {
        if (level == null)
        {
            Debug.LogWarning($"难度等级 {levelName} 配置为空");
            return;
        }
        
        Debug.Log($"{levelName}:");
        Debug.Log($"  - 初始金币: {level.initialGold}");
        Debug.Log($"  - 初始科技点: {level.initialTechPoints}");
        Debug.Log($"  - 威胁阈值: {level.assaultThreatThreshold}");
        Debug.Log($"  - 冷却范围: {level.assaultCooldownRange[0]}-{level.assaultCooldownRange[1]}秒");
        Debug.Log($"  - 雷达塔数量: {level.radarTowerCount}");
    }
    
    /// <summary>
    /// 验证配置合理性
    /// </summary>
    [ContextMenu("验证配置合理性")]
    public void ValidateConfiguration()
    {
        Debug.Log("=== 配置合理性验证 ===");
        
        var assaultConfig = ConfigLoader.LoadAssaultConfig();
        var difficultyConfig = ConfigLoader.LoadDifficultyConfig();
        
        // 验证Assault配置
        bool assaultValid = true;
        if (assaultConfig.rallySafeRadius <= 0)
        {
            Debug.LogError("rallySafeRadius 必须大于0");
            assaultValid = false;
        }
        if (assaultConfig.bombEvadeSpreadRadius <= 0)
        {
            Debug.LogError("bombEvadeSpreadRadius 必须大于0");
            assaultValid = false;
        }
        if (assaultConfig.scoutRecheckInterval <= 0)
        {
            Debug.LogError("scoutRecheckInterval 必须大于0");
            assaultValid = false;
        }
        
        // 验证难度配置
        bool difficultyValid = true;
        var levels = new[] { difficultyConfig.Easy, difficultyConfig.Normal, difficultyConfig.Hard, difficultyConfig.Hell };
        var levelNames = new[] { "Easy", "Normal", "Hard", "Hell" };
        
        for (int i = 0; i < levels.Length; i++)
        {
            var level = levels[i];
            var name = levelNames[i];
            
            if (level.initialGold < 0)
            {
                Debug.LogError($"{name} 初始金币不能为负数");
                difficultyValid = false;
            }
            
            if (level.assaultThreatThreshold < 0 || level.assaultThreatThreshold > 1)
            {
                Debug.LogError($"{name} 威胁阈值必须在0-1之间");
                difficultyValid = false;
            }
            
            if (level.assaultCooldownRange[0] >= level.assaultCooldownRange[1])
            {
                Debug.LogError($"{name} 冷却范围最小值必须小于最大值");
                difficultyValid = false;
            }
        }
        
        if (assaultValid && difficultyValid)
        {
            Debug.Log("✅ 所有配置验证通过");
        }
        else
        {
            Debug.LogError("❌ 配置验证失败，请检查上述错误");
        }
    }
}
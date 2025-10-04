using System;
using UnityEngine;

namespace Samples
{
    /// <summary>
    /// 配置加载器示例
    /// 用于快速验证配置文件的读取功能
    /// </summary>
    public static class ConfigLoader
    {
        /// <summary>
        /// 加载Assault配置
        /// </summary>
        public static AssaultTuning LoadAssaultConfig()
        {
            try
            {
                var configAsset = Resources.Load<TextAsset>("Configs/AssaultConfig");
                if (configAsset == null)
                {
                    Debug.LogError("[ConfigLoader] 无法找到 AssaultConfig.json 文件");
                    return GetDefaultAssaultConfig();
                }
                
                var config = JsonUtility.FromJson<AssaultTuning>(configAsset.text);
                Debug.Log($"[ConfigLoader] 成功加载 AssaultConfig: rallySafeRadius={config.rallySafeRadius}");
                return config;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ConfigLoader] 加载 AssaultConfig 失败: {e.Message}");
                return GetDefaultAssaultConfig();
            }
        }
        
        /// <summary>
        /// 加载难度配置
        /// </summary>
        public static DifficultyConfig LoadDifficultyConfig()
        {
            try
            {
                var configAsset = Resources.Load<TextAsset>("Configs/DifficultyConfig");
                if (configAsset == null)
                {
                    Debug.LogError("[ConfigLoader] 无法找到 DifficultyConfig.json 文件");
                    return GetDefaultDifficultyConfig();
                }
                
                var config = JsonUtility.FromJson<DifficultyConfig>(configAsset.text);
                Debug.Log($"[ConfigLoader] 成功加载 DifficultyConfig: Normal.initialGold={config.Normal.initialGold}");
                return config;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ConfigLoader] 加载 DifficultyConfig 失败: {e.Message}");
                return GetDefaultDifficultyConfig();
            }
        }
        
        /// <summary>
        /// 获取默认Assault配置
        /// </summary>
        private static AssaultTuning GetDefaultAssaultConfig()
        {
            return new AssaultTuning
            {
                rallySafeRadius = 3.0f,
                bombEvadeSpreadRadius = 2.5f,
                scoutRecheckInterval = 6.0f
            };
        }
        
        /// <summary>
        /// 获取默认难度配置
        /// </summary>
        private static DifficultyConfig GetDefaultDifficultyConfig()
        {
            return new DifficultyConfig
            {
                Easy = new DifficultyLevel
                {
                    initialGold = 0,
                    initialTechPoints = 0,
                    assaultThreatThreshold = 0.8f,
                    assaultCooldownRange = new float[] { 90f, 120f },
                    radarTowerCount = 0
                },
                Normal = new DifficultyLevel
                {
                    initialGold = 300,
                    initialTechPoints = 0,
                    assaultThreatThreshold = 0.6f,
                    assaultCooldownRange = new float[] { 80f, 110f },
                    radarTowerCount = 1
                },
                Hard = new DifficultyLevel
                {
                    initialGold = 600,
                    initialTechPoints = 20,
                    assaultThreatThreshold = 0.4f,
                    assaultCooldownRange = new float[] { 70f, 100f },
                    radarTowerCount = 2
                },
                Hell = new DifficultyLevel
                {
                    initialGold = 1000,
                    initialTechPoints = 40,
                    assaultThreatThreshold = 0.2f,
                    assaultCooldownRange = new float[] { 60f, 90f },
                    radarTowerCount = 3
                }
            };
        }
    }
    
    /// <summary>
    /// Assault调优配置结构
    /// </summary>
    [System.Serializable]
    public struct AssaultTuning
    {
        public float rallySafeRadius;
        public float bombEvadeSpreadRadius;
        public float scoutRecheckInterval;
    }
    
    /// <summary>
    /// 难度配置结构
    /// </summary>
    [System.Serializable]
    public class DifficultyConfig
    {
        public DifficultyLevel Easy;
        public DifficultyLevel Normal;
        public DifficultyLevel Hard;
        public DifficultyLevel Hell;
    }
    
    /// <summary>
    /// 单个难度等级配置
    /// </summary>
    [System.Serializable]
    public class DifficultyLevel
    {
        public int initialGold;
        public int initialTechPoints;
        public float assaultThreatThreshold;
        public float[] assaultCooldownRange;
        public int radarTowerCount;
    }
}
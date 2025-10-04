using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 天气系统配置
    /// ScriptableObject用于配置各种天气效果的参数
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherConfig", menuName = "TD_RTS/Weather Config")]
    public class WeatherConfig : ScriptableObject
    {
        [Header("雨天配置")]
        public WeatherEffectConfig rainConfig;

        [Header("沙尘暴配置")]
        public WeatherEffectConfig sandstormConfig;

        [Header("雷电风暴配置")]
        public WeatherEffectConfig thunderstormConfig;

        [Header("流星雨配置")]
        public WeatherEffectConfig meteorShowerConfig;

        [Header("雾气配置")]
        public WeatherEffectConfig fogConfig;

        [Header("系统设置")]
        [Tooltip("天气变化间隔（秒）")]
        public float weatherChangeInterval = 120f;

        [Tooltip("是否启用随机天气")]
        public bool enableRandomWeather = true;

        [Tooltip("天气变化概率权重")]
        public WeatherProbabilityWeights probabilityWeights;

        private void OnValidate()
        {
            // 验证配置参数
            ValidateConfigs();
        }

        private void ValidateConfigs()
        {
            // 确保持续时间合理
            rainConfig.duration = Mathf.Max(10f, rainConfig.duration);
            sandstormConfig.duration = Mathf.Max(30f, sandstormConfig.duration);
            thunderstormConfig.duration = Mathf.Max(15f, thunderstormConfig.duration);
            meteorShowerConfig.duration = Mathf.Max(10f, meteorShowerConfig.duration);
            fogConfig.duration = Mathf.Max(30f, fogConfig.duration);

            // 确保强度在合理范围内
            rainConfig.intensity = Mathf.Clamp01(rainConfig.intensity);
            sandstormConfig.intensity = Mathf.Clamp01(sandstormConfig.intensity);
            thunderstormConfig.intensity = Mathf.Clamp01(thunderstormConfig.intensity);
            meteorShowerConfig.intensity = Mathf.Clamp01(meteorShowerConfig.intensity);
            fogConfig.intensity = Mathf.Clamp01(fogConfig.intensity);

            // 确保效果倍数合理
            rainConfig.effectMultiplier = Mathf.Clamp(rainConfig.effectMultiplier, 0.1f, 2.0f);
            sandstormConfig.effectMultiplier = Mathf.Clamp(sandstormConfig.effectMultiplier, 0.1f, 2.0f);
            thunderstormConfig.effectMultiplier = Mathf.Clamp(thunderstormConfig.effectMultiplier, 0.1f, 2.0f);
            meteorShowerConfig.effectMultiplier = Mathf.Clamp(meteorShowerConfig.effectMultiplier, 0.1f, 2.0f);
            fogConfig.effectMultiplier = Mathf.Clamp(fogConfig.effectMultiplier, 0.1f, 2.0f);
        }

        /// <summary>
        /// 获取天气配置
        /// </summary>
        public WeatherEffectConfig GetConfig(WeatherType weatherType)
        {
            switch (weatherType)
            {
                case WeatherType.Rain:
                    return rainConfig;
                case WeatherType.Sandstorm:
                    return sandstormConfig;
                case WeatherType.Thunderstorm:
                    return thunderstormConfig;
                case WeatherType.MeteorShower:
                    return meteorShowerConfig;
                case WeatherType.Fog:
                    return fogConfig;
                default:
                    return null;
            }
        }

        /// <summary>
        /// 设置天气配置
        /// </summary>
        public void SetConfig(WeatherType weatherType, WeatherEffectConfig config)
        {
            switch (weatherType)
            {
                case WeatherType.Rain:
                    rainConfig = config;
                    break;
                case WeatherType.Sandstorm:
                    sandstormConfig = config;
                    break;
                case WeatherType.Thunderstorm:
                    thunderstormConfig = config;
                    break;
                case WeatherType.MeteorShower:
                    meteorShowerConfig = config;
                    break;
                case WeatherType.Fog:
                    fogConfig = config;
                    break;
            }
        }

        /// <summary>
        /// 重置为默认配置
        /// </summary>
        public void ResetToDefaults()
        {
            // 雨天配置
            rainConfig = new WeatherEffectConfig
            {
                duration = 60f,
                intensity = 1.0f,
                effectMultiplier = 0.85f,
                ambientColor = new Color(0.7f, 0.7f, 0.8f),
                fogDensity = 0.02f
            };

            // 沙尘暴配置
            sandstormConfig = new WeatherEffectConfig
            {
                duration = 90f,
                intensity = 1.0f,
                effectMultiplier = 0.5f,
                ambientColor = new Color(0.8f, 0.6f, 0.4f),
                fogDensity = 0.05f
            };

            // 雷电风暴配置
            thunderstormConfig = new WeatherEffectConfig
            {
                duration = 45f,
                intensity = 1.0f,
                effectMultiplier = 0.9f,
                ambientColor = new Color(0.5f, 0.5f, 0.7f),
                fogDensity = 0.03f
            };

            // 流星雨配置
            meteorShowerConfig = new WeatherEffectConfig
            {
                duration = 30f,
                intensity = 1.0f,
                effectMultiplier = 1.2f,
                ambientColor = new Color(0.9f, 0.8f, 0.6f),
                fogDensity = 0.01f
            };

            // 雾气配置
            fogConfig = new WeatherEffectConfig
            {
                duration = 120f,
                intensity = 1.0f,
                effectMultiplier = 0.8f,
                ambientColor = new Color(0.8f, 0.8f, 0.9f),
                fogDensity = 0.08f
            };

            // 系统设置
            weatherChangeInterval = 120f;
            enableRandomWeather = true;
            probabilityWeights = new WeatherProbabilityWeights();
        }
    }

    /// <summary>
    /// 天气概率权重配置
    /// </summary>
    [System.Serializable]
    public class WeatherProbabilityWeights
    {
        [Range(0f, 1f)] public float clearWeight = 0.4f;
        [Range(0f, 1f)] public float rainWeight = 0.2f;
        [Range(0f, 1f)] public float sandstormWeight = 0.15f;
        [Range(0f, 1f)] public float thunderstormWeight = 0.1f;
        [Range(0f, 1f)] public float meteorShowerWeight = 0.05f;
        [Range(0f, 1f)] public float fogWeight = 0.1f;

        /// <summary>
        /// 获取归一化的概率数组
        /// </summary>
        public float[] GetNormalizedProbabilities()
        {
            float[] weights = new float[]
            {
                clearWeight,
                rainWeight,
                sandstormWeight,
                thunderstormWeight,
                meteorShowerWeight,
                fogWeight
            };

            // 计算总权重
            float total = 0f;
            foreach (float weight in weights)
            {
                total += weight;
            }

            // 归一化
            if (total > 0f)
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] /= total;
                }
            }

            return weights;
        }

        /// <summary>
        /// 根据游戏进度调整权重
        /// </summary>
        public void AdjustForGameProgress(float progress)
        {
            // 后期游戏增加极端天气概率
            if (progress > 0.5f)
            {
                thunderstormWeight *= 1.5f;
                meteorShowerWeight *= 2.0f;

                // 重新归一化
                NormalizeWeights();
            }
        }

        /// <summary>
        /// 归一化权重
        /// </summary>
        private void NormalizeWeights()
        {
            float[] weights = new float[]
            {
                clearWeight,
                rainWeight,
                sandstormWeight,
                thunderstormWeight,
                meteorShowerWeight,
                fogWeight
            };

            float total = 0f;
            foreach (float weight in weights) total += weight;

            if (total > 0f)
            {
                clearWeight /= total;
                rainWeight /= total;
                sandstormWeight /= total;
                thunderstormWeight /= total;
                meteorShowerWeight /= total;
                fogWeight /= total;
            }
        }
    }
}
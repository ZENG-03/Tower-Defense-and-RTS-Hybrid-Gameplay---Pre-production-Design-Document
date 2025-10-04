using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 天气系统管理器
    /// 负责管理动态天气效果和环境互动
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        [Header("天气配置")]
        [SerializeField] private WeatherConfig weatherConfig;
        [SerializeField] private float weatherChangeInterval = 120f; // 天气变化间隔（秒）
        [SerializeField] private bool enableRandomWeather = true;

        // 当前天气状态
        private WeatherType currentWeather = WeatherType.Clear;
        private float weatherTimer = 0f;
        private float weatherDuration = 0f;
        private bool isWeatherActive = false;

        // 天气效果缓存
        private Dictionary<WeatherType, WeatherEffect> activeEffects = new Dictionary<WeatherType, WeatherEffect>();

        // 环境事件系统
        private EnvironmentalEventSystem eventSystem;

        // 单例模式
        public static WeatherSystem Instance { get; private set; }

        // 天气变化事件
        public System.Action<WeatherType, WeatherType> OnWeatherChanged; // 旧天气, 新天气
        public System.Action<WeatherType> OnWeatherEffectApplied;
        public System.Action<WeatherType> OnWeatherEffectRemoved;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                InitializeWeatherSystem();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.GetCurrentState() == GameManager.GameState.Playing)
            {
                UpdateWeatherSystem();
            }
        }

        /// <summary>
        /// 初始化天气系统
        /// </summary>
        private void InitializeWeatherSystem()
        {
            Debug.Log("WeatherSystem: 初始化天气系统");

            // 初始化环境事件系统
            eventSystem = new EnvironmentalEventSystem();

            // 加载天气配置
            if (weatherConfig == null)
            {
                weatherConfig = Resources.Load<WeatherConfig>("WeatherConfig");
                if (weatherConfig == null)
                {
                    Debug.LogWarning("WeatherSystem: 未找到天气配置文件，使用默认配置");
                    CreateDefaultWeatherConfig();
                }
            }

            // 设置初始天气
            SetWeather(WeatherType.Clear, false);
        }

        /// <summary>
        /// 更新天气系统
        /// </summary>
        private void UpdateWeatherSystem()
        {
            weatherTimer += Time.deltaTime;

            // 检查天气变化
            if (enableRandomWeather && weatherTimer >= weatherChangeInterval)
            {
                TriggerRandomWeatherChange();
                weatherTimer = 0f;
            }

            // 更新当前天气效果
            if (isWeatherActive && activeEffects.ContainsKey(currentWeather))
            {
                activeEffects[currentWeather].UpdateEffect(Time.deltaTime);
            }

            // 更新环境事件系统
            eventSystem.UpdateEvents(Time.deltaTime);
        }

        /// <summary>
        /// 设置天气
        /// </summary>
        public void SetWeather(WeatherType newWeather, bool triggerEvents = true)
        {
            WeatherType oldWeather = currentWeather;

            // 移除旧天气效果
            if (activeEffects.ContainsKey(currentWeather))
            {
                activeEffects[currentWeather].RemoveEffect();
                OnWeatherEffectRemoved?.Invoke(currentWeather);
            }

            // 设置新天气
            currentWeather = newWeather;
            weatherDuration = GetWeatherDuration(newWeather);
            isWeatherActive = (newWeather != WeatherType.Clear);

            // 应用新天气效果
            if (isWeatherActive)
            {
                WeatherEffect effect = CreateWeatherEffect(newWeather);
                if (effect != null)
                {
                    activeEffects[newWeather] = effect;
                    effect.ApplyEffect();
                    OnWeatherEffectApplied?.Invoke(newWeather);
                }
            }

            // 触发天气变化事件
            if (triggerEvents)
            {
                OnWeatherChanged?.Invoke(oldWeather, newWeather);
                TD_RTS.Core.EventBus.Publish(new WeatherChangedEvent
                {
                    oldWeather = oldWeather,
                    newWeather = newWeather,
                    duration = weatherDuration
                });
            }

            Debug.Log($"WeatherSystem: 天气从 {oldWeather} 变为 {newWeather}");
        }

        /// <summary>
        /// 触发随机天气变化
        /// </summary>
        private void TriggerRandomWeatherChange()
        {
            // 根据当前游戏状态调整天气概率
            float[] probabilities = CalculateWeatherProbabilities();

            float random = Random.value;
            float cumulative = 0f;

            for (int i = 0; i < probabilities.Length; i++)
            {
                cumulative += probabilities[i];
                if (random <= cumulative)
                {
                    WeatherType newWeather = (WeatherType)i;
                    if (newWeather != currentWeather)
                    {
                        SetWeather(newWeather);
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// 计算天气概率
        /// </summary>
        private float[] CalculateWeatherProbabilities()
        {
            // 基础概率
            float[] baseProbabilities = new float[]
            {
                0.4f,  // Clear
                0.2f,  // Rain
                0.15f, // Sandstorm
                0.1f,  // Thunderstorm
                0.05f, // MeteorShower
                0.1f   // Fog
            };

            // 根据游戏进度调整概率
            if (GameManager.Instance != null)
            {
                float gameProgress = GameManager.Instance.GetGameProgress();
                // 后期游戏增加极端天气概率
                if (gameProgress > 0.5f)
                {
                    baseProbabilities[3] *= 1.5f; // Thunderstorm
                    baseProbabilities[4] *= 2.0f; // MeteorShower
                }
            }

            // 归一化概率
            float total = 0f;
            foreach (float prob in baseProbabilities) total += prob;

            for (int i = 0; i < baseProbabilities.Length; i++)
            {
                baseProbabilities[i] /= total;
            }

            return baseProbabilities;
        }

        /// <summary>
        /// 创建天气效果
        /// </summary>
        private WeatherEffect CreateWeatherEffect(WeatherType weatherType)
        {
            switch (weatherType)
            {
                case WeatherType.Rain:
                    return new RainEffect(weatherConfig.rainConfig);
                case WeatherType.Sandstorm:
                    return new SandstormEffect(weatherConfig.sandstormConfig);
                case WeatherType.Thunderstorm:
                    return new ThunderstormEffect(weatherConfig.thunderstormConfig);
                case WeatherType.MeteorShower:
                    return new MeteorShowerEffect(weatherConfig.meteorShowerConfig);
                case WeatherType.Fog:
                    return new FogEffect(weatherConfig.fogConfig);
                default:
                    return null;
            }
        }

        /// <summary>
        /// 获取天气持续时间
        /// </summary>
        private float GetWeatherDuration(WeatherType weatherType)
        {
            if (weatherConfig == null) return 60f;

            switch (weatherType)
            {
                case WeatherType.Rain:
                    return weatherConfig.rainConfig.duration;
                case WeatherType.Sandstorm:
                    return weatherConfig.sandstormConfig.duration;
                case WeatherType.Thunderstorm:
                    return weatherConfig.thunderstormConfig.duration;
                case WeatherType.MeteorShower:
                    return weatherConfig.meteorShowerConfig.duration;
                case WeatherType.Fog:
                    return weatherConfig.fogConfig.duration;
                default:
                    return 60f;
            }
        }

        /// <summary>
        /// 强制触发环境事件
        /// </summary>
        public void TriggerEnvironmentalEvent(EnvironmentalEventType eventType)
        {
            eventSystem.TriggerEvent(eventType);
        }

        /// <summary>
        /// 获取当前天气
        /// </summary>
        public WeatherType GetCurrentWeather()
        {
            return currentWeather;
        }

        /// <summary>
        /// 检查天气是否活跃
        /// </summary>
        public bool IsWeatherActive()
        {
            return isWeatherActive;
        }

        /// <summary>
        /// 获取天气剩余时间
        /// </summary>
        public float GetWeatherTimeRemaining()
        {
            if (!isWeatherActive) return 0f;
            return Mathf.Max(0f, weatherDuration - weatherTimer);
        }

        /// <summary>
        /// 设置天气变化间隔
        /// </summary>
        public void SetWeatherChangeInterval(float interval)
        {
            weatherChangeInterval = Mathf.Max(30f, interval);
        }

        /// <summary>
        /// 启用/禁用随机天气
        /// </summary>
        public void SetRandomWeatherEnabled(bool enabled)
        {
            enableRandomWeather = enabled;
        }

        /// <summary>
        /// 创建默认天气配置
        /// </summary>
        private void CreateDefaultWeatherConfig()
        {
            weatherConfig = ScriptableObject.CreateInstance<WeatherConfig>();

            // 设置默认配置
            weatherConfig.rainConfig = new WeatherEffectConfig
            {
                duration = 60f,
                intensity = 1.0f,
                effectMultiplier = 0.85f,
                particlePrefab = null
            };

            weatherConfig.sandstormConfig = new WeatherEffectConfig
            {
                duration = 90f,
                intensity = 1.0f,
                effectMultiplier = 0.5f,
                particlePrefab = null
            };

            // 其他配置类似...
        }

        /// <summary>
        /// 清理天气系统
        /// </summary>
        public void Cleanup()
        {
            // 移除所有天气效果
            foreach (var effect in activeEffects.Values)
            {
                effect.RemoveEffect();
            }
            activeEffects.Clear();

            // 重置状态
            currentWeather = WeatherType.Clear;
            isWeatherActive = false;
            weatherTimer = 0f;

            Debug.Log("WeatherSystem: 天气系统已清理");
        }
    }

    /// <summary>
    /// 天气类型枚举
    /// </summary>
    public enum WeatherType
    {
        Clear,          // 晴好
        Rain,           // 暴雨
        Sandstorm,      // 沙尘暴
        Thunderstorm,   // 雷电风暴
        MeteorShower,   // 流星雨
        Fog             // 雾气
    }

    /// <summary>
    /// 环境事件类型枚举
    /// </summary>
    public enum EnvironmentalEventType
    {
        DayNightCycle,  // 昼夜交替
        TidalChange,    // 潮汐变化
        Earthquake,     // 地震活动
        PlantGrowth     // 植物生长
    }

    /// <summary>
    /// 天气变化事件
    /// </summary>
    public class WeatherChangedEvent
    {
        public WeatherType oldWeather;
        public WeatherType newWeather;
        public float duration;
    }
}
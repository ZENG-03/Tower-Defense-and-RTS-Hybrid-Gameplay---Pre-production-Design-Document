using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 环境事件系统
    /// 管理昼夜交替、潮汐变化等环境事件
    /// </summary>
    public class EnvironmentalEventSystem
    {
        // 事件状态
        private Dictionary<EnvironmentalEventType, EnvironmentalEvent> activeEvents =
            new Dictionary<EnvironmentalEventType, EnvironmentalEvent>();

        // 事件配置
        private EnvironmentalEventConfig eventConfig;

        public EnvironmentalEventSystem()
        {
            InitializeEventConfig();
        }

        /// <summary>
        /// 初始化事件配置
        /// </summary>
        private void InitializeEventConfig()
        {
            eventConfig = new EnvironmentalEventConfig
            {
                dayNightCycleEnabled = true,
                dayNightCycleDuration = 600f, // 10分钟一个昼夜循环
                tidalChangeEnabled = true,
                tidalChangeInterval = 300f, // 5分钟一次潮汐变化
                earthquakeEnabled = true,
                earthquakeProbability = 0.1f, // 10%概率
                plantGrowthEnabled = true,
                plantGrowthInterval = 120f // 2分钟检查一次植物生长
            };
        }

        /// <summary>
        /// 更新环境事件
        /// </summary>
        public void UpdateEvents(float deltaTime)
        {
            // 更新活跃事件
            List<EnvironmentalEventType> completedEvents = new List<EnvironmentalEventType>();

            foreach (var kvp in activeEvents)
            {
                kvp.Value.UpdateEvent(deltaTime);
                if (kvp.Value.IsCompleted())
                {
                    completedEvents.Add(kvp.Key);
                }
            }

            // 移除完成的事件
            foreach (var eventType in completedEvents)
            {
                activeEvents[eventType].EndEvent();
                activeEvents.Remove(eventType);
            }

            // 检查新事件触发
            CheckEventTriggers();
        }

        /// <summary>
        /// 检查事件触发条件
        /// </summary>
        private void CheckEventTriggers()
        {
            // 昼夜交替
            if (eventConfig.dayNightCycleEnabled &&
                !activeEvents.ContainsKey(EnvironmentalEventType.DayNightCycle))
            {
                if (ShouldTriggerDayNightCycle())
                {
                    TriggerEvent(EnvironmentalEventType.DayNightCycle);
                }
            }

            // 潮汐变化
            if (eventConfig.tidalChangeEnabled &&
                !activeEvents.ContainsKey(EnvironmentalEventType.TidalChange))
            {
                if (ShouldTriggerTidalChange())
                {
                    TriggerEvent(EnvironmentalEventType.TidalChange);
                }
            }

            // 地震活动
            if (eventConfig.earthquakeEnabled &&
                !activeEvents.ContainsKey(EnvironmentalEventType.Earthquake))
            {
                if (ShouldTriggerEarthquake())
                {
                    TriggerEvent(EnvironmentalEventType.Earthquake);
                }
            }

            // 植物生长
            if (eventConfig.plantGrowthEnabled &&
                !activeEvents.ContainsKey(EnvironmentalEventType.PlantGrowth))
            {
                if (ShouldTriggerPlantGrowth())
                {
                    TriggerEvent(EnvironmentalEventType.PlantGrowth);
                }
            }
        }

        /// <summary>
        /// 触发环境事件
        /// </summary>
        public void TriggerEvent(EnvironmentalEventType eventType)
        {
            if (activeEvents.ContainsKey(eventType))
            {
                return; // 事件已在进行中
            }

            EnvironmentalEvent newEvent = CreateEnvironmentalEvent(eventType);
            if (newEvent != null)
            {
                activeEvents[eventType] = newEvent;
                newEvent.StartEvent();

                TD_RTS.Core.EventBus.Publish(new EnvironmentalEventTriggeredEvent
                {
                    eventType = eventType,
                    eventInstance = newEvent
                });

                Debug.Log($"EnvironmentalEventSystem: 触发环境事件 {eventType}");
            }
        }

        /// <summary>
        /// 创建环境事件实例
        /// </summary>
        private EnvironmentalEvent CreateEnvironmentalEvent(EnvironmentalEventType eventType)
        {
            switch (eventType)
            {
                case EnvironmentalEventType.DayNightCycle:
                    return new DayNightCycleEvent(eventConfig.dayNightCycleDuration);
                case EnvironmentalEventType.TidalChange:
                    return new TidalChangeEvent();
                case EnvironmentalEventType.Earthquake:
                    return new EarthquakeEvent();
                case EnvironmentalEventType.PlantGrowth:
                    return new PlantGrowthEvent();
                default:
                    return null;
            }
        }

        /// <summary>
        /// 检查是否应该触发昼夜交替
        /// </summary>
        private bool ShouldTriggerDayNightCycle()
        {
            // 基于游戏时间触发
            if (GameManager.Instance != null)
            {
                float gameTime = GameManager.Instance.GetGameTime();
                return (gameTime % eventConfig.dayNightCycleDuration) < Time.deltaTime;
            }
            return false;
        }

        /// <summary>
        /// 检查是否应该触发潮汐变化
        /// </summary>
        private bool ShouldTriggerTidalChange()
        {
            // 基于游戏时间触发
            if (GameManager.Instance != null)
            {
                float gameTime = GameManager.Instance.GetGameTime();
                return (gameTime % eventConfig.tidalChangeInterval) < Time.deltaTime;
            }
            return false;
        }

        /// <summary>
        /// 检查是否应该触发地震
        /// </summary>
        private bool ShouldTriggerEarthquake()
        {
            // 随机概率触发
            return Random.value < eventConfig.earthquakeProbability * Time.deltaTime;
        }

        /// <summary>
        /// 检查是否应该触发植物生长
        /// </summary>
        private bool ShouldTriggerPlantGrowth()
        {
            // 定期检查
            if (GameManager.Instance != null)
            {
                float gameTime = GameManager.Instance.GetGameTime();
                return (gameTime % eventConfig.plantGrowthInterval) < Time.deltaTime;
            }
            return false;
        }

        /// <summary>
        /// 获取活跃事件列表
        /// </summary>
        public List<EnvironmentalEventType> GetActiveEvents()
        {
            return new List<EnvironmentalEventType>(activeEvents.Keys);
        }

        /// <summary>
        /// 检查事件是否活跃
        /// </summary>
        public bool IsEventActive(EnvironmentalEventType eventType)
        {
            return activeEvents.ContainsKey(eventType);
        }

        /// <summary>
        /// 强制结束事件
        /// </summary>
        public void ForceEndEvent(EnvironmentalEventType eventType)
        {
            if (activeEvents.ContainsKey(eventType))
            {
                activeEvents[eventType].EndEvent();
                activeEvents.Remove(eventType);
            }
        }

        /// <summary>
        /// 设置事件配置
        /// </summary>
        public void SetEventConfig(EnvironmentalEventConfig config)
        {
            this.eventConfig = config;
        }
    }

    /// <summary>
    /// 环境事件配置
    /// </summary>
    [System.Serializable]
    public class EnvironmentalEventConfig
    {
        public bool dayNightCycleEnabled = true;
        public float dayNightCycleDuration = 600f;
        public bool tidalChangeEnabled = true;
        public float tidalChangeInterval = 300f;
        public bool earthquakeEnabled = true;
        public float earthquakeProbability = 0.1f;
        public bool plantGrowthEnabled = true;
        public float plantGrowthInterval = 120f;
    }

    /// <summary>
    /// 环境事件基类
    /// </summary>
    public abstract class EnvironmentalEvent
    {
        protected float elapsedTime = 0f;
        protected bool isActive = false;
        protected float duration = 0f;

        public EnvironmentalEvent(float duration = 0f)
        {
            this.duration = duration;
        }

        /// <summary>
        /// 开始事件
        /// </summary>
        public virtual void StartEvent()
        {
            isActive = true;
            elapsedTime = 0f;
            OnEventStarted();
        }

        /// <summary>
        /// 更新事件
        /// </summary>
        public virtual void UpdateEvent(float deltaTime)
        {
            if (!isActive) return;

            elapsedTime += deltaTime;
            OnEventUpdated(deltaTime);
        }

        /// <summary>
        /// 结束事件
        /// </summary>
        public virtual void EndEvent()
        {
            if (!isActive) return;

            isActive = false;
            OnEventEnded();
        }

        /// <summary>
        /// 检查事件是否完成
        /// </summary>
        public virtual bool IsCompleted()
        {
            return duration > 0f && elapsedTime >= duration;
        }

        /// <summary>
        /// 事件开始时的处理（子类实现）
        /// </summary>
        protected abstract void OnEventStarted();

        /// <summary>
        /// 事件更新时的处理（子类实现）
        /// </summary>
        protected virtual void OnEventUpdated(float deltaTime) { }

        /// <summary>
        /// 事件结束时的处理（子类实现）
        /// </summary>
        protected abstract void OnEventEnded();

        /// <summary>
        /// 获取事件进度（0-1）
        /// </summary>
        public float GetProgress()
        {
            if (duration <= 0f) return 0f;
            return Mathf.Clamp01(elapsedTime / duration);
        }

        /// <summary>
        /// 检查事件是否活跃
        /// </summary>
        public bool IsActive()
        {
            return isActive;
        }
    }

    /// <summary>
    /// 昼夜交替事件
    /// </summary>
    public class DayNightCycleEvent : EnvironmentalEvent
    {
        private bool isDayTime = true;

        public DayNightCycleEvent(float duration) : base(duration) { }

        protected override void OnEventStarted()
        {
            // 切换昼夜
            isDayTime = !isDayTime;

            if (isDayTime)
            {
                // 白天：视野正常，资源获取正常
                SetDayTimeEffects();
            }
            else
            {
                // 夜晚：视野范围缩小，部分单位获得夜视
                SetNightTimeEffects();
            }

            TD_RTS.Core.EventBus.Publish(new DayNightTransitionEvent
            {
                isDayTime = isDayTime,
                transitionDuration = duration
            });
        }

        protected override void OnEventUpdated(float deltaTime)
        {
            // 昼夜交替的中间状态处理
            float progress = GetProgress();

            if (isDayTime)
            {
                // 从夜晚过渡到白天
                float visionMultiplier = Mathf.Lerp(0.7f, 1.0f, progress);
                ApplyVisionEffect(visionMultiplier);
            }
            else
            {
                // 从白天过渡到夜晚
                float visionMultiplier = Mathf.Lerp(1.0f, 0.7f, progress);
                ApplyVisionEffect(visionMultiplier);
            }
        }

        protected override void OnEventEnded()
        {
            // 过渡完成，重置效果
            if (isDayTime)
            {
                SetDayTimeEffects();
            }
            else
            {
                SetNightTimeEffects();
            }
        }

        private void SetDayTimeEffects()
        {
            // 白天效果：正常视野，正常光照
            ApplyVisionEffect(1.0f);
            SetAmbientLighting(new Color(1.0f, 1.0f, 1.0f));
            DisableNightVisionUnits();
        }

        private void SetNightTimeEffects()
        {
            // 夜晚效果：降低视野，暗光照，启用夜视单位
            ApplyVisionEffect(0.7f);
            SetAmbientLighting(new Color(0.3f, 0.3f, 0.5f));
            EnableNightVisionUnits();
        }

        private void ApplyVisionEffect(float multiplier)
        {
            TD_RTS.Core.EventBus.Publish(new EnvironmentalVisionEffectEvent
            {
                eventType = EnvironmentalEventType.DayNightCycle,
                visionMultiplier = multiplier
            });
        }

        private void SetAmbientLighting(Color color)
        {
            RenderSettings.ambientLight = color;
        }

        private void EnableNightVisionUnits()
        {
            // 启用特定单位的夜视能力
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.hasNightVision)
                {
                    TD_RTS.Core.EventBus.Publish(new EnvironmentalUnitEffectEvent
                    {
                        unitId = unit.id,
                        eventType = EnvironmentalEventType.DayNightCycle,
                        effectType = "night_vision",
                        isEnabled = true
                    });
                }
            }
        }

        private void DisableNightVisionUnits()
        {
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.hasNightVision)
                {
                    TD_RTS.Core.EventBus.Publish(new EnvironmentalUnitEffectEvent
                    {
                        unitId = unit.id,
                        eventType = EnvironmentalEventType.DayNightCycle,
                        effectType = "night_vision",
                        isEnabled = false
                    });
                }
            }
        }
    }

    /// <summary>
    /// 潮汐变化事件
    /// </summary>
    public class TidalChangeEvent : EnvironmentalEvent
    {
        private bool isHighTide = false;

        public TidalChangeEvent() : base(30f) { } // 30秒潮汐变化

        protected override void OnEventStarted()
        {
            // 切换潮汐状态
            isHighTide = !isHighTide;

            if (isHighTide)
            {
                // 高潮：淹没低洼地区，影响路径
                FloodLowAreas();
            }
            else
            {
                // 低潮：露出新路径
                DrainAreas();
            }

            TD_RTS.Core.EventBus.Publish(new TidalChangeEventData
            {
                isHighTide = isHighTide,
                changeDuration = duration
            });
        }

        protected override void OnEventEnded()
        {
            // 潮汐变化完成
            if (isHighTide)
            {
                // 保持高潮状态
            }
            else
            {
                // 保持低潮状态
            }
        }

        private void FloodLowAreas()
        {
            // 淹没低洼地区，影响路径寻找
            TD_RTS.Core.EventBus.Publish(new EnvironmentalTerrainEffectEvent
            {
                eventType = EnvironmentalEventType.TidalChange,
                effectType = "flood",
                affectedAreas = GetLowAreas()
            });
        }

        private void DrainAreas()
        {
            // 排出积水，恢复路径
            TD_RTS.Core.EventBus.Publish(new EnvironmentalTerrainEffectEvent
            {
                eventType = EnvironmentalEventType.TidalChange,
                effectType = "drain",
                affectedAreas = GetLowAreas()
            });
        }

        private List<Vector3> GetLowAreas()
        {
            // 获取地图上的低洼地区（这里需要地图系统支持）
            // 暂时返回一些示例位置
            return new List<Vector3>
            {
                new Vector3(-10f, 0f, -10f),
                new Vector3(10f, 0f, 10f)
            };
        }
    }

    /// <summary>
    /// 地震事件
    /// </summary>
    public class EarthquakeEvent : EnvironmentalEvent
    {
        public EarthquakeEvent() : base(10f) { } // 10秒地震

        protected override void OnEventStarted()
        {
            // 开始地震：改变部分地形高度，创造新防守位置
            TriggerEarthquake();

            TD_RTS.Core.EventBus.Publish(new EarthquakeEventData
            {
                duration = duration,
                intensity = 1.0f
            });
        }

        protected override void OnEventUpdated(float deltaTime)
        {
            // 地震过程中的震动效果
            float intensity = 1.0f - GetProgress(); // 强度逐渐减弱
            ApplyScreenShake(intensity);
        }

        protected override void OnEventEnded()
        {
            // 地震结束：地形已改变
            StopScreenShake();
        }

        private void TriggerEarthquake()
        {
            // 随机改变部分地形高度
            List<Vector3> affectedAreas = GetRandomTerrainAreas(5);

            TD_RTS.Core.EventBus.Publish(new EnvironmentalTerrainEffectEvent
            {
                eventType = EnvironmentalEventType.Earthquake,
                effectType = "terrain_change",
                affectedAreas = affectedAreas
            });
        }

        private void ApplyScreenShake(float intensity)
        {
            // 应用屏幕震动效果
            TD_RTS.Core.EventBus.Publish(new EnvironmentalScreenShakeEvent
            {
                intensity = intensity,
                duration = 0.1f
            });
        }

        private void StopScreenShake()
        {
            TD_RTS.Core.EventBus.Publish(new EnvironmentalScreenShakeEvent
            {
                intensity = 0f,
                duration = 0f
            });
        }

        private List<Vector3> GetRandomTerrainAreas(int count)
        {
            List<Vector3> areas = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                areas.Add(new Vector3(
                    Random.Range(-20f, 20f),
                    0f,
                    Random.Range(-20f, 20f)
                ));
            }
            return areas;
        }
    }

    /// <summary>
    /// 植物生长事件
    /// </summary>
    public class PlantGrowthEvent : EnvironmentalEvent
    {
        public PlantGrowthEvent() : base(60f) { } // 60秒生长过程

        protected override void OnEventStarted()
        {
            // 开始植物生长：障碍物缓慢再生
            StartPlantGrowth();

            TD_RTS.Core.EventBus.Publish(new PlantGrowthEventData
            {
                duration = duration
            });
        }

        protected override void OnEventUpdated(float deltaTime)
        {
            // 生长过程中的视觉效果
            float growthProgress = GetProgress();
            UpdateGrowthVisuals(growthProgress);
        }

        protected override void OnEventEnded()
        {
            // 生长完成：障碍物完全再生
            CompletePlantGrowth();
        }

        private void StartPlantGrowth()
        {
            // 找到森林地图的障碍物开始生长
            TD_RTS.Core.EventBus.Publish(new EnvironmentalObstacleEffectEvent
            {
                eventType = EnvironmentalEventType.PlantGrowth,
                effectType = "growth_start",
                affectedObstacles = GetForestObstacles()
            });
        }

        private void UpdateGrowthVisuals(float progress)
        {
            // 更新生长视觉效果
            TD_RTS.Core.EventBus.Publish(new EnvironmentalObstacleEffectEvent
            {
                eventType = EnvironmentalEventType.PlantGrowth,
                effectType = "growth_update",
                growthProgress = progress,
                affectedObstacles = GetForestObstacles()
            });
        }

        private void CompletePlantGrowth()
        {
            // 完成生长
            TD_RTS.Core.EventBus.Publish(new EnvironmentalObstacleEffectEvent
            {
                eventType = EnvironmentalEventType.PlantGrowth,
                effectType = "growth_complete",
                affectedObstacles = GetForestObstacles()
            });
        }

        private List<Vector3> GetForestObstacles()
        {
            // 获取森林地图中的障碍物位置
            // 这里需要地图系统支持，暂时返回示例位置
            return new List<Vector3>
            {
                new Vector3(-5f, 0f, -5f),
                new Vector3(5f, 0f, 5f),
                new Vector3(0f, 0f, 10f)
            };
        }
    }

    // 环境事件相关的事件类
    public class EnvironmentalEventTriggeredEvent
    {
        public EnvironmentalEventType eventType;
        public EnvironmentalEvent eventInstance;
    }

    public class DayNightTransitionEvent
    {
        public bool isDayTime;
        public float transitionDuration;
    }

    public class TidalChangeEventData
    {
        public bool isHighTide;
        public float changeDuration;
    }

    public class EarthquakeEventData
    {
        public float duration;
        public float intensity;
    }

    public class PlantGrowthEventData
    {
        public float duration;
    }

    public class EnvironmentalVisionEffectEvent
    {
        public EnvironmentalEventType eventType;
        public float visionMultiplier;
    }

    public class EnvironmentalUnitEffectEvent
    {
        public string unitId;
        public EnvironmentalEventType eventType;
        public string effectType;
        public bool isEnabled;
    }

    public class EnvironmentalTerrainEffectEvent
    {
        public EnvironmentalEventType eventType;
        public string effectType;
        public List<Vector3> affectedAreas;
    }

    public class EnvironmentalScreenShakeEvent
    {
        public float intensity;
        public float duration;
    }

    public class EnvironmentalObstacleEffectEvent
    {
        public EnvironmentalEventType eventType;
        public string effectType;
        public float growthProgress;
        public List<Vector3> affectedObstacles;
    }
}
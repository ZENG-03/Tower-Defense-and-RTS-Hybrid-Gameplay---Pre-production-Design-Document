using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 天气效果配置
    /// </summary>
    [System.Serializable]
    public class WeatherEffectConfig
    {
        public float duration = 60f;           // 持续时间（秒）
        public float intensity = 1.0f;         // 强度（0-1）
        public float effectMultiplier = 1.0f;  // 效果倍数
        public GameObject particlePrefab;      // 粒子效果预制体
        public AudioClip weatherAudio;         // 天气音效
        public Color ambientColor = Color.white; // 环境光颜色
        public float fogDensity = 0f;          // 雾密度
    }

    /// <summary>
    /// 天气效果基类
    /// </summary>
    public abstract class WeatherEffect
    {
        protected WeatherEffectConfig config;
        protected GameObject particleInstance;
        protected AudioSource audioSource;
        protected float elapsedTime = 0f;
        protected bool isActive = false;

        public WeatherEffect(WeatherEffectConfig config)
        {
            this.config = config;
        }

        /// <summary>
        /// 应用天气效果
        /// </summary>
        public virtual void ApplyEffect()
        {
            isActive = true;
            elapsedTime = 0f;

            // 创建粒子效果
            if (config.particlePrefab != null)
            {
                particleInstance = Object.Instantiate(config.particlePrefab);
                particleInstance.transform.position = GetWeatherEffectPosition();
            }

            // 播放音效
            if (config.weatherAudio != null)
            {
                audioSource = CreateAudioSource();
                audioSource.clip = config.weatherAudio;
                audioSource.loop = true;
                audioSource.volume = config.intensity;
                audioSource.Play();
            }

            // 应用环境效果
            ApplyEnvironmentalEffects();

            Debug.Log($"WeatherEffect: 应用 {GetType().Name} 效果");
        }

        /// <summary>
        /// 更新天气效果
        /// </summary>
        public virtual void UpdateEffect(float deltaTime)
        {
            elapsedTime += deltaTime;

            // 更新粒子效果
            if (particleInstance != null)
            {
                UpdateParticleEffect(deltaTime);
            }

            // 更新环境效果
            UpdateEnvironmentalEffects(deltaTime);

            // 检查效果结束
            if (elapsedTime >= config.duration)
            {
                RemoveEffect();
            }
        }

        /// <summary>
        /// 移除天气效果
        /// </summary>
        public virtual void RemoveEffect()
        {
            if (!isActive) return;

            isActive = false;

            // 销毁粒子效果
            if (particleInstance != null)
            {
                Object.Destroy(particleInstance);
                particleInstance = null;
            }

            // 停止音效
            if (audioSource != null)
            {
                audioSource.Stop();
                Object.Destroy(audioSource.gameObject);
                audioSource = null;
            }

            // 移除环境效果
            RemoveEnvironmentalEffects();

            Debug.Log($"WeatherEffect: 移除 {GetType().Name} 效果");
        }

        /// <summary>
        /// 获取天气效果位置
        /// </summary>
        protected virtual Vector3 GetWeatherEffectPosition()
        {
            // 默认在地图中心
            return Vector3.zero;
        }

        /// <summary>
        /// 创建音频源
        /// </summary>
        protected virtual AudioSource CreateAudioSource()
        {
            GameObject audioObj = new GameObject($"WeatherAudio_{GetType().Name}");
            AudioSource source = audioObj.AddComponent<AudioSource>();
            source.spatialBlend = 0f; // 2D音效
            return source;
        }

        /// <summary>
        /// 应用环境效果（子类实现）
        /// </summary>
        protected abstract void ApplyEnvironmentalEffects();

        /// <summary>
        /// 更新环境效果（子类实现）
        /// </summary>
        protected virtual void UpdateEnvironmentalEffects(float deltaTime) { }

        /// <summary>
        /// 移除环境效果（子类实现）
        /// </summary>
        protected abstract void RemoveEnvironmentalEffects();

        /// <summary>
        /// 更新粒子效果
        /// </summary>
        protected virtual void UpdateParticleEffect(float deltaTime)
        {
            // 默认实现：根据强度调整粒子发射率
            if (particleInstance != null)
            {
                var particleSystem = particleInstance.GetComponent<ParticleSystem>();
                if (particleSystem != null)
                {
                    var emission = particleSystem.emission;
                    emission.rateOverTime = config.intensity * 100f;
                }
            }
        }

        /// <summary>
        /// 获取效果强度
        /// </summary>
        public float GetIntensity()
        {
            return config.intensity;
        }

        /// <summary>
        /// 获取效果倍数
        /// </summary>
        public float GetEffectMultiplier()
        {
            return config.effectMultiplier;
        }

        /// <summary>
        /// 检查效果是否活跃
        /// </summary>
        public bool IsActive()
        {
            return isActive;
        }

        /// <summary>
        /// 获取剩余时间
        /// </summary>
        public float GetTimeRemaining()
        {
            return Mathf.Max(0f, config.duration - elapsedTime);
        }
    }

    /// <summary>
    /// 雨天效果
    /// </summary>
    public class RainEffect : WeatherEffect
    {
        public RainEffect(WeatherEffectConfig config) : base(config) { }

        protected override void ApplyEnvironmentalEffects()
        {
            // 降低防御塔攻击速度
            ApplyBuildingEffect(0.85f);

            // 降低地面单位移动速度
            ApplyUnitEffect(Unit.UnitType.Ground, 0.8f);

            // 增加资源获取（雨水收集）
            ModifyResourceIncome(1.1f);

            // 设置环境光和雾效
            SetAmbientLighting(new Color(0.7f, 0.7f, 0.8f), 0.02f);
        }

        protected override void UpdateEnvironmentalEffects(float deltaTime)
        {
            // 雨天效果通常是持续的，不需要特殊更新
        }

        protected override void RemoveEnvironmentalEffects()
        {
            // 恢复防御塔攻击速度
            ApplyBuildingEffect(1.0f);

            // 恢复地面单位移动速度
            ApplyUnitEffect(Unit.UnitType.Ground, 1.0f);

            // 恢复资源获取
            ModifyResourceIncome(1.0f);

            // 恢复环境光和雾效
            SetAmbientLighting(Color.white, 0f);
        }

        private void ApplyBuildingEffect(float multiplier)
        {
            // 影响所有防御塔的攻击速度
            foreach (var building in BuildingManager.GetAll())
            {
                if (building != null && building.buildingType == Building.BuildingType.Turret)
                {
                    // 这里需要通过事件或接口来影响建筑
                    TD_RTS.Core.EventBus.Publish(new WeatherBuildingEffectEvent
                    {
                        buildingId = building.id,
                        effectType = WeatherType.Rain,
                        attackSpeedMultiplier = multiplier
                    });
                }
            }
        }

        private void ApplyUnitEffect(Unit.UnitType unitType, float multiplier)
        {
            // 影响指定类型单位的移动速度
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.unitType == unitType)
                {
                    TD_RTS.Core.EventBus.Publish(new WeatherUnitEffectEvent
                    {
                        unitId = unit.id,
                        effectType = WeatherType.Rain,
                        moveSpeedMultiplier = multiplier
                    });
                }
            }
        }

        private void ModifyResourceIncome(float multiplier)
        {
            // 通过ResourceManager修改资源收入
            if (ResourceManager.Instance != null)
            {
                TD_RTS.Core.EventBus.Publish(new WeatherResourceEffectEvent
                {
                    effectType = WeatherType.Rain,
                    incomeMultiplier = multiplier
                });
            }
        }

        private void SetAmbientLighting(Color color, float fogDensity)
        {
            // 设置全局光照和雾效
            RenderSettings.ambientLight = color;
            RenderSettings.fog = (fogDensity > 0f);
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = color;
        }
    }

    /// <summary>
    /// 沙尘暴效果
    /// </summary>
    public class SandstormEffect : WeatherEffect
    {
        public SandstormEffect(WeatherEffectConfig config) : base(config) { }

        protected override void ApplyEnvironmentalEffects()
        {
            // 大幅降低视野范围
            ModifyVisionRange(0.5f);

            // 增强隐形单位效果
            EnhanceStealthUnits(1.5f);

            // 所有单位受到持续伤害
            ApplyAreaDamage(5f); // 每秒5点伤害

            // 设置环境效果
            SetAmbientLighting(new Color(0.8f, 0.6f, 0.4f), 0.05f);
        }

        protected override void UpdateEnvironmentalEffects(float deltaTime)
        {
            // 每秒造成伤害
            ApplyAreaDamage(5f * deltaTime);
        }

        protected override void RemoveEnvironmentalEffects()
        {
            // 恢复视野范围
            ModifyVisionRange(1.0f);

            // 恢复隐形单位效果
            EnhanceStealthUnits(1.0f);

            // 停止伤害
            ApplyAreaDamage(0f);

            // 恢复环境效果
            SetAmbientLighting(Color.white, 0f);
        }

        private void ModifyVisionRange(float multiplier)
        {
            TD_RTS.Core.EventBus.Publish(new WeatherVisionEffectEvent
            {
                effectType = WeatherType.Sandstorm,
                visionMultiplier = multiplier
            });
        }

        private void EnhanceStealthUnits(float multiplier)
        {
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.hasStealth)
                {
                    TD_RTS.Core.EventBus.Publish(new WeatherStealthEffectEvent
                    {
                        unitId = unit.id,
                        effectType = WeatherType.Sandstorm,
                        stealthMultiplier = multiplier
                    });
                }
            }
        }

        private void ApplyAreaDamage(float damage)
        {
            TD_RTS.Core.EventBus.Publish(new WeatherDamageEffectEvent
            {
                effectType = WeatherType.Sandstorm,
                damagePerSecond = damage
            });
        }

        private void SetAmbientLighting(Color color, float fogDensity)
        {
            RenderSettings.ambientLight = color;
            RenderSettings.fog = (fogDensity > 0f);
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = color;
        }
    }

    /// <summary>
    /// 雷电风暴效果
    /// </summary>
    public class ThunderstormEffect : WeatherEffect
    {
        private float lightningTimer = 0f;
        private const float LIGHTNING_INTERVAL = 3f;

        public ThunderstormEffect(WeatherEffectConfig config) : base(config) { }

        protected override void ApplyEnvironmentalEffects()
        {
            // 随机对防御塔造成伤害
            // 机械单位瘫痪
            ParalyzeMechanicalUnits();

            // 设置环境效果
            SetAmbientLighting(new Color(0.5f, 0.5f, 0.7f), 0.03f);
        }

        protected override void UpdateEnvironmentalEffects(float deltaTime)
        {
            lightningTimer += deltaTime;

            if (lightningTimer >= LIGHTNING_INTERVAL)
            {
                // 触发雷电打击
                TriggerLightningStrike();
                lightningTimer = 0f;
            }
        }

        protected override void RemoveEnvironmentalEffects()
        {
            // 恢复机械单位
            ParalyzeMechanicalUnits(false);

            // 恢复环境效果
            SetAmbientLighting(Color.white, 0f);
        }

        private void TriggerLightningStrike()
        {
            // 随机选择一个防御塔进行雷电打击
            var turrets = BuildingManager.GetAll().FindAll(b =>
                b != null && b.buildingType == Building.BuildingType.Turret);

            if (turrets.Count > 0)
            {
                var targetTurret = turrets[Random.Range(0, turrets.Count)];
                TD_RTS.Core.EventBus.Publish(new WeatherLightningStrikeEvent
                {
                    buildingId = targetTurret.id,
                    damage = 30f
                });
            }
        }

        private void ParalyzeMechanicalUnits(bool paralyze = true)
        {
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.unitType == Unit.UnitType.Mechanical)
                {
                    TD_RTS.Core.EventBus.Publish(new WeatherParalyzeEffectEvent
                    {
                        unitId = unit.id,
                        effectType = WeatherType.Thunderstorm,
                        isParalyzed = paralyze,
                        duration = paralyze ? 5f : 0f
                    });
                }
            }
        }

        private void SetAmbientLighting(Color color, float fogDensity)
        {
            RenderSettings.ambientLight = color;
            RenderSettings.fog = (fogDensity > 0f);
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = color;
        }
    }

    /// <summary>
    /// 流星雨效果
    /// </summary>
    public class MeteorShowerEffect : WeatherEffect
    {
        private float meteorTimer = 0f;
        private const float METEOR_INTERVAL = 2f;

        public MeteorShowerEffect(WeatherEffectConfig config) : base(config) { }

        protected override void ApplyEnvironmentalEffects()
        {
            // 随机掉落资源包
            // 所有单位受到持续伤害
            ApplyAreaDamage(10f);

            // 设置环境效果
            SetAmbientLighting(new Color(0.9f, 0.8f, 0.6f), 0.01f);
        }

        protected override void UpdateEnvironmentalEffects(float deltaTime)
        {
            meteorTimer += deltaTime;

            if (meteorTimer >= METEOR_INTERVAL)
            {
                // 触发流星坠落
                TriggerMeteorFall();
                meteorTimer = 0f;
            }
        }

        protected override void RemoveEnvironmentalEffects()
        {
            // 停止伤害
            ApplyAreaDamage(0f);

            // 恢复环境效果
            SetAmbientLighting(Color.white, 0f);
        }

        private void TriggerMeteorFall()
        {
            // 随机位置掉落资源或造成伤害
            Vector3 randomPosition = GetRandomMapPosition();

            // 50%概率掉落资源，50%概率造成伤害
            if (Random.value < 0.5f)
            {
                // 掉落资源包
                TD_RTS.Core.EventBus.Publish(new WeatherResourceDropEvent
                {
                    position = randomPosition,
                    goldAmount = Random.Range(50, 200),
                    techAmount = Random.Range(10, 50)
                });
            }
            else
            {
                // 造成范围伤害
                TD_RTS.Core.EventBus.Publish(new WeatherMeteorStrikeEvent
                {
                    position = randomPosition,
                    damage = 50f,
                    radius = 3f
                });
            }
        }

        private void ApplyAreaDamage(float damage)
        {
            TD_RTS.Core.EventBus.Publish(new WeatherDamageEffectEvent
            {
                effectType = WeatherType.MeteorShower,
                damagePerSecond = damage
            });
        }

        private Vector3 GetRandomMapPosition()
        {
            // 获取地图边界（这里需要根据实际地图大小调整）
            float mapSize = 40f; // 假设40x40地图
            return new Vector3(
                Random.Range(-mapSize/2, mapSize/2),
                0f,
                Random.Range(-mapSize/2, mapSize/2)
            );
        }

        private void SetAmbientLighting(Color color, float fogDensity)
        {
            RenderSettings.ambientLight = color;
            RenderSettings.fog = (fogDensity > 0f);
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = color;
        }
    }

    /// <summary>
    /// 雾气效果
    /// </summary>
    public class FogEffect : WeatherEffect
    {
        public FogEffect(WeatherEffectConfig config) : base(config) { }

        protected override void ApplyEnvironmentalEffects()
        {
            // 降低视野范围
            ModifyVisionRange(0.7f);

            // 增加隐形单位效果
            EnhanceStealthUnits(1.3f);

            // 设置浓雾环境
            SetAmbientLighting(new Color(0.8f, 0.8f, 0.9f), 0.08f);
        }

        protected override void UpdateEnvironmentalEffects(float deltaTime)
        {
            // 雾气效果通常是持续的
        }

        protected override void RemoveEnvironmentalEffects()
        {
            // 恢复视野范围
            ModifyVisionRange(1.0f);

            // 恢复隐形单位效果
            EnhanceStealthUnits(1.0f);

            // 恢复环境效果
            SetAmbientLighting(Color.white, 0f);
        }

        private void ModifyVisionRange(float multiplier)
        {
            TD_RTS.Core.EventBus.Publish(new WeatherVisionEffectEvent
            {
                effectType = WeatherType.Fog,
                visionMultiplier = multiplier
            });
        }

        private void EnhanceStealthUnits(float multiplier)
        {
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.hasStealth)
                {
                    TD_RTS.Core.EventBus.Publish(new WeatherStealthEffectEvent
                    {
                        unitId = unit.id,
                        effectType = WeatherType.Fog,
                        stealthMultiplier = multiplier
                    });
                }
            }
        }

        private void SetAmbientLighting(Color color, float fogDensity)
        {
            RenderSettings.ambientLight = color;
            RenderSettings.fog = (fogDensity > 0f);
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = color;
        }
    }
}
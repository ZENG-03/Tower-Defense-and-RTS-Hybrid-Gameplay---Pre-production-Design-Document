using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 天气事件处理器
    /// 处理天气效果对游戏实体的具体影响
    /// </summary>
    public class WeatherEventHandler : MonoBehaviour
    {
        // 实体效果缓存
        private Dictionary<string, WeatherEntityEffect> activeEntityEffects =
            new Dictionary<string, WeatherEntityEffect>();

        private void OnEnable()
        {
            // 订阅天气相关事件
            SubscribeToWeatherEvents();
        }

        private void OnDisable()
        {
            // 取消订阅事件
            UnsubscribeFromWeatherEvents();

            // 清理所有效果
            ClearAllEffects();
        }

        private void Update()
        {
            // 更新实体效果
            UpdateEntityEffects();
        }

        /// <summary>
        /// 订阅天气事件
        /// </summary>
        private void SubscribeToWeatherEvents()
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Subscribe<WeatherBuildingEffectEvent>(OnWeatherBuildingEffect);
                EventBus.Instance.Subscribe<WeatherUnitEffectEvent>(OnWeatherUnitEffect);
                EventBus.Instance.Subscribe<WeatherResourceEffectEvent>(OnWeatherResourceEffect);
                EventBus.Instance.Subscribe<WeatherVisionEffectEvent>(OnWeatherVisionEffect);
                EventBus.Instance.Subscribe<WeatherStealthEffectEvent>(OnWeatherStealthEffect);
                EventBus.Instance.Subscribe<WeatherDamageEffectEvent>(OnWeatherDamageEffect);
                EventBus.Instance.Subscribe<WeatherLightningStrikeEvent>(OnWeatherLightningStrike);
                EventBus.Instance.Subscribe<WeatherParalyzeEffectEvent>(OnWeatherParalyzeEffect);
                EventBus.Instance.Subscribe<WeatherResourceDropEvent>(OnWeatherResourceDrop);
                EventBus.Instance.Subscribe<WeatherMeteorStrikeEvent>(OnWeatherMeteorStrike);
            }
        }

        /// <summary>
        /// 取消订阅天气事件
        /// </summary>
        private void UnsubscribeFromWeatherEvents()
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Unsubscribe<WeatherBuildingEffectEvent>(OnWeatherBuildingEffect);
                EventBus.Instance.Unsubscribe<WeatherUnitEffectEvent>(OnWeatherUnitEffect);
                EventBus.Instance.Unsubscribe<WeatherResourceEffectEvent>(OnWeatherResourceEffect);
                EventBus.Instance.Unsubscribe<WeatherVisionEffectEvent>(OnWeatherVisionEffect);
                EventBus.Instance.Unsubscribe<WeatherStealthEffectEvent>(OnWeatherStealthEffect);
                EventBus.Instance.Unsubscribe<WeatherDamageEffectEvent>(OnWeatherDamageEffect);
                EventBus.Instance.Unsubscribe<WeatherLightningStrikeEvent>(OnWeatherLightningStrike);
                EventBus.Instance.Unsubscribe<WeatherParalyzeEffectEvent>(OnWeatherParalyzeEffect);
                EventBus.Instance.Unsubscribe<WeatherResourceDropEvent>(OnWeatherResourceDrop);
                EventBus.Instance.Unsubscribe<WeatherMeteorStrikeEvent>(OnWeatherMeteorStrike);
            }
        }

        /// <summary>
        /// 更新实体效果
        /// </summary>
        private void UpdateEntityEffects()
        {
            // 更新持续效果
            List<string> completedEffects = new List<string>();

            foreach (var kvp in activeEntityEffects)
            {
                kvp.Value.UpdateEffect(Time.deltaTime);
                if (kvp.Value.IsCompleted())
                {
                    completedEffects.Add(kvp.Key);
                }
            }

            // 移除完成的效果
            foreach (string effectId in completedEffects)
            {
                activeEntityEffects[effectId].RemoveEffect();
                activeEntityEffects.Remove(effectId);
            }
        }

        /// <summary>
        /// 处理建筑天气效果
        /// </summary>
        private void OnWeatherBuildingEffect(WeatherBuildingEffectEvent evt)
        {
            Building building = BuildingManager.GetBuildingById(evt.buildingId);
            if (building == null) return;

            // 应用攻击速度效果
            if (evt.attackSpeedMultiplier != 1.0f)
            {
                ApplyBuildingAttackSpeedEffect(building, evt.attackSpeedMultiplier);
            }
        }

        /// <summary>
        /// 处理单位天气效果
        /// </summary>
        private void OnWeatherUnitEffect(WeatherUnitEffectEvent evt)
        {
            Unit unit = UnitManager.GetUnitById(evt.unitId);
            if (unit == null) return;

            // 应用移动速度效果
            if (evt.moveSpeedMultiplier != 1.0f)
            {
                ApplyUnitMoveSpeedEffect(unit, evt.moveSpeedMultiplier);
            }
        }

        /// <summary>
        /// 处理资源天气效果
        /// </summary>
        private void OnWeatherResourceEffect(WeatherResourceEffectEvent evt)
        {
            if (ResourceManager.Instance != null)
            {
                // 修改资源收入倍数
                // 这里需要扩展ResourceManager来支持临时收入倍数
                Debug.Log($"WeatherSystem: 资源收入倍数变为 {evt.incomeMultiplier}");
            }
        }

        /// <summary>
        /// 处理视野天气效果
        /// </summary>
        private void OnWeatherVisionEffect(WeatherVisionEffectEvent evt)
        {
            // 影响所有单位的视野范围
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null)
                {
                    ApplyUnitVisionEffect(unit, evt.visionMultiplier);
                }
            }

            // 影响玩家的全局视野
            ApplyGlobalVisionEffect(evt.visionMultiplier);

            Debug.Log($"WeatherSystem: 视野倍数变为 {evt.visionMultiplier}");
        }

        /// <summary>
        /// 处理隐形天气效果
        /// </summary>
        private void OnWeatherStealthEffect(WeatherStealthEffectEvent evt)
        {
            Unit unit = UnitManager.GetUnitById(evt.unitId);
            if (unit == null) return;

            ApplyUnitStealthEffect(unit, evt.stealthMultiplier);
        }

        /// <summary>
        /// 处理伤害天气效果
        /// </summary>
        private void OnWeatherDamageEffect(WeatherDamageEffectEvent evt)
        {
            // 对所有单位造成持续伤害
            foreach (var unit in UnitManager.GetAllUnits())
            {
                if (unit != null && unit.IsAlive())
                {
                    ApplyDamageOverTime(unit, evt.damagePerSecond * Time.deltaTime);
                }
            }
        }

        /// <summary>
        /// 处理雷电打击事件
        /// </summary>
        private void OnWeatherLightningStrike(WeatherLightningStrikeEvent evt)
        {
            Building building = BuildingManager.GetBuildingById(evt.buildingId);
            if (building != null)
            {
                ApplyLightningDamage(building, evt.damage);
            }
        }

        /// <summary>
        /// 处理瘫痪效果
        /// </summary>
        private void OnWeatherParalyzeEffect(WeatherParalyzeEffectEvent evt)
        {
            Unit unit = UnitManager.GetUnitById(evt.unitId);
            if (unit == null) return;

            if (evt.isParalyzed)
            {
                ApplyParalyzeEffect(unit, evt.duration);
            }
            else
            {
                RemoveParalyzeEffect(unit);
            }
        }

        /// <summary>
        /// 处理资源掉落事件
        /// </summary>
        private void OnWeatherResourceDrop(WeatherResourceDropEvent evt)
        {
            // 在指定位置创建资源包
            CreateResourcePickup(evt.position, evt.goldAmount, evt.techAmount);
        }

        /// <summary>
        /// 处理流星打击事件
        /// </summary>
        private void OnWeatherMeteorStrike(WeatherMeteorStrikeEvent evt)
        {
            // 在指定位置造成范围伤害
            ApplyAreaDamage(evt.position, evt.damage, evt.radius);
        }

        #region 效果应用方法

        /// <summary>
        /// 应用建筑攻击速度效果
        /// </summary>
        private void ApplyBuildingAttackSpeedEffect(Building building, float multiplier)
        {
            string effectId = $"building_{building.id}_attackspeed";

            if (activeEntityEffects.ContainsKey(effectId))
            {
                activeEntityEffects[effectId].RemoveEffect();
            }

            activeEntityEffects[effectId] = new WeatherBuildingEffect(building, "attack_speed", multiplier);
            activeEntityEffects[effectId].ApplyEffect();
        }

        /// <summary>
        /// 应用单位移动速度效果
        /// </summary>
        private void ApplyUnitMoveSpeedEffect(Unit unit, float multiplier)
        {
            string effectId = $"unit_{unit.id}_movespeed";

            if (activeEntityEffects.ContainsKey(effectId))
            {
                activeEntityEffects[effectId].RemoveEffect();
            }

            activeEntityEffects[effectId] = new WeatherUnitEffect(unit, "move_speed", multiplier);
            activeEntityEffects[effectId].ApplyEffect();
        }

        /// <summary>
        /// 应用单位视野效果
        /// </summary>
        private void ApplyUnitVisionEffect(Unit unit, float multiplier)
        {
            string effectId = $"unit_{unit.id}_vision";

            if (activeEntityEffects.ContainsKey(effectId))
            {
                activeEntityEffects[effectId].RemoveEffect();
            }

            activeEntityEffects[effectId] = new WeatherUnitEffect(unit, "vision_range", multiplier);
            activeEntityEffects[effectId].ApplyEffect();
        }

        /// <summary>
        /// 应用全局视野效果
        /// </summary>
        private void ApplyGlobalVisionEffect(float multiplier)
        {
            // 这里可以影响迷雾系统或全局视野设置
            // 暂时通过事件通知UI或其他系统
            EventBus.Publish(new GlobalVisionChangedEvent { visionMultiplier = multiplier });
        }

        /// <summary>
        /// 应用单位隐形效果
        /// </summary>
        private void ApplyUnitStealthEffect(Unit unit, float multiplier)
        {
            string effectId = $"unit_{unit.id}_stealth";

            if (activeEntityEffects.ContainsKey(effectId))
            {
                activeEntityEffects[effectId].RemoveEffect();
            }

            activeEntityEffects[effectId] = new WeatherUnitEffect(unit, "stealth", multiplier);
            activeEntityEffects[effectId].ApplyEffect();
        }

        /// <summary>
        /// 应用持续伤害
        /// </summary>
        private void ApplyDamageOverTime(Unit unit, float damage)
        {
            if (unit.IsAlive())
            {
                unit.TakeDamage(damage, null); // null表示环境伤害
            }
        }

        /// <summary>
        /// 应用雷电伤害
        /// </summary>
        private void ApplyLightningDamage(Building building, float damage)
        {
            // 建筑受到雷电伤害
            building.TakeDamage(damage);

            // 创建雷电特效
            CreateLightningEffect(building.transform.position);
        }

        /// <summary>
        /// 应用瘫痪效果
        /// </summary>
        private void ApplyParalyzeEffect(Unit unit, float duration)
        {
            string effectId = $"unit_{unit.id}_paralyze";

            if (activeEntityEffects.ContainsKey(effectId))
            {
                activeEntityEffects[effectId].RemoveEffect();
            }

            activeEntityEffects[effectId] = new WeatherUnitEffect(unit, "paralyze", 0f, duration);
            activeEntityEffects[effectId].ApplyEffect();
        }

        /// <summary>
        /// 移除瘫痪效果
        /// </summary>
        private void RemoveParalyzeEffect(Unit unit)
        {
            string effectId = $"unit_{unit.id}_paralyze";

            if (activeEntityEffects.ContainsKey(effectId))
            {
                activeEntityEffects[effectId].RemoveEffect();
                activeEntityEffects.Remove(effectId);
            }
        }

        /// <summary>
        /// 创建资源拾取物
        /// </summary>
        private void CreateResourcePickup(Vector3 position, int goldAmount, int techAmount)
        {
            // 创建资源包对象
            GameObject resourceObj = new GameObject("WeatherResourcePickup");
            resourceObj.transform.position = position;

            // 添加资源拾取组件（需要实现ResourcePickup脚本）
            var pickup = resourceObj.AddComponent<ResourcePickup>();
            pickup.Initialize(goldAmount, techAmount);

            // 添加视觉效果
            CreateResourcePickupEffect(resourceObj);
        }

        /// <summary>
        /// 应用范围伤害
        /// </summary>
        private void ApplyAreaDamage(Vector3 position, float damage, float radius)
        {
            // 查找范围内的所有单位
            Collider[] colliders = Physics.OverlapSphere(position, radius);

            foreach (var collider in colliders)
            {
                Unit unit = collider.GetComponent<Unit>();
                if (unit != null && unit.IsAlive())
                {
                    unit.TakeDamage(damage, null);

                    // 创建爆炸效果
                    CreateExplosionEffect(collider.transform.position);
                }
            }
        }

        #endregion

        #region 特效创建方法

        /// <summary>
        /// 创建雷电特效
        /// </summary>
        private void CreateLightningEffect(Vector3 position)
        {
            // 创建雷电打击特效
            GameObject lightningObj = new GameObject("LightningStrike");
            lightningObj.transform.position = position;

            // 添加粒子系统或其他视觉效果
            var particleSystem = lightningObj.AddComponent<ParticleSystem>();
            // 配置粒子系统...

            // 自动销毁
            Destroy(lightningObj, 2f);
        }

        /// <summary>
        /// 创建资源拾取特效
        /// </summary>
        private void CreateResourcePickupEffect(GameObject resourceObj)
        {
            // 添加发光效果或动画
            var light = resourceObj.AddComponent<Light>();
            light.color = Color.yellow;
            light.intensity = 2f;
            light.range = 5f;

            // 添加旋转动画
            var rotator = resourceObj.AddComponent<Rotator>();
            rotator.rotationSpeed = 90f;
        }

        /// <summary>
        /// 创建爆炸特效
        /// </summary>
        private void CreateExplosionEffect(Vector3 position)
        {
            GameObject explosionObj = new GameObject("MeteorExplosion");
            explosionObj.transform.position = position;

            // 添加粒子系统
            var particleSystem = explosionObj.AddComponent<ParticleSystem>();
            // 配置爆炸粒子...

            // 播放音效
            var audioSource = explosionObj.AddComponent<AudioSource>();
            // 设置爆炸音效...

            Destroy(explosionObj, 3f);
        }

        #endregion

        /// <summary>
        /// 清理所有效果
        /// </summary>
        private void ClearAllEffects()
        {
            foreach (var effect in activeEntityEffects.Values)
            {
                effect.RemoveEffect();
            }
            activeEntityEffects.Clear();
        }
    }

    /// <summary>
    /// 天气实体效果基类
    /// </summary>
    public abstract class WeatherEntityEffect
    {
        protected object targetEntity;
        protected string effectType;
        protected float effectValue;
        protected float duration;
        protected float elapsedTime;
        protected bool isActive = false;

        public WeatherEntityEffect(object target, string effectType, float effectValue, float duration = 0f)
        {
            this.targetEntity = target;
            this.effectType = effectType;
            this.effectValue = effectValue;
            this.duration = duration;
        }

        /// <summary>
        /// 应用效果
        /// </summary>
        public virtual void ApplyEffect()
        {
            isActive = true;
            elapsedTime = 0f;
            OnEffectApplied();
        }

        /// <summary>
        /// 更新效果
        /// </summary>
        public virtual void UpdateEffect(float deltaTime)
        {
            if (!isActive) return;

            elapsedTime += deltaTime;

            if (duration > 0f && elapsedTime >= duration)
            {
                RemoveEffect();
            }
        }

        /// <summary>
        /// 移除效果
        /// </summary>
        public virtual void RemoveEffect()
        {
            if (!isActive) return;

            isActive = false;
            OnEffectRemoved();
        }

        /// <summary>
        /// 检查效果是否完成
        /// </summary>
        public bool IsCompleted()
        {
            return duration > 0f && elapsedTime >= duration;
        }

        /// <summary>
        /// 效果应用时的处理（子类实现）
        /// </summary>
        protected abstract void OnEffectApplied();

        /// <summary>
        /// 效果移除时的处理（子类实现）
        /// </summary>
        protected abstract void OnEffectRemoved();
    }

    /// <summary>
    /// 建筑天气效果
    /// </summary>
    public class WeatherBuildingEffect : WeatherEntityEffect
    {
        public WeatherBuildingEffect(Building building, string effectType, float effectValue, float duration = 0f)
            : base(building, effectType, effectValue, duration) { }

        protected override void OnEffectApplied()
        {
            Building building = (Building)targetEntity;
            if (building == null) return;

            switch (effectType)
            {
                case "attack_speed":
                    // 存储原始攻击速度并应用倍数
                    // 这里需要建筑类支持攻击速度修改
                    Debug.Log($"WeatherEffect: 建筑 {building.id} 攻击速度变为 {effectValue}");
                    break;
            }
        }

        protected override void OnEffectRemoved()
        {
            Building building = (Building)targetEntity;
            if (building == null) return;

            switch (effectType)
            {
                case "attack_speed":
                    // 恢复原始攻击速度
                    Debug.Log($"WeatherEffect: 建筑 {building.id} 攻击速度恢复正常");
                    break;
            }
        }
    }

    /// <summary>
    /// 单位天气效果
    /// </summary>
    public class WeatherUnitEffect : WeatherEntityEffect
    {
        public WeatherUnitEffect(Unit unit, string effectType, float effectValue, float duration = 0f)
            : base(unit, effectType, effectValue, duration) { }

        protected override void OnEffectApplied()
        {
            Unit unit = (Unit)targetEntity;
            if (unit == null) return;

            switch (effectType)
            {
                case "move_speed":
                    // 应用移动速度倍数
                    unit.ModifyMoveSpeed(effectValue);
                    Debug.Log($"WeatherEffect: 单位 {unit.id} 移动速度变为 {effectValue}");
                    break;
                case "vision_range":
                    // 应用视野范围倍数
                    unit.ModifyVisionRange(effectValue);
                    Debug.Log($"WeatherEffect: 单位 {unit.id} 视野范围变为 {effectValue}");
                    break;
                case "stealth":
                    // 应用隐形倍数
                    unit.ModifyStealth(effectValue);
                    Debug.Log($"WeatherEffect: 单位 {unit.id} 隐形效果变为 {effectValue}");
                    break;
                case "paralyze":
                    // 瘫痪单位
                    unit.SetParalyzed(true);
                    Debug.Log($"WeatherEffect: 单位 {unit.id} 被瘫痪 {duration} 秒");
                    break;
            }
        }

        protected override void OnEffectRemoved()
        {
            Unit unit = (Unit)targetEntity;
            if (unit == null) return;

            switch (effectType)
            {
                case "move_speed":
                    unit.ModifyMoveSpeed(1.0f);
                    break;
                case "vision_range":
                    unit.ModifyVisionRange(1.0f);
                    break;
                case "stealth":
                    unit.ModifyStealth(1.0f);
                    break;
                case "paralyze":
                    unit.SetParalyzed(false);
                    break;
            }
        }
    }

    // 天气事件类定义
    public class WeatherBuildingEffectEvent
    {
        public string buildingId;
        public WeatherType effectType;
        public float attackSpeedMultiplier = 1.0f;
    }

    public class WeatherUnitEffectEvent
    {
        public string unitId;
        public WeatherType effectType;
        public float moveSpeedMultiplier = 1.0f;
    }

    public class WeatherResourceEffectEvent
    {
        public WeatherType effectType;
        public float incomeMultiplier = 1.0f;
    }

    public class WeatherVisionEffectEvent
    {
        public WeatherType effectType;
        public float visionMultiplier = 1.0f;
    }

    public class WeatherStealthEffectEvent
    {
        public string unitId;
        public WeatherType effectType;
        public float stealthMultiplier = 1.0f;
    }

    public class WeatherDamageEffectEvent
    {
        public WeatherType effectType;
        public float damagePerSecond = 0f;
    }

    public class WeatherLightningStrikeEvent
    {
        public string buildingId;
        public float damage;
    }

    public class WeatherParalyzeEffectEvent
    {
        public string unitId;
        public WeatherType effectType;
        public bool isParalyzed;
        public float duration;
    }

    public class WeatherResourceDropEvent
    {
        public Vector3 position;
        public int goldAmount;
        public int techAmount;
    }

    public class WeatherMeteorStrikeEvent
    {
        public Vector3 position;
        public float damage;
        public float radius;
    }

    public class GlobalVisionChangedEvent
    {
        public float visionMultiplier;
    }
}
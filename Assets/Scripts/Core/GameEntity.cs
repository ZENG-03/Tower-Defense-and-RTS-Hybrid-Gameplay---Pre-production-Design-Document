// 文件: Assets/Scripts/Core/GameEntity.cs
// 说明: 游戏世界中所有实体的基类（GameEntity），定义生命值、归属和出生/销毁事件分发。
// 目的: 提供统一的生命值/死亡处理和事件广播契约（EntitySpawned / EntityDestroyed），供上层系统（AI/UI/统计）订阅。
// 注意: 子类可重写 TakeDamage/Die 以实现自定义死亡/掉落逻辑；事件通过 EventBus 发布，订阅方需处理线程安全与取消订阅。

using UnityEngine;

namespace TD_RTS.Core
{
    public abstract class GameEntity : MonoBehaviour
    {
        public enum Owner { Neutral, Player, AI }

        [Header("Entity")]
        public string entityId;
        public Owner owner = Owner.Neutral;

        [Header("Stats")]
        public float maxHealth = 100f;
        public float currentHealth = 100f;

        public virtual void Awake()
        {
            // 在 Awake 中初始化生命值，确保在 Start 前为订阅者提供正确状态
            currentHealth = maxHealth;
        }

        public virtual void Start()
        {
            // 发布实体生成事件，订阅方可在收到事件后执行注册/统计/展示等逻辑
            EventBus.Publish(new EntitySpawned { Entity = this });
        }

        public virtual void OnDestroy()
        {
            // 发布销毁事件，订阅方应在场景卸载或实体销毁时处理清理
            EventBus.Publish(new EntityDestroyed { Entity = this });
        }

        /// <summary>
        /// 受到伤害处理
        /// 输入: amount >= 0
        /// 行为: 扣减生命值、检测死亡并调用 Die()
        /// 注意: 子类可覆盖此方法添加护盾/伤害吸收/伤害类型处理
        /// </summary>
        public virtual void TakeDamage(float amount)
        {
            if (amount <= 0f) return;
            currentHealth -= amount;
            currentHealth = Mathf.Max(0f, currentHealth);
            if (currentHealth == 0f)
            {
                Die();
            }
        }

        /// <summary>
        /// 默认死亡行为：销毁 GameObject
        /// 子类可覆盖以实现爆炸、掉落、复活等逻辑
        /// </summary>
        protected virtual void Die()
        {
            // default destroy behaviour
            Destroy(gameObject);
        }
    }
}

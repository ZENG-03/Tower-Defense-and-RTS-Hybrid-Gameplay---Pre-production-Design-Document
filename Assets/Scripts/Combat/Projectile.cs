using UnityEngine;
using TD_RTS.Core;

namespace Game.Combat
{
    /// <summary>
    /// 旧版投射物包装器（已弃用）：请使用 TD_RTS.Core.Projectile 或 ProjectilePool。
    /// 保留该类用于兼容旧 Prefab / 代码引用，启动后会自动改用核心实现并销毁自身或移除脚本。
    /// </summary>
    [System.Obsolete("旧版 Combat.Projectile：请迁移至 TD_RTS.Core.Projectile / ProjectilePool")]
    public class Projectile : MonoBehaviour
    {
        [Header("基础配置（兼容）")]
        [Tooltip("速度（仅作为默认传递给核心投射物的回退值）")] public float speed = 10f;
        [Tooltip("伤害（传递到核心投射物）")] public float damage = 10f;
        [Tooltip("目标 Transform（外部可在实例化后赋值）")] public Transform target;

        [Header("视觉可选项（兼容占位，不再主动实例化）")]
        public TrailRenderer trailPrefab;
        public GameObject impactVFXPrefab;
        public string impactMessageKey = "impact_default";

        private bool initialized = false;

        void Start()
        {
            if (initialized) return;

            // 如果存在全局池，直接通过池生成核心投射物并销毁包装 GameObject
            if (ProjectilePool.Instance != null && target != null)
            {
                int dmg = Mathf.RoundToInt(damage);
                float life = (CombatSystem.Instance != null) ? CombatSystem.Instance.projectileLifetime : 5f;
                float spd = (CombatSystem.Instance != null) ? CombatSystem.Instance.projectileSpeed : speed;
                ProjectilePool.Instance.SpawnProjectile(transform.position, target, dmg, spd, life, null);
                Destroy(gameObject); // 直接销毁整个包装容器
                return;
            }

            // 否则在当前对象上挂载/获取核心投射物脚本
            var coreProj = GetComponent<TD_RTS.Core.Projectile>();
            if (coreProj == null)
            {
                coreProj = gameObject.AddComponent<TD_RTS.Core.Projectile>();
            }

            // 推测所属单位（向上查找第一个 Unit 或 Core.Unit）
            TD_RTS.Core.Unit owner = GetComponentInParent<TD_RTS.Core.Unit>();
            if (owner == null)
            {
                var legacy = GetComponentInParent<Unit>();
                if (legacy != null) owner = legacy.GetComponent<TD_RTS.Core.Unit>();
            }

            int dmgInt = Mathf.RoundToInt(damage);
            float lifeTime = (CombatSystem.Instance != null) ? CombatSystem.Instance.projectileLifetime : 5f;
            float projSpeed = (CombatSystem.Instance != null) ? CombatSystem.Instance.projectileSpeed : speed;

            coreProj.Initialize(target, dmgInt, projSpeed, lifeTime, owner);
            initialized = true;

            // 移除本包装组件自身，保留 GameObject 与核心脚本
            Destroy(this);
        }

        // Update 留空（逻辑已由核心脚本接管）
    }
}

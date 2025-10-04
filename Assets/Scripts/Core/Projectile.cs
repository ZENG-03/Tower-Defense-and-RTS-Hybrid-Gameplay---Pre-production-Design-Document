using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 简单的投射物行为（支持池化回收、追踪、范围伤害、穿透与重定向）
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        // 运行时目标（Transform 而不是 Unit，便于跟随移动）
        Transform target;
        int damage;              // 基础伤害
        float speed;             // 飞行速度
        float lifetime;          // 生命周期
        Unit owner;              // 发射者
        float timer = 0f;        // 存活计时

        bool initialized = false;      // 是否已初始化
        bool isPooledInstance = false; // 是否来自对象池（决定回收方式）

        // 弹道属性
        bool isHoming = false;      // 是否追踪
        bool hasAreaDamage = false; // 是否范围伤害
        float areaRadius = 0f;      // 范围半径
        int remainingPenetration = 0; // 剩余穿透次数
        float damageFalloff = 1f;     // 伤害衰减系数（范围伤害时按中心->边缘线性衰减 * damageFalloff）
        float retargetRadius = 0f;    // 穿透后重定向搜索半径（>0 启用）

        /// <summary>
        /// 初始化投射物。
        /// </summary>
        /// <param name="target">目标 Transform</param>
        /// <param name="damage">伤害（整型）</param>
        /// <param name="speed">飞行速度</param>
        /// <param name="lifetime">生命周期（秒）</param>
        /// <param name="owner">所属单位（用于阵营判定/事件）</param>
        /// <param name="pooled">是否来自对象池</param>
        /// <param name="homing">是否追踪</param>
        /// <param name="area">是否范围伤害</param>
        /// <param name="areaR">范围半径</param>
        /// <param name="penetration">穿透次数（命中后还能继续飞行次数）</param>
        /// <param name="falloff">范围伤害衰减系数</param>
        /// <param name="retargetR">穿透后重定向搜索半径</param>
        public void Initialize(Transform target, int damage, float speed, float lifetime, Unit owner, bool pooled = false,
            bool homing = true, bool area = false, float areaR = 0f, int penetration = 0, float falloff = 1f, float retargetR = 0f)
        {
            this.target = target;
            this.damage = damage;
            this.speed = speed;
            this.lifetime = lifetime;
            this.owner = owner;
            this.timer = 0f;
            initialized = true;
            isPooledInstance = pooled;

            isHoming = homing;
            hasAreaDamage = area;
            areaRadius = areaR;
            remainingPenetration = penetration;
            damageFalloff = Mathf.Max(0f, falloff);
            retargetRadius = Mathf.Max(0f, retargetR);

            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
        }

        void Update()
        {
            if (!initialized) return;

            timer += Time.deltaTime;
            if (timer >= lifetime)
            {
                ReturnToPool();
                return;
            }

            if (target == null)
            {
                // 没有目标：沿当前 forward 方向继续直线飞行
                transform.position += transform.forward * speed * Time.deltaTime;
                return;
            }

            Vector3 dir = (target.position - transform.position).normalized;
            if (isHoming)
            {
                // 平滑朝向目标
                Quaternion look = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 10f);
            }

            transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, target.position) < 0.25f)
            {
                ApplyHit();
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!initialized) return;
            if (other == null) return;

            var unit = other.GetComponent<Unit>() ?? other.GetComponentInParent<Unit>();
            if (unit != null && unit.transform == target)
            {
                ApplyHit();
            }
        }

        /// <summary>
        /// 处理命中（范围 or 单体 + 穿透与重定向）
        /// </summary>
        void ApplyHit()
        {
            if (target == null)
            {
                ReturnToPool();
                return;
            }

            if (hasAreaDamage && areaRadius > 0f)
            {
                Collider[] hits = Physics.OverlapSphere(transform.position, areaRadius);
                foreach (var hit in hits)
                {
                    var u = hit.GetComponent<Unit>() ?? hit.GetComponentInParent<Unit>();
                    if (u == null) continue;
                    if (owner != null && u.owner == owner.owner) continue; // 友军忽略

                    float dist = Vector3.Distance(transform.position, u.transform.position);
                    float ratio = Mathf.Clamp01(1f - (dist / areaRadius));
                    float dmg = damage * ratio * damageFalloff;
                    u.TakeDamage(Mathf.RoundToInt(dmg));
                    EventBus.Publish(new UnitAttacked { Attacker = owner, Target = u, Damage = Mathf.RoundToInt(dmg) });
                    if (u.currentHealth <= 0) EventBus.Publish(new UnitKilled { Killer = owner, Victim = u });
                }

                if (ProjectilePool.Instance != null) ProjectilePool.Instance.SpawnVFX(transform.position);
                ReturnToPool();
                return;
            }

            // 单体命中
            var unitHit = target.GetComponent<Unit>() ?? target.GetComponentInParent<Unit>();
            if (unitHit != null)
            {
                unitHit.TakeDamage(damage);
                EventBus.Publish(new UnitAttacked { Attacker = owner, Target = unitHit, Damage = damage });
                if (unitHit.currentHealth <= 0) EventBus.Publish(new UnitKilled { Killer = owner, Victim = unitHit });
            }

            if (ProjectilePool.Instance != null) ProjectilePool.Instance.SpawnVFX(transform.position);

            // 穿透逻辑：还有剩余穿透次数 -> 递减并尝试重定向
            if (remainingPenetration > 0)
            {
                remainingPenetration--;
                if (retargetRadius > 0f)
                {
                    TryRetarget();
                }
                // 若成功重定向或未找到目标都继续飞行（后者沿 forward）
                return;
            }

            ReturnToPool();
        }

        /// <summary>
        /// 穿透后尝试在 retargetRadius 搜索新的最近敌对单位设置为 target
        /// </summary>
        void TryRetarget()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, retargetRadius);
            float bestDist = float.MaxValue;
            Transform best = null;
            foreach (var hit in hits)
            {
                var u = hit.GetComponent<Unit>() ?? hit.GetComponentInParent<Unit>();
                if (u == null) continue;
                if (owner != null && u.owner == owner.owner) continue; // 友军排除

                float d = Vector3.Distance(transform.position, u.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = u.transform;
                }
            }
            if (best != null)
            {
                target = best; // 新目标
                if (!isHoming)
                {
                    // 若原本不是追踪弹，为了重定向补一次朝向调整
                    transform.forward = (best.position - transform.position).normalized;
                }
            }
            else
            {
                // 未找到新目标：清空 target，沿当前 forward 直线飞行直到超时或再次触发碰撞
                target = null;
            }
        }

        /// <summary>
        /// 回收/销毁投射物
        /// </summary>
        void ReturnToPool()
        {
            initialized = false;
            timer = 0f;
            target = null;
            owner = null;
            isHoming = false;
            hasAreaDamage = false;
            areaRadius = 0f;
            remainingPenetration = 0;
            damageFalloff = 1f;
            retargetRadius = 0f;

            if (isPooledInstance && ProjectilePool.Instance != null)
            {
                ProjectilePool.Instance.Release(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}

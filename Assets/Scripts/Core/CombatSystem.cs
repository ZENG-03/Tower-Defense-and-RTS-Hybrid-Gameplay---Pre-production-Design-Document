using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 战斗系统
    /// 负责处理单位之间的战斗逻辑（近战即时伤害、远程弹道使用池化）
    /// </summary>
    public class CombatSystem : MonoBehaviour
    {
        [Header("战斗配置")]
        public float combatRange = 2f;
        public float attackCooldown = 1f;
        public int baseDamage = 10;

        [Header("远程弹道（可配置预制体）")]
        public GameObject projectilePrefab; // 可在场景中指定投射物预制体
        public float projectileSpeed = 8f;
        public float projectileLifetime = 5f;

        [Header("射程判定")]
        [Tooltip("判定为远程单位的最小 attackRange（大于此值视为远程）")]
        public float rangedThreshold = 2f;

        // 单例实例
        public static CombatSystem Instance { get; private set; }

        // 当前活跃的战斗单位列表
        private List<Unit> combatUnits = new List<Unit>();
        // 每个单位的攻击冷却计时器
        private readonly Dictionary<Unit, float> unitAttackTimers = new Dictionary<Unit, float>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            ProcessCombat();
        }

        /// <summary>
        /// 每帧处理战斗逻辑
        /// </summary>
        void ProcessCombat()
        {
            // 刷新战斗单位列表（只包含活着的单位）
            UpdateCombatUnits();

            // 处理每个单位的战斗逻辑
            foreach (var unit in combatUnits)
            {
                if (unit != null && unit.currentHealth > 0)
                {
                    ProcessUnitCombat(unit);
                }
            }
        }

        /// <summary>
        /// 刷新战斗单位缓存
        /// </summary>
        void UpdateCombatUnits()
        {
            combatUnits.Clear();

            if (UnitManager.Instance != null)
            {
                var allUnits = UnitManager.Instance.GetAllUnits();
                if (allUnits != null)
                {
                    foreach (var unit in allUnits)
                    {
                        if (unit != null && unit.currentHealth > 0)
                        {
                            combatUnits.Add(unit);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 处理单个单位的战斗行为：查找目标、移动到射程或攻击
        /// </summary>
        void ProcessUnitCombat(Unit unit)
        {
            if (unit == null) return;

            // 找到最近的敌人作为目标
            var target = FindNearestEnemy(unit);

            if (target == null) return;

            // 若目标在攻击范围外，命令单位移动到目标位置
            float dist = Vector3.Distance(unit.transform.position, target.transform.position);
            if (dist > unit.attackRange)
            {
                unit.SetTarget(target.transform.position);
                return;
            }

            // 在攻击范围内，处理攻击冷却与实际攻击
            if (!unitAttackTimers.ContainsKey(unit)) unitAttackTimers[unit] = 0f;
            unitAttackTimers[unit] -= Time.deltaTime;
            if (unitAttackTimers[unit] <= 0f)
            {
                bool attacked = AttackTarget(unit, target);
                if (attacked)
                {
                    unitAttackTimers[unit] = attackCooldown;
                }
            }
        }

        /// <summary>
        /// 查找最近的敌人单位
        /// </summary>
        Unit FindNearestEnemy(Unit unit)
        {
            Unit nearestEnemy = null;
            float nearestDistance = float.MaxValue;

            foreach (var otherUnit in combatUnits)
            {
                if (otherUnit == null) continue;
                if (otherUnit.owner == unit.owner) continue; // 排除友军
                if (otherUnit.currentHealth <= 0) continue; // 排除死亡单位

                float distance = Vector3.Distance(unit.transform.position, otherUnit.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestEnemy = otherUnit;
                }
            }

            return nearestEnemy;
        }

        /// <summary>
        /// 对目标发起攻击，返回是否成功发起攻击
        /// 包含近战直接伤害和远程弹道发射
        /// </summary>
        bool AttackTarget(Unit attacker, Unit target)
        {
            if (attacker == null || target == null) return false;

            // 计算伤害值
            int damage = CalculateDamage(attacker, target);

            // 触发日志与事件（防空）
            Debug.Log($"{attacker.unitType} 攻击 {target.unitType}，造成 {damage} 点伤害");

            // 根据单位是否为远程决定处理方式
            if (attacker.IsRanged() || attacker.attackRange > rangedThreshold)
            {
                // 远程：发射弹道（优先使用弹道池）
                SpawnProjectile(attacker, target, damage);
                // 触发攻击事件（远程发射仍视为一次攻击行为）
                EventBus.Publish(new UnitAttacked { Attacker = attacker, Target = target, Damage = damage });
                return true;
            }
            else
            {
                // 近战：直接应用伤害并触发事件
                target.TakeDamage(damage);

                // 如果目标被击杀，触发击杀事件
                if (target.currentHealth <= 0)
                {
                    EventBus.Publish(new UnitKilled { Killer = attacker, Victim = target });
                }

                EventBus.Publish(new UnitAttacked { Attacker = attacker, Target = target, Damage = damage });
                return true;
            }
        }

        /// <summary>
        /// 生成或复用投射物来命中目标
        /// 优先尝试使用 ProjectilePool，如果不存在则创建新的物体
        /// </summary>
        void SpawnProjectile(Unit attacker, Unit target, int damage)
        {
            if (attacker == null || target == null) return;

            // 如果存在池则使用池
            if (ProjectilePool.Instance != null)
            {
                ProjectilePool.Instance.SpawnProjectile(attacker.transform.position + Vector3.up * 0.5f,
                    target.transform, damage, projectileSpeed, projectileLifetime, attacker);
                return;
            }

            // 否则动态创建投射物
            GameObject projGO = null;
            if (projectilePrefab != null)
            {
                projGO = Instantiate(projectilePrefab, attacker.transform.position + Vector3.up * 0.5f, Quaternion.identity);
            }
            else
            {
                // 回退：创建一个小球作为临时投射物
                projGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projGO.transform.position = attacker.transform.position + Vector3.up * 0.5f;
                var col = projGO.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
            }

            // 尝试设置投射物所在层，改善选择/碰撞行为
            try
            {
                projGO.layer = GameLayers.Unit; // 兼容旧版 GameLayers
            }
            catch
            {
                // 忽略设置层的任何异常
            }

            var proj = projGO.AddComponent<Projectile>();
            proj.Initialize(target.transform, damage, projectileSpeed, projectileLifetime, attacker);
        }

        /// <summary>
        /// 计算攻击者对目标造成的最终伤害（包含类型克制和地形修正）
        /// </summary>
        int CalculateDamage(Unit attacker, Unit target)
        {
            if (attacker == null || target == null) return 0;

            int baseDmg = Mathf.Max(1, attacker.damage);

            // 单位类型克制倍率
            float typeMultiplier = GetTypeMultiplier(attacker.unitClass, target.unitClass);

            // 地形修正
            float terrainMultiplier = 1f;
            if (TerrainManager.Instance != null)
            {
                terrainMultiplier = TerrainManager.Instance.GetTerrainModifier(
                    attacker.transform.position, attacker.unitClass);
            }

            // 计算最终伤害
            int finalDamage = Mathf.RoundToInt(baseDmg * typeMultiplier * terrainMultiplier);
            return Mathf.Max(1, finalDamage); // 最少造成1点伤害
        }

        /// <summary>
        /// 获取单位类型之间的克制倍率（简化实现）
        /// </summary>
        float GetTypeMultiplier(Unit.UnitClass attackerClass, Unit.UnitClass targetClass)
        {
            // 简化的克制关系
            switch (attackerClass)
            {
                case Unit.UnitClass.Infantry:
                    return targetClass == Unit.UnitClass.Support ? 1.2f : 1f;
                case Unit.UnitClass.Armored:
                    return targetClass == Unit.UnitClass.Infantry ? 1.25f : 1f;
                case Unit.UnitClass.Air:
                    return targetClass == Unit.UnitClass.Armored ? 1.3f : 1f;
                case Unit.UnitClass.Support:
                    return targetClass == Unit.UnitClass.Infantry ? 0.9f : 1f;
                default:
                    return 1f;
            }
        }

        /// <summary>
        /// 检查两个单位是否处于战斗判断范围内
        /// </summary>
        bool IsInCombatRange(Unit unit1, Unit unit2)
        {
            if (unit1 == null || unit2 == null) return false;
            return Vector3.Distance(unit1.transform.position, unit2.transform.position) <= combatRange;
        }

        /// <summary>
        /// 获取给定范围内的敌人数
        /// </summary>
        int GetEnemyCountInRange(Unit unit, float range)
        {
            int count = 0;
            if (unit == null) return 0;
            foreach (var otherUnit in combatUnits)
            {
                if (otherUnit != null &&
                    otherUnit.owner != unit.owner &&
                    otherUnit.currentHealth > 0 &&
                    Vector3.Distance(unit.transform.position, otherUnit.transform.position) <= range)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 获取给定范围内的友军数（不包括自身）
        /// </summary>
        int GetAllyCountInRange(Unit unit, float range)
        {
            int count = 0;
            if (unit == null) return 0;
            foreach (var otherUnit in combatUnits)
            {
                if (otherUnit != null &&
                    otherUnit.owner == unit.owner &&
                    otherUnit.currentHealth > 0 &&
                    otherUnit != unit &&
                    Vector3.Distance(unit.transform.position, otherUnit.transform.position) <= range)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 判断单位是否被包围（简化条件：敌人数大于友军的两倍）
        /// </summary>
        bool IsSurrounded(Unit unit)
        {
            if (unit == null) return false;
            int enemyCount = GetEnemyCountInRange(unit, combatRange * 2f);
            int allyCount = GetAllyCountInRange(unit, combatRange * 2f);

            return enemyCount > allyCount * 2; // 若敌人大于友军的2倍则认为被包围
        }

        /// <summary>
        /// 获取单位的威胁等级（0-1）
        /// 基于当前血量、周围敌人数量以及是否被包围
        /// </summary>
        float GetThreatLevel(Unit unit)
        {
            if (unit == null) return 0f;

            float threat = 0f;

            // 基于血量比例：血越低威胁越高
            float healthRatio = (float)unit.currentHealth / Mathf.Max(1, unit.maxHealth);
            threat += (1f - healthRatio) * 0.3f;

            // 基于周围敌人数量
            int enemyCount = GetEnemyCountInRange(unit, combatRange * 1.5f);
            threat += enemyCount * 0.2f;

            // 基于是否被包围
            if (IsSurrounded(unit))
            {
                threat += 0.5f;
            }

            return Mathf.Clamp01(threat);
        }
    }
}

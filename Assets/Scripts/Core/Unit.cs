using System; // 添加以支持 Obsolete
using UnityEngine;

namespace TD_RTS.Core
{
    public class Unit : GameEntity
    {
        // ================== 类型枚举 ==================
        public enum UnitType
        {
            Scout = 0,      // 斥候（原 Infantry，侦察/占领用，低战斗力，高视野）
            Engineer = 1,   // 工程师（占领/维修）
            Tank = 2,       // 中型坦克（重装主战）
            HeavyTank = 3,  // 重型坦克（高防高攻低速）
            LightTank = 4,  // 轻型坦克（标准主力 / 普通战斗单位）
            Fighter = 5,    // 战斗机
            Bomber = 6,     // 轰炸机
        }

        public enum UnitClass
        {
            Infantry, // 步兵类（被装甲克制）
            Armored,  // 装甲类（被空军或反装甲克制）
            Air,      // 空军类（被防空克制）
            Support   // 支援类（功能/辅助）
        }

        [Header("单位基础设置")]
        [Tooltip("单位类型（生产/显示用）")] public UnitType unitType;
        [Tooltip("单位唯一ID（运行时可由管理器分配）")] public int unitId;
        [Tooltip("单位战斗分类（克制关系用）")] public UnitClass unitClass = UnitClass.Infantry;

        // ========== 基础战斗属性 ==========
        [Header("战斗属性")]
        [Tooltip("基础伤害（近战 / 近程计算时使用）")] public int damage = 10;
        [Tooltip("移动速度（米/秒）")] public float moveSpeed = 3f;
        [Tooltip("攻击射程（米）。超过 CombatSystem.rangedThreshold 视为远程单位")] public float attackRange = 1f;

        // ========== 远程投射物定制 ==========
        [Header("投射物设置")]
        [Tooltip("投射物是否追踪目标")] public bool projectileHoming = true;
        [Tooltip("是否为范围伤害")] public bool projectileArea = false;
        [Tooltip("范围伤害半径")] public float projectileAreaRadius = 0f;
        [Tooltip("可额外穿透命中的次数")] public int projectilePenetration = 0;
        [Tooltip("伤害衰减系数（1=线性中心最大边缘0，0=不衰减）")] public float projectileDamageFalloff = 1f;
        [Tooltip("自定义生命周期(秒)，0 使用 CombatSystem 默认")] public float projectileLifetime = 0f;
        [Tooltip("自定义飞行速度，0 使用 CombatSystem 默认")] public float projectileSpeedOverride = 0f;
        [Tooltip("穿透后重新搜寻目标的半径")] public float projectileRetargetRadius = 2f;
        [Tooltip("此单位投射物是否启用 Raycast (命中更精确)")] public bool useRaycastForProjectiles = false;

        // ========== 占领 / 工程 ==========
        [Header("占领设置")]
        [Tooltip("占领速度系数（1 为标准，>1 更快）")] public float captureSpeed = 1f;

        // ========== 装甲与暴击 ==========
        [Header("装甲与暴击")]
        [Tooltip("装甲类型字符串（可与伤害类型表匹配）")] public string armorType = "None";
        [Tooltip("基础装甲值：平减伤害")] public int armorValue = 0;
        [Range(0f, 1f)][Tooltip("暴击几率 0~1")] public float critChance = 0f;
        [Tooltip("暴击伤害倍率")] public float critMultiplier = 1.5f;

        // ========== 兼容/运行时字段 ==========
        [Header("兼容运行时字段")]
        [Tooltip("阵营ID（旧系统兼容）")] public string teamId = "Player";
        [Tooltip("当前格子坐标（如果使用网格）")] public Vector2Int gridPosition;
        [Tooltip("当前世界坐标缓存（减少 transform 调用）")] public Vector3 worldPosition;

        [Header("飞行/运输属性")]
        [Tooltip("是否为飞行单位（可忽略地面阻挡）")] public bool isFlying = false;
        [Tooltip("飞行速度倍率（基础速度乘法叠加）")] public float flySpeedMultiplier = 1.0f;
        [Tooltip("最大燃料值")] public float maxFuel = 100f;
        [Tooltip("当前燃料")] public float fuel = 100f;
        [Tooltip("每前进一格消耗燃料（用于网格路径时）")] public float fuelConsumptionPerTile = 1f;
        [Tooltip("高度层级：0地面/1低空/2高空")] public int altitudeLayer = 0;
        [Tooltip("是否允许降落到地面")] public bool canLand = false;

        [Header("数值统一映射")]
        [Tooltip("统一攻击力（浮点）。如果为0可回退 int damage")]
        public float attack = 0f;

        [Header("冷却")]
        [Tooltip("当前攻击冷却（秒）")]
        public float currentCooldown = 0f;

        [Header("感知/侦察")]
        [Tooltip("单位视野半径（供迷雾/AI 使用）")] public float visionRange = 6f;
        [Tooltip("配置驱动：是否可占领（优先于内置规则）")] public bool canCaptureOverride = false;

        [Header("生产品质/隐蔽")]
        [Tooltip("生产品质倍率（快速批量生产会降低数值）")] public float qualityMultiplier = 1f;
        [Tooltip("斥候移动隐蔽系数(0~1，数值越大越难被发现，实际为减探测半径比例)")] public float movingStealthFactor = 0.3f;

        // ===== 私有运行时状态 =====
        private Vector3? targetPosition = null; // 目标移动位置（简单移动）
        private Building producer;              // 生产来源（可为空）

        // 移动相关：到达阈值
        private const float REACH_EPSILON = 0.05f;

        // ================== 生命周期 ==================
        public override void Start()
        {
            base.Start();
            UnitRegistry.RegisterUnit(this);
            worldPosition = transform.position;
            // 从配置加载（若存在）
            if (ConfigManager.Instance != null)
            {
                var cfg = ConfigManager.Instance.GetUnitConfig(unitType);
                if (cfg != null)
                {
                    if (cfg.visionRange > 0f) visionRange = cfg.visionRange;
                    canCaptureOverride = cfg.canCapture;
                    // 若希望数据覆盖基础移动/攻击，可在此按需添加（当前保持最小侵入）
                }
            }
        }

        public override void OnDestroy()
        {
            UnitRegistry.UnregisterUnit(this);
            base.OnDestroy();
        }

        // ================== 更新循环 ==================
        private void Update()
        {
            // 刷新世界坐标（避免频繁 GetComponent 时仍可直接访问）
            worldPosition = transform.position;

            // 递减冷却
            if (currentCooldown > 0f)
            {
                currentCooldown -= Time.deltaTime;
                if (currentCooldown < 0f) currentCooldown = 0f;
            }

            // 简单直线移动（可后续替换为寻路系统）
            if (targetPosition.HasValue)
            {
                Vector3 tp = targetPosition.Value;
                Vector3 dir = tp - transform.position;
                dir.y = 0f; // 保持水平移动
                float dist = dir.magnitude;
                if (dist <= REACH_EPSILON)
                {
                    targetPosition = null; // 到达
                }
                else
                {
                    float speed = moveSpeed * (isFlying ? flySpeedMultiplier : 1f);
                    Vector3 step = dir.normalized * speed * Time.deltaTime;
                    if (step.magnitude > dist) step = dir.normalized * dist;
                    transform.position += step;
                    worldPosition = transform.position;
                }
            }
        }

        // ================== 移动 & 指令 ==================
        public bool IsMoving => targetPosition.HasValue; // 新增：供 VisionSystem / Stealth 使用
        /// <summary>
        /// 设置一个移动目标点（简单直线移动）。若后续接入 A* 可在此切换为路径队列。
        /// </summary>
        public void SetTarget(Vector3 worldTarget) { targetPosition = worldTarget; }
        /// <summary>取消当前移动（停在当前位置）</summary>
        public void StopMove() { targetPosition = null; }

        // ================== 燃料逻辑 ==================
        public bool HasFuelForTiles(int tiles)
        {
            if (!isFlying) return true;
            return fuel >= tiles * fuelConsumptionPerTile;
        }

        public void ConsumeFuelForTiles(int tiles)
        {
            if (!isFlying) return;
            fuel = Mathf.Max(0f, fuel - tiles * fuelConsumptionPerTile);
        }

        public void Refuel(float amount)
        {
            fuel = Mathf.Min(maxFuel, fuel + amount);
        }

        public bool IsAirUnit()
        {
            return isFlying || altitudeLayer > 0;
        }

        // ================== 战斗 & 伤害 ==================
        /// <summary>
        /// 接受伤害（包含装甲减免与暴击处理入口）
        /// </summary>
        public override void TakeDamage(float amount)
        {
            if (amount <= 0f) return;

            // 装甲平减（可扩展：伤害类型 -> 抗性表）
            float final = amount - armorValue;
            if (final < 0f) final = 0f;

            // 暴击（这里只处理来自外部引用时可能传入的“已算好”值；若需要内部计算可添加参数类型）
            base.TakeDamage(final);
            // 事件：受击（无攻击者版本）
            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.UnitAttacked { Attacker = null, Target = this, Damage = Mathf.RoundToInt(final) });

            // 受击表现：可由订阅者（UI/音效/飘字系统）处理

            // 若死亡，发布死亡事件（Killer 为空）。带攻击者版本由另一个重载触发。
            if (currentHealth <= 0f)
            {
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.UnitKilled { Killer = null, Victim = this });
            }
        }

        /// <summary>
        /// 接受伤害（带攻击者信息，用于完善战斗事件链）
        /// </summary>
        public void TakeDamage(Unit attacker, float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            float final = amount - armorValue;
            if (final < 0f) final = 0f;

            base.TakeDamage(final);

            TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.UnitAttacked { Attacker = attacker, Target = this, Damage = Mathf.RoundToInt(final) });

            if (currentHealth <= 0f)
            {
                TD_RTS.Core.EventBus.Publish(new TD_RTS.Core.UnitKilled { Killer = attacker, Victim = this });
            }
        }

        // ================== 占领 ==================
        /// <summary>
        /// 是否可以占领建筑（默认：步兵/工程师）
        /// </summary>
        public virtual bool CanCaptureBuildings()
        {
            if (canCaptureOverride) return true;
            return unitType == UnitType.Scout || unitType == UnitType.Engineer;
        }

        /// <summary>
        /// 尝试开始占领指定建筑
        /// </summary>
        public void TryCaptureBuilding(Building building)
        {
            if (CanCaptureBuildings() && building != null)
            {
                building.StartCapture(this);
            }
        }

        /// <summary>
        /// 停止当前由本单位发起的占领
        /// </summary>
        public void StopCapturingBuilding()
        {
            var buildings = Object.FindObjectsOfType<Building>();
            foreach (var b in buildings)
            {
                if (b.capturingUnit == this)
                {
                    b.InterruptCapture();
                    break;
                }
            }
        }

        // ================== 远程判定 ==================
        /// <summary>
        /// 是否为远程单位（基于攻击射程与 CombatSystem 配置）
        /// </summary>
        public bool IsRanged()
        {
            float threshold = 2f;
            if (CombatSystem.Instance != null)
            {
                threshold = CombatSystem.Instance.rangedThreshold;
            }
            return attackRange > threshold;
        }

        // ================== 投射物发射（统一接口） ==================
        /// <summary>
        /// 发射一次投射物（根据当前配置自动选择池或实例化）。
        /// </summary>
        public void FireProjectile(Unit target)
        {
            if (target == null) return;
            if (CombatSystem.Instance == null)
            {
                Debug.LogWarning("CombatSystem 未就绪，无法发射投射物");
                return;
            }
            int dmg = damage;
            if (attack > 0f) dmg = Mathf.RoundToInt(attack);

            float speed = projectileSpeedOverride > 0 ? projectileSpeedOverride : CombatSystem.Instance.projectileSpeed;
            float life = projectileLifetime > 0 ? projectileLifetime : CombatSystem.Instance.projectileLifetime;

            // 使用池
            if (ProjectilePool.Instance != null)
            {
                ProjectilePool.Instance.SpawnProjectile(transform.position + Vector3.up * 0.5f,
                    target.transform, dmg, speed, life, this,
                    projectileHoming, projectileArea, projectileAreaRadius,
                    projectilePenetration, projectileDamageFalloff, projectileRetargetRadius);
                return;
            }

            // 回退：动态创建
            var go = new GameObject("ProjectileRuntime");
            go.transform.position = transform.position + Vector3.up * 0.5f;
            var proj = go.AddComponent<Projectile>();
            proj.Initialize(target.transform, dmg, speed, life, this, false,
                projectileHoming, projectileArea, projectileAreaRadius,
                projectilePenetration, projectileDamageFalloff, projectileRetargetRadius);
        }

        // ================== 批量生产品质缩放 ==================
        /// <summary>
        /// 批量/低品质生产时调用：按 qualityMultiplier 缩放关键数值。
        /// 影响：maxHealth / currentHealth / damage 与 attack(若>0) / captureSpeed。
        /// 注意：仅在单位初次生成后调用一次；重复调用会叠加。
        /// </summary>
        public void ApplyQualityScale(float q)
        {
            qualityMultiplier *= q;
            maxHealth *= q;
            currentHealth = Mathf.Min(currentHealth, maxHealth);
            damage = Mathf.RoundToInt(damage * q);
            if (attack > 0f) attack *= q;
            captureSpeed *= q;
        }

        // ================== 初始化（由 UnitManager 调用） ==================
        public void Initialize(int id, UnitType type, Owner newOwner, UnitManager.UnitConfig cfg)
        {
            unitId = id;
            unitType = type;
            owner = newOwner;
            if (cfg != null)
            {
                maxHealth = cfg.maxHealth;
                currentHealth = maxHealth;
                damage = cfg.attackDamage;
                attackRange = cfg.attackRange;
                moveSpeed = cfg.moveSpeed;
                if (cfg.visionRange > 0) visionRange = cfg.visionRange;
            }
            worldPosition = transform.position;
        }
        public void SetProducer(Building b) { producer = b; }
        public Building GetProducer() => producer;
    }
}

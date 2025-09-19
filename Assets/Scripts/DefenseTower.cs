using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 防御塔系统，继承Unit并添加塔特有的功能
/// </summary>
public class DefenseTower : Unit
{
    [Header("防御塔特有配置")]
    public TowerType towerType = TowerType.MachineGun;
    public bool canRotate = true;                    // 是否可以旋转
    public float rotationSpeed = 90f;                // 旋转速度（度/秒）
    public Transform turretTransform;                // 炮塔Transform（用于旋转）

    [Header("攻击效果")]
    public GameObject projectilePrefab;              // 投射物预制体
    public Transform firePoint;                      // 开火点
    public bool useHitscan = true;                   // 是否使用瞬命中（vs投射物）

    [Header("特殊能力")]
    public bool hasAreaDamage = false;               // 是否有范围伤害
    public float areaDamageRadius = 2f;              // 范围伤害半径
    public bool hasSlowEffect = false;               // 是否有减速效果
    public float slowPercent = 0.3f;                 // 减速百分比
    public float slowDuration = 2f;                  // 减速持续时间

    private Queue<Unit> targetQueue = new Queue<Unit>(); // 目标队列
    private float lastRotationUpdate = 0f;

    public enum TowerType
    {
        MachineGun,    // 机枪塔
        Cannon,        // 炮塔
        Laser,         // 激光塔
        Missile,       // 导弹塔
        AntiAir,       // 防空塔
        Slow           // 减速塔
    }

    protected override void Start()
    {
        base.Start();

        // 防御塔默认设置
        autoAttack = true;
        teamId = "Player"; // 默认为玩家阵营

        // 根据塔类型设置属性
        SetTowerTypeProperties();
    }

    protected override void Update()
    {
        base.Update();

        // 旋转炮塔朝向目标
        if (canRotate && turretTransform != null && GetCurrentTarget() != null)
        {
            RotateTurretToTarget();
        }
    }

    /// <summary>
    /// 根据塔类型设置属性
    /// </summary>
    private void SetTowerTypeProperties()
    {
        switch (towerType)
        {
            case TowerType.MachineGun:
                attackRange = 3f;
                attack = 60f;
                attackCooldown = 0.5f;
                canAttackAir = false;
                break;

            case TowerType.Cannon:
                attackRange = 4f;
                attack = 100f;
                attackCooldown = 1.5f;
                hasAreaDamage = true;
                areaDamageRadius = 1.5f;
                canAttackAir = false;
                break;

            case TowerType.Laser:
                attackRange = 3f;
                attack = 80f;
                attackCooldown = 0.8f;
                useHitscan = true;
                canAttackAir = true;
                break;

            case TowerType.Missile:
                attackRange = 5f;
                attack = 150f;
                attackCooldown = 2f;
                canAttackAir = true;
                break;

            case TowerType.AntiAir:
                attackRange = 4f;
                attack = 120f;
                attackCooldown = 1f;
                canAttackAir = true;
                // 防空塔只攻击空中单位
                break;

            case TowerType.Slow:
                attackRange = 3f;
                attack = 0f;
                attackCooldown = 0.5f;
                hasSlowEffect = true;
                slowPercent = 0.5f;
                canAttackAir = true;
                break;
        }
    }

    /// <summary>
    /// 旋转炮塔朝向目标
    /// </summary>
    private void RotateTurretToTarget()
    {
        if (Time.time - lastRotationUpdate < 0.02f) return; // 限制旋转更新频率

        Unit target = GetCurrentTarget();
        if (target == null) return;

        Vector3 direction = target.worldPosition - turretTransform.position;
        direction.y = 0; // 只在水平面旋转

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            float rotationStep = rotationSpeed * Time.deltaTime;
            turretTransform.rotation = Quaternion.RotateTowards(
                turretTransform.rotation,
                targetRotation,
                rotationStep
            );
        }

        lastRotationUpdate = Time.time;
    }

    /// <summary>
    /// 重写目标选择逻辑（防空塔的特殊逻辑）
    /// </summary>
    protected override Unit FindBestTarget()
    {
        if (CombatDetectionSystem.Instance == null) return null;

        var enemiesInRange = CombatDetectionSystem.Instance.GetEnemiesInRange(this);

        // 防空塔优先攻击空中单位
        if (towerType == TowerType.AntiAir)
        {
            List<Unit> airTargets = new List<Unit>();
            foreach (var enemy in enemiesInRange)
            {
                if (enemy.IsAirUnit())
                {
                    airTargets.Add(enemy);
                }
            }

            if (airTargets.Count > 0)
            {
                return CombatDetectionSystem.Instance.GetBestTarget(this, airTargets);
            }
            return null; // 防空塔没有空中目标时不攻击
        }

        return CombatDetectionSystem.Instance.GetBestTarget(this, enemiesInRange);
    }

    /// <summary>
    /// 重写攻击执行逻辑
    /// </summary>
    public override bool TryAttack(Unit target)
    {
        if (!CanAttack(target)) return false;

        // 检查炮塔是否朝向目标（如果需要旋转）
        if (canRotate && turretTransform != null)
        {
            Vector3 direction = (target.worldPosition - turretTransform.position).normalized;
            Vector3 turretForward = turretTransform.forward;
            float angle = Vector3.Angle(direction, turretForward);

            if (angle > 5f) // 允许5度的误差
            {
                return false; // 还没有瞄准，等待旋转
            }
        }

        // 执行攻击
        if (useHitscan)
        {
            ExecuteHitscanAttack(target);
        }
        else
        {
            LaunchProjectile(target);
        }

        currentCooldown = attackCooldown;
        OnAttackExecuted(target, attack);

        return true;
    }

    /// <summary>
    /// 执行瞬命中攻击
    /// </summary>
    private void ExecuteHitscanAttack(Unit target)
    {
        float damage = attack;

        // 应用伤害
        ApplyDamageToTarget(target, damage);

        // 范围伤害
        if (hasAreaDamage)
        {
            ApplyAreaDamage(target.worldPosition, damage * 0.5f);
        }

        // 减速效果
        if (hasSlowEffect)
        {
            ApplySlowEffect(target);
        }

        // 创建攻击特效
        CreateAttackEffect(target);
    }

    /// <summary>
    /// 发射投射物
    /// </summary>
    private void LaunchProjectile(Unit target)
    {
        if (projectilePrefab != null && firePoint != null)
        {
            GameObject projectile = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);

            // 设置投射物属性
            var projectileScript = projectile.GetComponent<Projectile>();
            if (projectileScript != null)
            {
                projectileScript.Initialize(this, target, attack);
            }
        }
    }

    /// <summary>
    /// 应用范围伤害
    /// </summary>
    private void ApplyAreaDamage(Vector3 center, float damage)
    {
        Collider[] hitColliders = Physics.OverlapSphere(center, areaDamageRadius);

        foreach (var hitCollider in hitColliders)
        {
            Unit unit = hitCollider.GetComponent<Unit>();
            if (unit != null && unit.teamId != this.teamId)
            {
                ApplyDamageToTarget(unit, damage);
            }
        }
    }

    /// <summary>
    /// 应用减速效果
    /// </summary>
    private void ApplySlowEffect(Unit target)
    {
        var slowComponent = target.GetComponent<SlowEffect>();
        if (slowComponent == null)
        {
            slowComponent = target.gameObject.AddComponent<SlowEffect>();
        }

        slowComponent.ApplySlow(slowPercent, slowDuration);
    }

    /// <summary>
    /// 创建攻击特效
    /// </summary>
    private void CreateAttackEffect(Unit target)
    {
        // 根据塔类型创建不同特效
        switch (towerType)
        {
            case TowerType.Laser:
                CreateLaserEffect(target);
                break;
            case TowerType.MachineGun:
                CreateMuzzleFlash();
                break;
            // 其他特效...
        }
    }

    private void CreateLaserEffect(Unit target)
    {
        // 创建激光特效的简单实现
        LineRenderer laser = GetComponent<LineRenderer>();
        if (laser == null)
        {
            laser = gameObject.AddComponent<LineRenderer>();
            laser.material = Resources.Load<Material>("LaserMaterial");
            laser.startWidth = 0.1f;
            laser.endWidth = 0.1f;
        }

        laser.SetPosition(0, firePoint.position);
        laser.SetPosition(1, target.worldPosition);
        laser.enabled = true;

        // 0.1秒后隐藏激光
        Invoke("HideLaser", 0.1f);
    }

    private void CreateMuzzleFlash()
    {
        // 创建枪口火光特效
        if (firePoint != null)
        {
            // 简单的粒子效果或者瞬时光源
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.transform.position = firePoint.position;
            flash.transform.localScale = Vector3.one * 0.2f;
            flash.GetComponent<Renderer>().material.color = Color.yellow;

            Destroy(flash, 0.05f);
        }
    }

    private void HideLaser()
    {
        LineRenderer laser = GetComponent<LineRenderer>();
        if (laser != null)
        {
            laser.enabled = false;
        }
    }

    /// <summary>
    /// 升级防御塔
    /// </summary>
    public void UpgradeTower(int level)
    {
        // 升级属性
        attack *= 1.5f;
        attackRange += 0.5f;

        // 升级外观
        transform.localScale *= 1.1f;

        Debug.Log($"Tower {unitId} upgraded to level {level}");
    }

    void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        // 绘制范围伤害半径
        if (hasAreaDamage)
        {
            Gizmos.color = Color.orange;
            Gizmos.DrawWireSphere(transform.position, areaDamageRadius);
        }

        // 绘制减速效果范围
        if (hasSlowEffect)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}

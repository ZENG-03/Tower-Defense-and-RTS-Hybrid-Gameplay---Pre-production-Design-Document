using UnityEngine;
using System.Collections;

/// <summary>
/// 减速效果组件，处理单位的减速状态
/// </summary>
public class SlowEffect : MonoBehaviour
{
    [Header("减速效果")]
    public float originalSpeed;
    public float slowPercent = 0f;
    public float remainingDuration = 0f;
    public bool isSlowed = false;

    private Unit unit;
    private Coroutine slowCoroutine;

    void Start()
    {
        unit = GetComponent<Unit>();
        if (unit != null)
        {
            originalSpeed = unit.speed;
        }
    }

    /// <summary>
    /// 应用减速效果
    /// </summary>
    public void ApplySlow(float slowPercent, float duration)
    {
        this.slowPercent = Mathf.Max(this.slowPercent, slowPercent); // 取最强的减速效果
        this.remainingDuration = Mathf.Max(this.remainingDuration, duration);

        if (!isSlowed)
        {
            StartSlowEffect();
        }
        else
        {
            // 更新现有减速效果
            UpdateSlowEffect();
        }
    }

    private void StartSlowEffect()
    {
        if (unit == null) return;

        isSlowed = true;
        unit.speed = originalSpeed * (1f - slowPercent);

        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
        }

        slowCoroutine = StartCoroutine(SlowCoroutine());

        // 创建减速视觉效果
        CreateSlowEffect();
    }

    private void UpdateSlowEffect()
    {
        if (unit == null) return;

        unit.speed = originalSpeed * (1f - slowPercent);
    }

    private IEnumerator SlowCoroutine()
    {
        while (remainingDuration > 0)
        {
            remainingDuration -= Time.deltaTime;
            yield return null;
        }

        EndSlowEffect();
    }

    private void EndSlowEffect()
    {
        if (unit != null)
        {
            unit.speed = originalSpeed;
        }

        isSlowed = false;
        slowPercent = 0f;
        remainingDuration = 0f;

        // 移除视觉效果
        RemoveSlowEffect();

        // 如果没有其他效果，可以移除组件
        if (!HasOtherEffects())
        {
            Destroy(this);
        }
    }

    private bool HasOtherEffects()
    {
        // 检查是否还有其他状态效果
        return false;
    }

    private void CreateSlowEffect()
    {
        // 创建减速视觉效果（蓝色光环）
        GameObject slowVFX = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        slowVFX.name = "SlowEffect";
        slowVFX.transform.SetParent(transform);
        slowVFX.transform.localPosition = Vector3.zero;
        slowVFX.transform.localScale = new Vector3(2f, 0.1f, 2f);

        Renderer renderer = slowVFX.GetComponent<Renderer>();
        Material material = new Material(Shader.Find("Standard"));
        material.color = new Color(0, 0, 1, 0.3f); // 半透明蓝色
        material.SetFloat("_Mode", 3); // 设置为透明模式
        renderer.material = material;

        // 移除碰撞体
        Destroy(slowVFX.GetComponent<Collider>());
    }

    private void RemoveSlowEffect()
    {
        Transform slowVFX = transform.Find("SlowEffect");
        if (slowVFX != null)
        {
            Destroy(slowVFX.gameObject);
        }
    }

    void OnDestroy()
    {
        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
        }
    }
}

/// <summary>
/// 投射物类，处理非瞬命中攻击
/// </summary>
public class Projectile : MonoBehaviour
{
    [Header("投射物配置")]
    public float speed = 10f;
    public float damage = 50f;
    public float lifeTime = 5f;
    public bool hasAreaDamage = false;
    public float areaRadius = 2f;

    private Unit launcher;
    private Unit target;
    private Vector3 targetPosition;
    private bool isHoming = false;

    public void Initialize(Unit launcher, Unit target, float damage)
    {
        this.launcher = launcher;
        this.target = target;
        this.damage = damage;
        this.targetPosition = target.worldPosition;

        // 根据发射者类型设置投射物属性
        if (launcher is DefenseTower tower)
        {
            switch (tower.towerType)
            {
                case DefenseTower.TowerType.Missile:
                    isHoming = true;
                    hasAreaDamage = true;
                    areaRadius = 2f;
                    break;
                case DefenseTower.TowerType.Cannon:
                    hasAreaDamage = true;
                    areaRadius = 1.5f;
                    break;
            }
        }

        // 自动销毁
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        MoveProjectile();
        CheckCollision();
    }

    private void MoveProjectile()
    {
        Vector3 direction;

        if (isHoming && target != null && target.GetComponent<HealthComponent>()?.IsAlive() == true)
        {
            // 追踪目标
            direction = (target.worldPosition - transform.position).normalized;
        }
        else
        {
            // 飞向固定位置
            direction = (targetPosition - transform.position).normalized;
        }

        transform.position += direction * speed * Time.deltaTime;
        transform.LookAt(transform.position + direction);
    }

    private void CheckCollision()
    {
        float checkRadius = 0.5f;
        Collider[] hits = Physics.OverlapSphere(transform.position, checkRadius);

        foreach (var hit in hits)
        {
            Unit hitUnit = hit.GetComponent<Unit>();
            if (hitUnit != null && hitUnit != launcher && hitUnit.teamId != launcher.teamId)
            {
                ExplodeAt(transform.position);
                return;
            }
        }

        // 检查是否到达目标位置
        if (Vector3.Distance(transform.position, targetPosition) < 0.5f)
        {
            ExplodeAt(targetPosition);
        }
    }

    private void ExplodeAt(Vector3 position)
    {
        if (hasAreaDamage)
        {
            // 范围伤害
            Collider[] hits = Physics.OverlapSphere(position, areaRadius);
            foreach (var hit in hits)
            {
                Unit hitUnit = hit.GetComponent<Unit>();
                if (hitUnit != null && hitUnit.teamId != launcher.teamId)
                {
                    var healthComp = hitUnit.GetComponent<HealthComponent>();
                    if (healthComp != null)
                    {
                        float distance = Vector3.Distance(position, hitUnit.worldPosition);
                        float damageRatio = 1f - (distance / areaRadius);
                        float finalDamage = damage * damageRatio;
                        healthComp.TakeDamage(finalDamage);
                    }
                }
            }
        }
        else if (target != null)
        {
            // 单体伤害
            var healthComp = target.GetComponent<HealthComponent>();
            if (healthComp != null)
            {
                healthComp.TakeDamage(damage);
            }
        }

        // 创建爆炸特效
        CreateExplosionEffect(position);

        Destroy(gameObject);
    }

    private void CreateExplosionEffect(Vector3 position)
    {
        GameObject explosion = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        explosion.transform.position = position;
        explosion.transform.localScale = Vector3.one * (hasAreaDamage ? areaRadius : 1f);
        explosion.GetComponent<Renderer>().material.color = Color.orange;

        // 移除碰撞体
        Destroy(explosion.GetComponent<Collider>());

        Destroy(explosion, 0.5f);
    }

    void OnDrawGizmosSelected()
    {
        if (hasAreaDamage)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, areaRadius);
        }
    }
}

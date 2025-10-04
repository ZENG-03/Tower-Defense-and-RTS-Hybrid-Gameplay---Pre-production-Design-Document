using UnityEngine;

/// <summary>
/// 生命值组件，处理单位的血量和伤害
/// </summary>
public class HealthComponent : MonoBehaviour
{
    [Header("生命值配置")]
    public float maxHealth = 100f;
    public float currentHealth;
    public bool isInvulnerable = false;

    [Header("UI显示")]
    public bool showHealthBar = true;
    public GameObject healthBarPrefab;
    private GameObject healthBarInstance;

    public System.Action<float, float> OnHealthChanged; // 当前血量, 最大血量
    public System.Action OnDeath;

    void Start()
    {
        currentHealth = maxHealth;

        if (showHealthBar && healthBarPrefab != null)
        {
            CreateHealthBar();
        }
    }

    /// <summary>
    /// 受到伤害
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isInvulnerable || currentHealth <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            UpdateHealthBar();
        }
    }

    /// <summary>
    /// 治疗
    /// </summary>
    public void Heal(float amount)
    {
        if (currentHealth <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        UpdateHealthBar();
    }

    /// <summary>
    /// 死亡处理
    /// </summary>
    private void Die()
    {
        OnDeath?.Invoke();

        // 从战斗检测系统中移除
        if (CombatDetectionSystem.Instance != null)
        {
            var unit = GetComponent<Unit>();
            if (unit != null)
            {
                CombatDetectionSystem.Instance.ClearCacheForUnit(unit);
            }
        }

        // 播放死亡特效
        CreateDeathEffect();

        // 销毁对象
        Destroy(gameObject, 0.5f); // 延迟销毁以播放特效
    }

    private void CreateHealthBar()
    {
        if (healthBarPrefab != null)
        {
            healthBarInstance = Instantiate(healthBarPrefab, transform);
            healthBarInstance.transform.localPosition = Vector3.up * 2f;
        }
    }

    private void UpdateHealthBar()
    {
        if (healthBarInstance != null)
        {
            var healthBar = healthBarInstance.GetComponent<HealthBar>();
            if (healthBar != null)
            {
                healthBar.SetHealth(currentHealth / maxHealth);
            }
        }
    }

    private void CreateDeathEffect()
    {
        // 简单的死亡特效
        GameObject prefab = Resources.Load<GameObject>("Prefabs/Effects/Explosion");
        GameObject explosion = null;
        if (prefab != null)
        {
            explosion = Instantiate(prefab, transform.position, Quaternion.identity);
        }
        else
        {
            explosion = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            explosion.transform.position = transform.position;
            explosion.transform.localScale = Vector3.one * 2f;
            var rend = explosion.GetComponent<Renderer>();
            if (rend != null) rend.material.color = Color.red;
        }

        // 将特效放到 IgnoreRaycast 层，避免干扰点击交互
        try { explosion.layer = 2; } catch { }
        var col = explosion.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Destroy(explosion, 1f);
    }

    /// <summary>
    /// 获取生命值百分比
    /// </summary>
    public float GetHealthPercentage()
    {
        return maxHealth > 0 ? currentHealth / maxHealth : 0f;
    }

    /// <summary>
    /// 是否存活
    /// </summary>
    public bool IsAlive()
    {
        return currentHealth > 0;
    }
}

using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Buff/Debuff系统
/// 管理游戏中的状态效果，如增幅、减弱、中毒、治疗等
/// </summary>
public class BuffSystem : MonoBehaviour
{
    [Header("Buff系统配置")]
    public bool enableDebugMode = false;
    public float updateInterval = 0.5f; // Buff更新间隔（秒）

    // 单例模式
    private static BuffSystem _instance;
    public static BuffSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<BuffSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("BuffSystem");
                    _instance = go.AddComponent<BuffSystem>();
                }
            }
            return _instance;
        }
    }

    // Buff数据
    private Dictionary<string, BuffData> buffDatabase = new Dictionary<string, BuffData>();
    private Dictionary<GameObject, List<ActiveBuff>> activeBuffs = new Dictionary<GameObject, List<ActiveBuff>>();

    // 事件系统
    public static System.Action<GameObject, string> OnBuffApplied;
    public static System.Action<GameObject, string> OnBuffRemoved;
    public static System.Action<GameObject, string> OnBuffExpired;

    private float updateTimer = 0f;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeBuffDatabase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        updateTimer += Time.deltaTime;
        if (updateTimer >= updateInterval)
        {
            UpdateBuffs();
            updateTimer = 0f;
        }
    }

    /// <summary>
    /// 初始化Buff数据库
    /// </summary>
    void InitializeBuffDatabase()
    {
        // 增幅Buff
        RegisterBuff(new BuffData
        {
            id = "attack_boost",
            name = "攻击提升",
            description = "增加攻击力",
            type = BuffType.Buff,
            duration = 300f, // 5分钟
            statModifiers = new Dictionary<string, float> { { "attack", 0.2f } }, // +20%攻击
            visualEffect = "Effects/attack_boost",
            iconPath = "Icons/buff_attack"
        });

        RegisterBuff(new BuffData
        {
            id = "defense_boost",
            name = "防御提升",
            description = "增加防御力",
            type = BuffType.Buff,
            duration = 300f,
            statModifiers = new Dictionary<string, float> { { "defense", 0.15f } }, // +15%防御
            visualEffect = "Effects/defense_boost",
            iconPath = "Icons/buff_defense"
        });

        RegisterBuff(new BuffData
        {
            id = "speed_boost",
            name = "速度提升",
            description = "增加移动速度",
            type = BuffType.Buff,
            duration = 180f, // 3分钟
            statModifiers = new Dictionary<string, float> { { "speed", 0.3f } }, // +30%速度
            visualEffect = "Effects/speed_boost",
            iconPath = "Icons/buff_speed"
        });

        // Debuff
        RegisterBuff(new BuffData
        {
            id = "attack_reduction",
            name = "攻击削弱",
            description = "减少攻击力",
            type = BuffType.Debuff,
            duration = 240f, // 4分钟
            statModifiers = new Dictionary<string, float> { { "attack", -0.15f } }, // -15%攻击
            visualEffect = "Effects/attack_reduction",
            iconPath = "Icons/debuff_attack"
        });

        RegisterBuff(new BuffData
        {
            id = "poison",
            name = "中毒",
            description = "持续受到伤害",
            type = BuffType.Debuff,
            duration = 60f, // 1分钟
            tickDamage = 5f, // 每秒5点伤害
            tickInterval = 1f,
            visualEffect = "Effects/poison",
            iconPath = "Icons/debuff_poison"
        });

        RegisterBuff(new BuffData
        {
            id = "slow",
            name = "减速",
            description = "降低移动速度",
            type = BuffType.Debuff,
            duration = 120f, // 2分钟
            statModifiers = new Dictionary<string, float> { { "speed", -0.25f } }, // -25%速度
            visualEffect = "Effects/slow",
            iconPath = "Icons/debuff_slow"
        });

        // 治疗Buff
        RegisterBuff(new BuffData
        {
            id = "regeneration",
            name = "再生",
            description = "持续恢复生命值",
            type = BuffType.Buff,
            duration = 30f, // 30秒
            tickHeal = 2f, // 每秒2点治疗
            tickInterval = 1f,
            visualEffect = "Effects/regeneration",
            iconPath = "Icons/buff_regeneration"
        });

        Debug.Log($"Buff数据库初始化完成，共注册 {buffDatabase.Count} 个Buff");
    }

    /// <summary>
    /// 注册Buff到数据库
    /// </summary>
    public void RegisterBuff(BuffData buffData)
    {
        if (!buffDatabase.ContainsKey(buffData.id))
        {
            buffDatabase[buffData.id] = buffData;
            if (enableDebugMode)
                Debug.Log($"注册Buff: {buffData.name} ({buffData.id})");
        }
    }

    /// <summary>
    /// 应用Buff到目标
    /// </summary>
    public bool ApplyBuff(string buffId, float value, float duration, GameObject target = null)
    {
        if (target == null)
        {
            // 如果没有指定目标，使用当前玩家或主要单位
            target = GameObject.FindGameObjectWithTag("Player");
            if (target == null)
            {
                Debug.LogWarning("未找到玩家对象，无法应用Buff");
                return false;
            }
        }

        BuffData buffData = GetBuffData(buffId);
        if (buffData == null)
            return false;

        // 初始化目标的Buff列表
        if (!activeBuffs.ContainsKey(target))
        {
            activeBuffs[target] = new List<ActiveBuff>();
        }

        // 检查是否已有相同Buff
        ActiveBuff existingBuff = activeBuffs[target].Find(b => b.buffId == buffId);
        if (existingBuff != null)
        {
            // 刷新持续时间
            existingBuff.remainingTime = Mathf.Max(existingBuff.remainingTime, duration);
            existingBuff.value = value;
        }
        else
        {
            // 添加新Buff
            ActiveBuff newBuff = new ActiveBuff
            {
                buffId = buffId,
                value = value,
                remainingTime = duration,
                tickTimer = 0f
            };

            activeBuffs[target].Add(newBuff);

            // 应用即时效果
            ApplyBuffEffect(buffData, target, true);
        }

        OnBuffApplied?.Invoke(target, buffId);

        if (enableDebugMode)
            Debug.Log($"应用Buff: {buffData.name} 到 {target.name}");

        return true;
    }

    /// <summary>
    /// 移除Buff
    /// </summary>
    public bool RemoveBuff(string buffId, GameObject target)
    {
        if (!activeBuffs.ContainsKey(target))
            return false;

        ActiveBuff buff = activeBuffs[target].Find(b => b.buffId == buffId);
        if (buff != null)
        {
            BuffData buffData = GetBuffData(buffId);
            if (buffData != null)
            {
                // 移除Buff效果
                ApplyBuffEffect(buffData, target, false);
            }

            activeBuffs[target].Remove(buff);
            OnBuffRemoved?.Invoke(target, buffId);

            if (enableDebugMode)
                Debug.Log($"移除Buff: {buffData?.name ?? buffId} 从 {target.name}");

            return true;
        }

        return false;
    }

    /// <summary>
    /// 获取Buff数据
    /// </summary>
    public BuffData GetBuffData(string buffId)
    {
        return buffDatabase.ContainsKey(buffId) ? buffDatabase[buffId] : null;
    }

    /// <summary>
    /// 获取目标的活跃Buff列表
    /// </summary>
    public List<ActiveBuff> GetActiveBuffs(GameObject target)
    {
        return activeBuffs.ContainsKey(target) ?
            new List<ActiveBuff>(activeBuffs[target]) : new List<ActiveBuff>();
    }

    /// <summary>
    /// 更新所有Buff
    /// </summary>
    private void UpdateBuffs()
    {
        List<GameObject> targetsToRemove = new List<GameObject>();

        foreach (var targetBuffs in activeBuffs)
        {
            GameObject target = targetBuffs.Key;
            List<ActiveBuff> buffs = targetBuffs.Value;

            for (int i = buffs.Count - 1; i >= 0; i--)
            {
                ActiveBuff buff = buffs[i];
                BuffData buffData = GetBuffData(buff.buffId);

                if (buffData == null)
                {
                    buffs.RemoveAt(i);
                    continue;
                }

                // 更新持续时间
                buff.remainingTime -= updateInterval;

                // 处理周期性效果
                if (buffData.tickInterval > 0)
                {
                    buff.tickTimer += updateInterval;
                    if (buff.tickTimer >= buffData.tickInterval)
                    {
                        ApplyTickEffect(buffData, target, buff.value);
                        buff.tickTimer = 0f;
                    }
                }

                // 检查Buff是否过期
                if (buff.remainingTime <= 0)
                {
                    // 移除Buff效果
                    ApplyBuffEffect(buffData, target, false);
                    OnBuffExpired?.Invoke(target, buff.buffId);

                    buffs.RemoveAt(i);

                    if (enableDebugMode)
                        Debug.Log($"Buff过期: {buffData.name} 从 {target.name}");
                }
            }

            // 如果目标没有Buff了，标记为移除
            if (buffs.Count == 0)
            {
                targetsToRemove.Add(target);
            }
        }

        // 清理空的Buff列表
        foreach (GameObject target in targetsToRemove)
        {
            activeBuffs.Remove(target);
        }
    }

    /// <summary>
    /// 应用/移除Buff效果
    /// </summary>
    private void ApplyBuffEffect(BuffData buffData, GameObject target, bool apply)
    {
        float multiplier = apply ? 1f : -1f;

        // 应用属性修改
        if (buffData.statModifiers != null)
        {
            foreach (var modifier in buffData.statModifiers)
            {
                // 这里需要根据目标类型应用不同的属性修改
                // 例如：如果是单位，修改Unit的属性；如果是英雄，修改Hero的属性
                ApplyStatModifier(target, modifier.Key, modifier.Value * multiplier);
            }
        }

        // 播放视觉效果
        if (!string.IsNullOrEmpty(buffData.visualEffect))
        {
            if (apply)
            {
                PlayVisualEffect(buffData.visualEffect, target);
            }
            else
            {
                StopVisualEffect(buffData.visualEffect, target);
            }
        }
    }

    /// <summary>
    /// 应用周期性效果
    /// </summary>
    private void ApplyTickEffect(BuffData buffData, GameObject target, float value)
    {
        if (buffData.tickDamage > 0)
        {
            // 造成伤害
            ApplyDamage(target, buffData.tickDamage);
        }

        if (buffData.tickHeal > 0)
        {
            // 恢复生命
            ApplyHeal(target, buffData.tickHeal);
        }
    }

    /// <summary>
    /// 应用属性修改
    /// </summary>
    private void ApplyStatModifier(GameObject target, string statName, float value)
    {
        // 根据目标类型应用属性修改
        Unit unit = target.GetComponent<Unit>();
        if (unit != null)
        {
            switch (statName.ToLower())
            {
                case "attack":
                    unit.attackDamage += value;
                    break;
                case "defense":
                    unit.defense += value;
                    break;
                case "speed":
                    unit.moveSpeed += value;
                    break;
            }
        }

        // 如果是英雄，应用到HeroSystem
        if (HeroSystem.Instance != null && target.CompareTag("Player"))
        {
            HeroSystem.Instance.ModifyStat(statName, value);
        }
    }

    /// <summary>
    /// 应用伤害
    /// </summary>
    private void ApplyDamage(GameObject target, float damage)
    {
        Unit unit = target.GetComponent<Unit>();
        if (unit != null)
        {
            unit.TakeDamage(damage);
        }

        // 如果是玩家，应用到玩家数据
        if (target.CompareTag("Player") && GameManager.Instance?.playerData != null)
        {
            GameManager.Instance.playerData.currentHealth -= damage;
        }
    }

    /// <summary>
    /// 应用治疗
    /// </summary>
    private void ApplyHeal(GameObject target, float heal)
    {
        Unit unit = target.GetComponent<Unit>();
        if (unit != null)
        {
            unit.Heal(heal);
        }

        // 如果是玩家，应用到玩家数据
        if (target.CompareTag("Player") && GameManager.Instance?.playerData != null)
        {
            GameManager.Instance.playerData.currentHealth = Mathf.Min(
                GameManager.Instance.playerData.currentHealth + heal,
                GameManager.Instance.playerData.maxHealth);
        }
    }

    /// <summary>
    /// 播放视觉效果
    /// </summary>
    private void PlayVisualEffect(string effectPath, GameObject target)
    {
        // 使用EffectManager播放效果
        if (EffectManager.Instance != null)
        {
            EffectManager.Instance.PlayEffectOnTarget(effectPath, target);
        }
    }

    /// <summary>
    /// 停止视觉效果
    /// </summary>
    private void StopVisualEffect(string effectPath, GameObject target)
    {
        // 使用EffectManager停止效果
        if (EffectManager.Instance != null)
        {
            EffectManager.Instance.StopEffectOnTarget(effectPath, target);
        }
    }

    /// <summary>
    /// 清理目标的所有Buff
    /// </summary>
    public void ClearAllBuffs(GameObject target)
    {
        if (!activeBuffs.ContainsKey(target))
            return;

        foreach (ActiveBuff buff in activeBuffs[target])
        {
            BuffData buffData = GetBuffData(buff.buffId);
            if (buffData != null)
            {
                ApplyBuffEffect(buffData, target, false);
                OnBuffRemoved?.Invoke(target, buff.buffId);
            }
        }

        activeBuffs.Remove(target);
    }
}

/// <summary>
/// Buff数据结构
/// </summary>
[System.Serializable]
public class BuffData
{
    public string id;
    public string name;
    public string description;
    public BuffType type;
    public float duration; // 持续时间（秒）
    public Dictionary<string, float> statModifiers; // 属性修改器（如攻击力+20%）
    public float tickDamage; // 周期性伤害
    public float tickHeal; // 周期性治疗
    public float tickInterval; // 周期间隔
    public string visualEffect; // 视觉效果路径
    public string iconPath; // 图标路径
}

/// <summary>
/// 活跃Buff数据
/// </summary>
[System.Serializable]
public class ActiveBuff
{
    public string buffId;
    public float value; // Buff强度
    public float remainingTime; // 剩余时间
    public float tickTimer; // 周期计时器
}

/// <summary>
/// Buff类型枚举
/// </summary>
public enum BuffType
{
    Buff,      // 增幅效果
    Debuff     // 减弱效果
}
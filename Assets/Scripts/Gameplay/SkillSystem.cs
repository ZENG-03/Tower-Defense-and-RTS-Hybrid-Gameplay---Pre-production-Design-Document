using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 技能系统
/// 管理游戏中的技能、技能树和技能效果
/// </summary>
public class SkillSystem : MonoBehaviour
{
    [Header("技能系统配置")]
    public bool enableDebugMode = false;
    public float globalCooldown = 0.5f; // 全局冷却时间（秒）

    // 单例模式
    private static SkillSystem _instance;
    public static SkillSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SkillSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SkillSystem");
                    _instance = go.AddComponent<SkillSystem>();
                }
            }
            return _instance;
        }
    }

    // 技能数据
    private Dictionary<string, SkillData> skillDatabase = new Dictionary<string, SkillData>();
    private Dictionary<string, SkillState> learnedSkills = new Dictionary<string, SkillState>();

    // 冷却管理
    private Dictionary<string, float> skillCooldowns = new Dictionary<string, float>();
    private float globalCooldownTimer = 0f;

    // 事件系统
    public static System.Action<string> OnSkillLearned;
    public static System.Action<string> OnSkillUsed;
    public static System.Action<string> OnSkillCooldownReady;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeSkillDatabase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        UpdateCooldowns();
    }

    /// <summary>
    /// 初始化技能数据库
    /// </summary>
    void InitializeSkillDatabase()
    {
        // 主动技能
        RegisterSkill(new SkillData
        {
            id = "fireball",
            name = "火球术",
            description = "发射一个火球，对目标造成火焰伤害",
            type = SkillType.Active,
            targetType = SkillTarget.Single,
            range = 10f,
            manaCost = 20,
            cooldown = 3f,
            damage = 50,
            damageType = DamageType.Fire,
            iconPath = "Icons/skills/fireball",
            animationName = "cast_fireball",
            particleEffect = "Effects/fireball",
            soundEffect = "Sounds/fireball_cast"
        });

        RegisterSkill(new SkillData
        {
            id = "heal",
            name = "治疗术",
            description = "恢复目标的生命值",
            type = SkillType.Active,
            targetType = SkillTarget.Single,
            range = 8f,
            manaCost = 25,
            cooldown = 5f,
            healing = 80,
            iconPath = "Icons/skills/heal",
            animationName = "cast_heal",
            particleEffect = "Effects/heal",
            soundEffect = "Sounds/heal_cast"
        });

        RegisterSkill(new SkillData
        {
            id = "lightning_storm",
            name = "雷暴",
            description = "召唤雷暴打击区域内的所有敌人",
            type = SkillType.Active,
            targetType = SkillTarget.Area,
            range = 6f,
            manaCost = 40,
            cooldown = 8f,
            damage = 30,
            damageType = DamageType.Lightning,
            areaRadius = 3f,
            iconPath = "Icons/skills/lightning_storm",
            animationName = "cast_lightning",
            particleEffect = "Effects/lightning_storm",
            soundEffect = "Sounds/lightning_cast"
        });

        // 被动技能
        RegisterSkill(new SkillData
        {
            id = "attack_boost",
            name = "攻击强化",
            description = "永久增加10%攻击力",
            type = SkillType.Passive,
            statModifiers = new Dictionary<string, float> { { "attack", 0.1f } },
            iconPath = "Icons/skills/attack_boost"
        });

        RegisterSkill(new SkillData
        {
            id = "defense_boost",
            name = "防御强化",
            description = "永久增加15%防御力",
            type = SkillType.Passive,
            statModifiers = new Dictionary<string, float> { { "defense", 0.15f } },
            iconPath = "Icons/skills/defense_boost"
        });

        RegisterSkill(new SkillData
        {
            id = "health_boost",
            name = "生命强化",
            description = "永久增加20%最大生命值",
            type = SkillType.Passive,
            statModifiers = new Dictionary<string, float> { { "maxHealth", 0.2f } },
            iconPath = "Icons/skills/health_boost"
        });

        // 建筑技能
        RegisterSkill(new SkillData
        {
            id = "turret_overcharge",
            name = "炮塔超载",
            description = "临时提升炮塔攻击速度和伤害",
            type = SkillType.Active,
            targetType = SkillTarget.Building,
            range = 5f,
            manaCost = 30,
            cooldown = 15f,
            buffId = "turret_overcharge_buff",
            buffDuration = 10f,
            iconPath = "Icons/skills/turret_overcharge",
            animationName = "activate_overcharge"
        });

        Debug.Log($"技能数据库初始化完成，共注册 {skillDatabase.Count} 个技能");
    }

    /// <summary>
    /// 注册技能到数据库
    /// </summary>
    public void RegisterSkill(SkillData skillData)
    {
        if (!skillDatabase.ContainsKey(skillData.id))
        {
            skillDatabase[skillData.id] = skillData;
            if (enableDebugMode)
                Debug.Log($"注册技能: {skillData.name} ({skillData.id})");
        }
    }

    /// <summary>
    /// 学习技能
    /// </summary>
    public bool LearnSkill(string skillId)
    {
        if (learnedSkills.ContainsKey(skillId))
            return false;

        SkillData skillData = GetSkillData(skillId);
        if (skillData == null)
            return false;

        // 检查学习条件（这里可以添加等级、科技点等要求）
        if (!CanLearnSkill(skillId))
            return false;

        learnedSkills[skillId] = new SkillState
        {
            skillId = skillId,
            level = 1,
            experience = 0
        };

        // 如果是被动技能，立即应用效果
        if (skillData.type == SkillType.Passive)
        {
            ApplyPassiveSkill(skillData);
        }

        OnSkillLearned?.Invoke(skillId);

        if (enableDebugMode)
            Debug.Log($"学习技能: {skillData.name}");

        return true;
    }

    /// <summary>
    /// 使用技能
    /// </summary>
    public bool UseSkill(string skillId, Vector3 targetPosition, GameObject target = null)
    {
        if (!learnedSkills.ContainsKey(skillId))
            return false;

        SkillData skillData = GetSkillData(skillId);
        if (skillData == null || skillData.type != SkillType.Active)
            return false;

        // 检查冷却时间
        if (IsSkillOnCooldown(skillId) || globalCooldownTimer > 0)
            return false;

        // 检查魔法值
        if (!HasEnoughMana(skillData.manaCost))
            return false;

        // 检查目标有效性
        if (!IsValidTarget(skillData, targetPosition, target))
            return false;

        // 消耗魔法值
        ConsumeMana(skillData.manaCost);

        // 设置冷却时间
        skillCooldowns[skillId] = skillData.cooldown;
        globalCooldownTimer = globalCooldown;

        // 执行技能效果
        ExecuteSkill(skillData, targetPosition, target);

        OnSkillUsed?.Invoke(skillId);

        if (enableDebugMode)
            Debug.Log($"使用技能: {skillData.name}");

        return true;
    }

    /// <summary>
    /// 获取技能数据
    /// </summary>
    public SkillData GetSkillData(string skillId)
    {
        return skillDatabase.ContainsKey(skillId) ? skillDatabase[skillId] : null;
    }

    /// <summary>
    /// 获取已学习的技能
    /// </summary>
    public Dictionary<string, SkillState> GetLearnedSkills()
    {
        return new Dictionary<string, SkillState>(learnedSkills);
    }

    /// <summary>
    /// 检查技能是否在冷却中
    /// </summary>
    public bool IsSkillOnCooldown(string skillId)
    {
        return skillCooldowns.ContainsKey(skillId) && skillCooldowns[skillId] > 0;
    }

    /// <summary>
    /// 获取技能冷却时间
    /// </summary>
    public float GetSkillCooldown(string skillId)
    {
        return skillCooldowns.ContainsKey(skillId) ? skillCooldowns[skillId] : 0f;
    }

    /// <summary>
    /// 检查是否可以学习技能
    /// </summary>
    private bool CanLearnSkill(string skillId)
    {
        // 这里可以添加各种学习条件检查
        // 例如：等级要求、科技点要求、前置技能要求等
        return true; // 暂时允许学习所有技能
    }

    /// <summary>
    /// 检查是否有足够的魔法值
    /// </summary>
    private bool HasEnoughMana(int manaCost)
    {
        // 检查玩家魔法值
        if (GameManager.Instance?.playerData != null)
        {
            return GameManager.Instance.playerData.currentMana >= manaCost;
        }
        return false;
    }

    /// <summary>
    /// 消耗魔法值
    /// </summary>
    private void ConsumeMana(int manaCost)
    {
        if (GameManager.Instance?.playerData != null)
        {
            GameManager.Instance.playerData.currentMana -= manaCost;
        }
    }

    /// <summary>
    /// 检查目标是否有效
    /// </summary>
    private bool IsValidTarget(SkillData skillData, Vector3 targetPosition, GameObject target)
    {
        // 检查距离
        if (Vector3.Distance(transform.position, targetPosition) > skillData.range)
            return false;

        // 根据目标类型检查
        switch (skillData.targetType)
        {
            case SkillTarget.Single:
                return target != null;
            case SkillTarget.Area:
                return true; // 区域技能只需要位置
            case SkillTarget.Building:
                return target != null && target.CompareTag("Building");
            default:
                return false;
        }
    }

    /// <summary>
    /// 执行技能效果
    /// </summary>
    private void ExecuteSkill(SkillData skillData, Vector3 targetPosition, GameObject target)
    {
        // 播放动画
        if (!string.IsNullOrEmpty(skillData.animationName))
        {
            PlayAnimation(skillData.animationName);
        }

        // 播放音效
        if (!string.IsNullOrEmpty(skillData.soundEffect))
        {
            PlaySound(skillData.soundEffect);
        }

        // 播放粒子效果
        if (!string.IsNullOrEmpty(skillData.particleEffect))
        {
            PlayParticleEffect(skillData.particleEffect, targetPosition);
        }

        // 应用技能效果
        switch (skillData.targetType)
        {
            case SkillTarget.Single:
                ApplySingleTargetSkill(skillData, target);
                break;
            case SkillTarget.Area:
                ApplyAreaSkill(skillData, targetPosition);
                break;
            case SkillTarget.Building:
                ApplyBuildingSkill(skillData, target);
                break;
        }
    }

    /// <summary>
    /// 应用单体目标技能
    /// </summary>
    private void ApplySingleTargetSkill(SkillData skillData, GameObject target)
    {
        if (skillData.damage > 0)
        {
            // 造成伤害
            ApplyDamage(target, skillData.damage, skillData.damageType);
        }

        if (skillData.healing > 0)
        {
            // 治疗目标
            ApplyHeal(target, skillData.healing);
        }

        if (!string.IsNullOrEmpty(skillData.buffId))
        {
            // 应用Buff
            if (BuffSystem.Instance != null)
            {
                BuffSystem.Instance.ApplyBuff(skillData.buffId, 1f, skillData.buffDuration, target);
            }
        }
    }

    /// <summary>
    /// 应用区域技能
    /// </summary>
    private void ApplyAreaSkill(SkillData skillData, Vector3 center)
    {
        // 查找区域内的所有目标
        Collider[] colliders = Physics.OverlapSphere(center, skillData.areaRadius);
        foreach (Collider collider in colliders)
        {
            GameObject target = collider.gameObject;
            if (IsValidSkillTarget(target))
            {
                ApplySingleTargetSkill(skillData, target);
            }
        }
    }

    /// <summary>
    /// 应用建筑技能
    /// </summary>
    private void ApplyBuildingSkill(SkillData skillData, GameObject building)
    {
        if (!string.IsNullOrEmpty(skillData.buffId) && BuffSystem.Instance != null)
        {
            BuffSystem.Instance.ApplyBuff(skillData.buffId, 1f, skillData.buffDuration, building);
        }
    }

    /// <summary>
    /// 应用被动技能
    /// </summary>
    private void ApplyPassiveSkill(SkillData skillData)
    {
        if (skillData.statModifiers != null && HeroSystem.Instance != null)
        {
            foreach (var modifier in skillData.statModifiers)
            {
                HeroSystem.Instance.ModifyStat(modifier.Key, modifier.Value);
            }
        }
    }

    /// <summary>
    /// 检查是否为有效的技能目标
    /// </summary>
    private bool IsValidSkillTarget(GameObject target)
    {
        // 这里可以添加更复杂的逻辑，比如敌友识别
        return target.CompareTag("Enemy") || target.CompareTag("Unit");
    }

    /// <summary>
    /// 应用伤害
    /// </summary>
    private void ApplyDamage(GameObject target, float damage, DamageType damageType)
    {
        Unit unit = target.GetComponent<Unit>();
        if (unit != null)
        {
            unit.TakeDamage(damage);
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
    }

    /// <summary>
    /// 播放动画
    /// </summary>
    private void PlayAnimation(string animationName)
    {
        // 使用动画系统播放动画
        Animator animator = GetComponent<Animator>();
        if (animator != null)
        {
            animator.Play(animationName);
        }
    }

    /// <summary>
    /// 播放音效
    /// </summary>
    private void PlaySound(string soundName)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySound(soundName);
        }
    }

    /// <summary>
    /// 播放粒子效果
    /// </summary>
    private void PlayParticleEffect(string effectName, Vector3 position)
    {
        if (EffectManager.Instance != null)
        {
            EffectManager.Instance.PlayEffectAtPosition(effectName, position);
        }
    }

    /// <summary>
    /// 更新冷却时间
    /// </summary>
    private void UpdateCooldowns()
    {
        // 更新技能冷却
        List<string> skillsToRemove = new List<string>();
        foreach (var cooldown in skillCooldowns)
        {
            skillCooldowns[cooldown.Key] -= Time.deltaTime;
            if (skillCooldowns[cooldown.Key] <= 0)
            {
                skillsToRemove.Add(cooldown.Key);
                OnSkillCooldownReady?.Invoke(cooldown.Key);
            }
        }

        foreach (string skillId in skillsToRemove)
        {
            skillCooldowns.Remove(skillId);
        }

        // 更新全局冷却
        if (globalCooldownTimer > 0)
        {
            globalCooldownTimer -= Time.deltaTime;
        }
    }
}

/// <summary>
/// 技能数据结构
/// </summary>
[System.Serializable]
public class SkillData
{
    public string id;
    public string name;
    public string description;
    public SkillType type;
    public SkillTarget targetType;
    public float range;
    public int manaCost;
    public float cooldown;
    public float damage;
    public DamageType damageType;
    public float healing;
    public float areaRadius;
    public string buffId;
    public float buffDuration;
    public Dictionary<string, float> statModifiers;
    public string iconPath;
    public string animationName;
    public string particleEffect;
    public string soundEffect;
}

/// <summary>
/// 技能状态数据
/// </summary>
[System.Serializable]
public class SkillState
{
    public string skillId;
    public int level;
    public float experience;
}

/// <summary>
/// 技能类型枚举
/// </summary>
public enum SkillType
{
    Active,    // 主动技能
    Passive    // 被动技能
}

/// <summary>
/// 技能目标类型枚举
/// </summary>
public enum SkillTarget
{
    Single,    // 单体目标
    Area,      // 区域目标
    Building   // 建筑目标
}

/// <summary>
/// 伤害类型枚举
/// </summary>
public enum DamageType
{
    Physical,  // 物理伤害
    Fire,      // 火焰伤害
    Ice,       // 冰霜伤害
    Lightning, // 雷电伤害
    Poison     // 毒素伤害
}
using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 特效管理器
/// 管理游戏中的所有粒子特效、视觉特效和动态效果
/// </summary>
public class EffectManager : MonoBehaviour
{
    [Header("特效系统配置")]
    public bool enableEffects = true;
    public bool enableDebugMode = false;
    public float effectUpdateInterval = 0.1f; // 特效更新间隔（秒）
    
    [Header("特效池配置")]
    public int maxConcurrentEffects = 50;
    public float effectPoolLifeTime = 15f;
    
    [Header("特效预设")]
    public GameObject[] attackEffects;
    public GameObject[] damageEffects;
    public GameObject[] explosionEffects;
    public GameObject[] upgradeEffects;
    public GameObject[] constructionEffects;
    public GameObject[] uiEffects;
    
    // 单例模式
    private static EffectManager _instance;
    public static EffectManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<EffectManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("EffectManager");
                    _instance = go.AddComponent<EffectManager>();
                }
            }
            return _instance;
        }
    }
    
    // 特效数据
    private Dictionary<EffectType, GameObject[]> effectLibraries = new Dictionary<EffectType, GameObject[]>();
    private Dictionary<GameObject, EffectController> activeEffects = new Dictionary<GameObject, EffectController>();
    private Queue<GameObject> effectPool = new Queue<GameObject>();
    private List<GameObject> activeEffectObjects = new List<GameObject>();
    
    // 特效统计
    private EffectStatistics effectStats = new EffectStatistics();
    
    // 事件系统
    public static System.Action<GameObject, EffectType> OnEffectStarted;
    public static System.Action<GameObject, EffectType> OnEffectCompleted;
    public static System.Action<GameObject, EffectType, float> OnEffectProgressUpdated;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
        
        InitializeEffectLibraries();
        InitializeEffectPool();
    }
    
    void Start()
    {
        SetupEventListeners();
    }
    
    void Update()
    {
        if (enableEffects)
        {
            UpdateActiveEffects();
            CleanupEffectPool();
        }
    }
    
    /// <summary>
    /// 初始化特效库
    /// </summary>
    void InitializeEffectLibraries()
    {
        effectLibraries.Clear();
        
        if (attackEffects != null)
        {
            effectLibraries[EffectType.Attack] = attackEffects;
        }
        
        if (damageEffects != null)
        {
            effectLibraries[EffectType.Damage] = damageEffects;
        }
        
        if (explosionEffects != null)
        {
            effectLibraries[EffectType.Explosion] = explosionEffects;
        }
        
        if (upgradeEffects != null)
        {
            effectLibraries[EffectType.Upgrade] = upgradeEffects;
        }
        
        if (constructionEffects != null)
        {
            effectLibraries[EffectType.Construction] = constructionEffects;
        }
        
        if (uiEffects != null)
        {
            effectLibraries[EffectType.UI] = uiEffects;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"特效库初始化完成，共 {effectLibraries.Count} 个特效类型");
        }
    }
    
    /// <summary>
    /// 初始化特效池
    /// </summary>
    void InitializeEffectPool()
    {
        // 为每种特效类型预创建对象
        foreach (var kvp in effectLibraries)
        {
            GameObject[] effects = kvp.Value;
            if (effects != null)
            {
                foreach (var effect in effects)
                {
                    if (effect != null)
                    {
                        GameObject poolObject = Instantiate(effect);
                        poolObject.SetActive(false);
                        poolObject.transform.SetParent(transform);
                        effectPool.Enqueue(poolObject);
                    }
                }
            }
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"特效池初始化完成，共 {effectPool.Count} 个特效对象");
        }
    }
    
    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 战斗事件
        UnifiedAttackSystem.OnAttackStarted += OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted += OnAttackCompleted;
        UnifiedAttackSystem.OnDamageDealt += OnDamageDealt;
        
        // 建筑事件
        BuildingUpgradeSystem.OnBuildingUpgraded += OnBuildingUpgraded;
        
        // 游戏状态事件
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
    }
    
    /// <summary>
    /// 播放特效
    /// </summary>
    public void PlayEffect(EffectType effectType, Vector3 position, Quaternion rotation = default, int index = 0)
    {
        if (!enableEffects) return;
        
        GameObject effectPrefab = GetEffectPrefab(effectType, index);
        if (effectPrefab == null) return;
        
        GameObject effectObject = GetEffectFromPool();
        if (effectObject == null) return;
        
        // 设置特效位置和旋转
        effectObject.transform.position = position;
        effectObject.transform.rotation = rotation;
        effectObject.SetActive(true);
        
        // 创建特效控制器
        EffectController controller = new EffectController(effectObject, effectType);
        activeEffects[effectObject] = controller;
        activeEffectObjects.Add(effectObject);
        
        // 启动特效
        controller.StartEffect();
        
        if (enableDebugMode)
        {
            Debug.Log($"播放特效: {effectType} 在位置 {position}");
        }
        
        OnEffectStarted?.Invoke(effectObject, effectType);
    }
    
    /// <summary>
    /// 播放攻击特效
    /// </summary>
    public void PlayAttackEffect(Vector3 position, AttackEffectType attackEffectType = AttackEffectType.Normal)
    {
        PlayEffect(EffectType.Attack, position, default, (int)attackEffectType);
    }
    
    /// <summary>
    /// 播放伤害特效
    /// </summary>
    public void PlayDamageEffect(Vector3 position, DamageEffectType damageEffectType = DamageEffectType.Normal)
    {
        PlayEffect(EffectType.Damage, position, default, (int)damageEffectType);
    }
    
    /// <summary>
    /// 播放爆炸特效
    /// </summary>
    public void PlayExplosionEffect(Vector3 position, ExplosionEffectType explosionEffectType = ExplosionEffectType.Normal)
    {
        PlayEffect(EffectType.Explosion, position, default, (int)explosionEffectType);
    }
    
    /// <summary>
    /// 播放升级特效
    /// </summary>
    public void PlayUpgradeEffect(Vector3 position, UpgradeEffectType upgradeEffectType = UpgradeEffectType.Normal)
    {
        PlayEffect(EffectType.Upgrade, position, default, (int)upgradeEffectType);
    }
    
    /// <summary>
    /// 播放建造特效
    /// </summary>
    public void PlayConstructionEffect(Vector3 position, ConstructionEffectType constructionEffectType = ConstructionEffectType.Normal)
    {
        PlayEffect(EffectType.Construction, position, default, (int)constructionEffectType);
    }
    
    /// <summary>
    /// 播放UI特效
    /// </summary>
    public void PlayUIEffect(GameObject uiElement, UIEffectType uiEffectType = UIEffectType.Highlight)
    {
        if (uiElement == null) return;
        
        PlayEffect(EffectType.UI, uiElement.transform.position, uiElement.transform.rotation, (int)uiEffectType);
    }
    
    /// <summary>
    /// 停止特效
    /// </summary>
    public void StopEffect(GameObject effectObject)
    {
        if (effectObject == null) return;
        
        if (activeEffects.ContainsKey(effectObject))
        {
            EffectController controller = activeEffects[effectObject];
            controller.StopEffect();
            
            activeEffects.Remove(effectObject);
            activeEffectObjects.Remove(effectObject);
            
            // 返回池中
            ReturnEffectToPool(effectObject);
            
            if (enableDebugMode)
            {
                Debug.Log($"停止特效: {effectObject.name}");
            }
        }
    }
    
    /// <summary>
    /// 停止所有特效
    /// </summary>
    public void StopAllEffects()
    {
        var effectsToStop = new List<GameObject>(activeEffectObjects);
        
        foreach (var effectObject in effectsToStop)
        {
            StopEffect(effectObject);
        }
        
        if (enableDebugMode)
        {
            Debug.Log("停止所有特效");
        }
    }
    
    /// <summary>
    /// 获取特效预制体
    /// </summary>
    GameObject GetEffectPrefab(EffectType effectType, int index)
    {
        if (!effectLibraries.ContainsKey(effectType)) return null;
        
        GameObject[] effects = effectLibraries[effectType];
        if (effects == null || index >= effects.Length) return null;
        
        return effects[index];
    }
    
    /// <summary>
    /// 从池中获取特效对象
    /// </summary>
    GameObject GetEffectFromPool()
    {
        if (effectPool.Count > 0)
        {
            return effectPool.Dequeue();
        }
        
        // 如果池中没有对象，创建一个新的
        return new GameObject("Effect_Temp");
    }
    
    /// <summary>
    /// 将特效对象返回池中
    /// </summary>
    void ReturnEffectToPool(GameObject effectObject)
    {
        if (effectObject == null) return;
        
        effectObject.SetActive(false);
        effectObject.transform.SetParent(transform);
        
        if (effectPool.Count < maxConcurrentEffects)
        {
            effectPool.Enqueue(effectObject);
        }
        else
        {
            Destroy(effectObject);
        }
    }
    
    /// <summary>
    /// 更新活跃特效
    /// </summary>
    void UpdateActiveEffects()
    {
        var effectsToRemove = new List<GameObject>();
        
        foreach (var kvp in activeEffects)
        {
            GameObject effectObject = kvp.Key;
            EffectController controller = kvp.Value;
            
            if (effectObject == null)
            {
                effectsToRemove.Add(effectObject);
                continue;
            }
            
            controller.Update();
            
            // 检查特效是否完成
            if (controller.IsCompleted())
            {
                OnEffectCompleted?.Invoke(effectObject, controller.GetEffectType());
                effectsToRemove.Add(effectObject);
            }
            else
            {
                // 更新特效进度
                float progress = controller.GetProgress();
                OnEffectProgressUpdated?.Invoke(effectObject, controller.GetEffectType(), progress);
            }
        }
        
        // 清理完成的特效
        foreach (var effectObject in effectsToRemove)
        {
            StopEffect(effectObject);
        }
    }
    
    /// <summary>
    /// 清理特效池
    /// </summary>
    void CleanupEffectPool()
    {
        // 这里可以添加特效池的清理逻辑
        // 例如：清理长时间未使用的特效对象
    }
    
    // 事件处理方法
    void OnAttackStarted(AttackEvent attackEvent)
    {
        if (attackEvent.attacker != null)
        {
            Vector3 attackPosition = attackEvent.attacker.transform.position;
            PlayAttackEffect(attackPosition, AttackEffectType.Normal);
        }
    }
    
    void OnAttackCompleted(AttackEvent attackEvent)
    {
        // 攻击完成特效
        if (attackEvent.target != null)
        {
            Vector3 targetPosition = attackEvent.target.transform.position;
            PlayDamageEffect(targetPosition, DamageEffectType.Normal);
        }
    }
    
    void OnDamageDealt(Unit attacker, Unit target, float damage)
    {
        if (target != null)
        {
            Vector3 damagePosition = target.transform.position;
            
            // 根据伤害类型选择特效
            DamageEffectType damageType = DamageEffectType.Normal;
            if (damage > attacker.attackPower * 1.5f)
            {
                damageType = DamageEffectType.Critical;
            }
            
            PlayDamageEffect(damagePosition, damageType);
            
            // 如果是致命伤害，播放死亡特效
            if (target.currentHealth <= 0)
            {
                PlayExplosionEffect(damagePosition, ExplosionEffectType.Death);
            }
        }
    }
    
    void OnBuildingUpgraded(Building building, int newLevel)
    {
        if (building != null)
        {
            Vector3 upgradePosition = building.transform.position;
            PlayUpgradeEffect(upgradePosition, UpgradeEffectType.Normal);
        }
    }
    
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 播放游戏结束特效
        Vector3 centerPosition = Vector3.zero; // 这里应该设置为屏幕中心位置
        
        if (result == GameResult.PlayerVictory)
        {
            PlayUIEffect(null, UIEffectType.Victory);
        }
        else
        {
            PlayUIEffect(null, UIEffectType.Defeat);
        }
    }
    
    /// <summary>
    /// 获取特效统计
    /// </summary>
    public EffectStatistics GetEffectStatistics()
    {
        effectStats.activeEffects = activeEffectObjects.Count;
        effectStats.availableEffects = effectPool.Count;
        effectStats.totalEffectTypes = effectLibraries.Count;
        
        return effectStats;
    }
    
    /// <summary>
    /// 重置特效管理器
    /// </summary>
    public void ResetEffectManager()
    {
        StopAllEffects();
        
        if (enableDebugMode)
        {
            Debug.Log("特效管理器重置");
        }
    }
    
    void OnDestroy()
    {
        // 移除事件监听器
        UnifiedAttackSystem.OnAttackStarted -= OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted -= OnAttackCompleted;
        UnifiedAttackSystem.OnDamageDealt -= OnDamageDealt;
        BuildingUpgradeSystem.OnBuildingUpgraded -= OnBuildingUpgraded;
        VictoryConditionSystem.OnGameEnded -= OnGameEnded;
    }
}

/// <summary>
/// 特效类型
/// </summary>
public enum EffectType
{
    Attack,
    Damage,
    Explosion,
    Upgrade,
    Construction,
    UI
}

/// <summary>
/// 攻击特效类型
/// </summary>
public enum AttackEffectType
{
    Normal,
    Critical,
    Miss,
    Special
}

/// <summary>
/// 伤害特效类型
/// </summary>
public enum DamageEffectType
{
    Normal,
    Critical,
    Fire,
    Ice,
    Lightning,
    Poison
}

/// <summary>
/// 爆炸特效类型
/// </summary>
public enum ExplosionEffectType
{
    Normal,
    Large,
    Death,
    Building,
    Unit
}

/// <summary>
/// 升级特效类型
/// </summary>
public enum UpgradeEffectType
{
    Normal,
    Rare,
    Epic,
    Legendary
}

/// <summary>
/// 建造特效类型
/// </summary>
public enum ConstructionEffectType
{
    Normal,
    Fast,
    Special
}

/// <summary>
/// UI特效类型
/// </summary>
public enum UIEffectType
{
    Highlight,
    Pulse,
    Shake,
    Victory,
    Defeat,
    Notification
}

/// <summary>
/// 特效控制器
/// </summary>
public class EffectController
{
    private GameObject effectObject;
    private EffectType effectType;
    private ParticleSystem[] particleSystems;
    private float startTime;
    private float duration;
    private bool isPlaying;
    private bool isCompleted;
    
    public EffectController(GameObject effectObject, EffectType effectType)
    {
        this.effectObject = effectObject;
        this.effectType = effectType;
        this.isPlaying = false;
        this.isCompleted = false;
        
        // 获取粒子系统组件
        particleSystems = effectObject.GetComponentsInChildren<ParticleSystem>();
        
        // 计算特效持续时间
        duration = CalculateEffectDuration();
    }
    
    public void StartEffect()
    {
        if (effectObject == null) return;
        
        isPlaying = true;
        isCompleted = false;
        startTime = Time.time;
        
        // 播放粒子系统
        foreach (var ps in particleSystems)
        {
            if (ps != null)
            {
                ps.Play();
            }
        }
        
        // 播放动画
        Animation animation = effectObject.GetComponent<Animation>();
        if (animation != null)
        {
            animation.Play();
        }
        
        // 播放音效
        AudioSource audioSource = effectObject.GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.Play();
        }
    }
    
    public void StopEffect()
    {
        if (effectObject == null) return;
        
        isPlaying = false;
        isCompleted = true;
        
        // 停止粒子系统
        foreach (var ps in particleSystems)
        {
            if (ps != null)
            {
                ps.Stop();
            }
        }
        
        // 停止动画
        Animation animation = effectObject.GetComponent<Animation>();
        if (animation != null)
        {
            animation.Stop();
        }
        
        // 停止音效
        AudioSource audioSource = effectObject.GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }
    
    public void Update()
    {
        if (!isPlaying || isCompleted) return;
        
        // 检查特效是否完成
        if (duration > 0 && Time.time - startTime >= duration)
        {
            isCompleted = true;
        }
        else
        {
            // 检查粒子系统是否完成
            bool allParticlesStopped = true;
            foreach (var ps in particleSystems)
            {
                if (ps != null && ps.isPlaying)
                {
                    allParticlesStopped = false;
                    break;
                }
            }
            
            if (allParticlesStopped)
            {
                isCompleted = true;
            }
        }
    }
    
    public bool IsCompleted()
    {
        return isCompleted;
    }
    
    public bool IsPlaying()
    {
        return isPlaying && !isCompleted;
    }
    
    public float GetProgress()
    {
        if (!isPlaying || duration <= 0) return 0f;
        
        float elapsed = Time.time - startTime;
        return Mathf.Clamp01(elapsed / duration);
    }
    
    public EffectType GetEffectType()
    {
        return effectType;
    }
    
    private float CalculateEffectDuration()
    {
        float maxDuration = 0f;
        
        // 计算粒子系统持续时间
        foreach (var ps in particleSystems)
        {
            if (ps != null)
            {
                float psDuration = ps.main.duration + ps.main.startLifetime.constantMax;
                maxDuration = Mathf.Max(maxDuration, psDuration);
            }
        }
        
        // 计算动画持续时间
        Animation animation = effectObject.GetComponent<Animation>();
        if (animation != null && animation.clip != null)
        {
            maxDuration = Mathf.Max(maxDuration, animation.clip.length);
        }
        
        return maxDuration;
    }
}

/// <summary>
/// 特效统计
/// </summary>
[System.Serializable]
public class EffectStatistics
{
    public int activeEffects;
    public int availableEffects;
    public int totalEffectTypes;
}

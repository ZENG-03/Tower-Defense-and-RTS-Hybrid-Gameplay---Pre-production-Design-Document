using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 动画管理器
/// 管理游戏中的所有动画播放、状态切换和动画事件
/// </summary>
public class AnimationManager : MonoBehaviour
{
    [Header("动画系统配置")]
    public bool enableAnimation = true;
    public bool enableDebugMode = false;
    public float animationUpdateInterval = 0.1f; // 动画更新间隔（秒）
    
    [Header("动画池配置")]
    public int maxConcurrentAnimations = 20;
    public float animationPoolLifeTime = 10f;
    
    [Header("动画预设")]
    public AnimationClip[] unitAnimations;
    public AnimationClip[] buildingAnimations;
    public AnimationClip[] effectAnimations;
    public AnimationClip[] uiAnimations;
    
    // 单例模式
    private static AnimationManager _instance;
    public static AnimationManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AnimationManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AnimationManager");
                    _instance = go.AddComponent<AnimationManager>();
                }
            }
            return _instance;
        }
    }
    
    // 动画数据
    private Dictionary<AnimationType, AnimationClip[]> animationLibraries = new Dictionary<AnimationType, AnimationClip[]>();
    private Dictionary<GameObject, AnimationController> activeAnimations = new Dictionary<GameObject, AnimationController>();
    private Queue<Animator> animationPool = new Queue<Animator>();
    private List<Animator> activeAnimators = new List<Animator>();
    
    // 动画统计
    private AnimationStatistics animationStats = new AnimationStatistics();
    
    // 事件系统
    public static System.Action<GameObject, AnimationType> OnAnimationStarted;
    public static System.Action<GameObject, AnimationType> OnAnimationCompleted;
    public static System.Action<GameObject, AnimationType, float> OnAnimationProgressUpdated;
    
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
        
        InitializeAnimationLibraries();
        InitializeAnimationPool();
    }
    
    void Start()
    {
        SetupEventListeners();
    }
    
    void Update()
    {
        if (enableAnimation)
        {
            UpdateActiveAnimations();
            CleanupAnimationPool();
        }
    }
    
    /// <summary>
    /// 初始化动画库
    /// </summary>
    void InitializeAnimationLibraries()
    {
        animationLibraries.Clear();
        
        if (unitAnimations != null)
        {
            animationLibraries[AnimationType.Unit] = unitAnimations;
        }
        
        if (buildingAnimations != null)
        {
            animationLibraries[AnimationType.Building] = buildingAnimations;
        }
        
        if (effectAnimations != null)
        {
            animationLibraries[AnimationType.Effect] = effectAnimations;
        }
        
        if (uiAnimations != null)
        {
            animationLibraries[AnimationType.UI] = uiAnimations;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"动画库初始化完成，共 {animationLibraries.Count} 个动画类型");
        }
    }
    
    /// <summary>
    /// 初始化动画池
    /// </summary>
    void InitializeAnimationPool()
    {
        for (int i = 0; i < maxConcurrentAnimations; i++)
        {
            GameObject animatorObject = new GameObject($"Animator_Pool_{i}");
            animatorObject.transform.SetParent(transform);
            
            Animator animator = animatorObject.AddComponent<Animator>();
            Animation animComponent = animatorObject.AddComponent<Animation>();
            
            animatorObject.SetActive(false);
            animationPool.Enqueue(animator);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"动画池初始化完成，共 {maxConcurrentAnimations} 个动画器");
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
    /// 播放动画
    /// </summary>
    public void PlayAnimation(GameObject target, AnimationType animationType, int index = 0, bool loop = false)
    {
        if (!enableAnimation || target == null) return;
        
        AnimationClip clip = GetAnimationClip(animationType, index);
        if (clip == null) return;
        
        AnimationController controller = GetOrCreateAnimationController(target);
        if (controller == null) return;
        
        controller.PlayAnimation(clip, loop);
        
        if (enableDebugMode)
        {
            Debug.Log($"播放动画: {target.name} - {animationType} - {clip.name}");
        }
        
        OnAnimationStarted?.Invoke(target, animationType);
    }
    
    /// <summary>
    /// 播放单位动画
    /// </summary>
    public void PlayUnitAnimation(GameObject unit, UnitAnimationType unitAnimType, bool loop = false)
    {
        if (!enableAnimation || unit == null) return;
        
        AnimationClip clip = GetUnitAnimationClip(unitAnimType);
        if (clip == null) return;
        
        AnimationController controller = GetOrCreateAnimationController(unit);
        if (controller == null) return;
        
        controller.PlayAnimation(clip, loop);
        
        if (enableDebugMode)
        {
            Debug.Log($"播放单位动画: {unit.name} - {unitAnimType}");
        }
        
        OnAnimationStarted?.Invoke(unit, AnimationType.Unit);
    }
    
    /// <summary>
    /// 播放建筑动画
    /// </summary>
    public void PlayBuildingAnimation(GameObject building, BuildingAnimationType buildingAnimType, bool loop = false)
    {
        if (!enableAnimation || building == null) return;
        
        AnimationClip clip = GetBuildingAnimationClip(buildingAnimType);
        if (clip == null) return;
        
        AnimationController controller = GetOrCreateAnimationController(building);
        if (controller == null) return;
        
        controller.PlayAnimation(clip, loop);
        
        if (enableDebugMode)
        {
            Debug.Log($"播放建筑动画: {building.name} - {buildingAnimType}");
        }
        
        OnAnimationStarted?.Invoke(building, AnimationType.Building);
    }
    
    /// <summary>
    /// 播放特效动画
    /// </summary>
    public void PlayEffectAnimation(Vector3 position, EffectAnimationType effectAnimType, bool loop = false)
    {
        if (!enableAnimation) return;
        
        AnimationClip clip = GetEffectAnimationClip(effectAnimType);
        if (clip == null) return;
        
        GameObject effectObject = new GameObject($"Effect_{effectAnimType}");
        effectObject.transform.position = position;
        
        Animator animator = effectObject.AddComponent<Animator>();
        Animation animComponent = effectObject.AddComponent<Animation>();
        
        AnimationController controller = new AnimationController(animator, animComponent);
        controller.PlayAnimation(clip, loop);
        
        // 动画完成后销毁对象
        StartCoroutine(DestroyEffectAfterAnimation(clip.length, effectObject));
        
        if (enableDebugMode)
        {
            Debug.Log($"播放特效动画: {effectAnimType} 在位置 {position}");
        }
        
        OnAnimationStarted?.Invoke(effectObject, AnimationType.Effect);
    }
    
    /// <summary>
    /// 播放UI动画
    /// </summary>
    public void PlayUIAnimation(GameObject uiElement, UIAnimationType uiAnimType, bool loop = false)
    {
        if (!enableAnimation || uiElement == null) return;
        
        AnimationClip clip = GetUIAnimationClip(uiAnimType);
        if (clip == null) return;
        
        AnimationController controller = GetOrCreateAnimationController(uiElement);
        if (controller == null) return;
        
        controller.PlayAnimation(clip, loop);
        
        if (enableDebugMode)
        {
            Debug.Log($"播放UI动画: {uiElement.name} - {uiAnimType}");
        }
        
        OnAnimationStarted?.Invoke(uiElement, AnimationType.UI);
    }
    
    /// <summary>
    /// 停止动画
    /// </summary>
    public void StopAnimation(GameObject target, AnimationType animationType)
    {
        if (!enableAnimation || target == null) return;
        
        if (activeAnimations.ContainsKey(target))
        {
            AnimationController controller = activeAnimations[target];
            controller.StopAnimation();
            
            if (enableDebugMode)
            {
                Debug.Log($"停止动画: {target.name} - {animationType}");
            }
        }
    }
    
    /// <summary>
    /// 暂停动画
    /// </summary>
    public void PauseAnimation(GameObject target)
    {
        if (!enableAnimation || target == null) return;
        
        if (activeAnimations.ContainsKey(target))
        {
            AnimationController controller = activeAnimations[target];
            controller.PauseAnimation();
            
            if (enableDebugMode)
            {
                Debug.Log($"暂停动画: {target.name}");
            }
        }
    }
    
    /// <summary>
    /// 恢复动画
    /// </summary>
    public void ResumeAnimation(GameObject target)
    {
        if (!enableAnimation || target == null) return;
        
        if (activeAnimations.ContainsKey(target))
        {
            AnimationController controller = activeAnimations[target];
            controller.ResumeAnimation();
            
            if (enableDebugMode)
            {
                Debug.Log($"恢复动画: {target.name}");
            }
        }
    }
    
    /// <summary>
    /// 获取或创建动画控制器
    /// </summary>
    AnimationController GetOrCreateAnimationController(GameObject target)
    {
        if (activeAnimations.ContainsKey(target))
        {
            return activeAnimations[target];
        }
        
        Animator animator = target.GetComponent<Animator>();
        Animation animComponent = target.GetComponent<Animation>();
        
        if (animator == null)
        {
            animator = target.AddComponent<Animator>();
        }
        
        if (animComponent == null)
        {
            animComponent = target.AddComponent<Animation>();
        }
        
        AnimationController controller = new AnimationController(animator, animComponent);
        activeAnimations[target] = controller;
        
        return controller;
    }
    
    /// <summary>
    /// 获取动画片段
    /// </summary>
    AnimationClip GetAnimationClip(AnimationType animationType, int index)
    {
        if (!animationLibraries.ContainsKey(animationType)) return null;
        
        AnimationClip[] clips = animationLibraries[animationType];
        if (clips == null || index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 获取单位动画片段
    /// </summary>
    AnimationClip GetUnitAnimationClip(UnitAnimationType unitAnimType)
    {
        if (!animationLibraries.ContainsKey(AnimationType.Unit)) return null;
        
        AnimationClip[] clips = animationLibraries[AnimationType.Unit];
        if (clips == null) return null;
        
        int index = (int)unitAnimType;
        if (index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 获取建筑动画片段
    /// </summary>
    AnimationClip GetBuildingAnimationClip(BuildingAnimationType buildingAnimType)
    {
        if (!animationLibraries.ContainsKey(AnimationType.Building)) return null;
        
        AnimationClip[] clips = animationLibraries[AnimationType.Building];
        if (clips == null) return null;
        
        int index = (int)buildingAnimType;
        if (index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 获取特效动画片段
    /// </summary>
    AnimationClip GetEffectAnimationClip(EffectAnimationType effectAnimType)
    {
        if (!animationLibraries.ContainsKey(AnimationType.Effect)) return null;
        
        AnimationClip[] clips = animationLibraries[AnimationType.Effect];
        if (clips == null) return null;
        
        int index = (int)effectAnimType;
        if (index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 获取UI动画片段
    /// </summary>
    AnimationClip GetUIAnimationClip(UIAnimationType uiAnimType)
    {
        if (!animationLibraries.ContainsKey(AnimationType.UI)) return null;
        
        AnimationClip[] clips = animationLibraries[AnimationType.UI];
        if (clips == null) return null;
        
        int index = (int)uiAnimType;
        if (index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 更新活跃动画
    /// </summary>
    void UpdateActiveAnimations()
    {
        var controllersToRemove = new List<GameObject>();
        
        foreach (var kvp in activeAnimations)
        {
            GameObject target = kvp.Key;
            AnimationController controller = kvp.Value;
            
            if (target == null)
            {
                controllersToRemove.Add(target);
                continue;
            }
            
            controller.Update();
            
            // 检查动画是否完成
            if (controller.IsCompleted())
            {
                OnAnimationCompleted?.Invoke(target, controller.GetAnimationType());
                controllersToRemove.Add(target);
            }
            else
            {
                // 更新动画进度
                float progress = controller.GetProgress();
                OnAnimationProgressUpdated?.Invoke(target, controller.GetAnimationType(), progress);
            }
        }
        
        // 清理完成的控制器
        foreach (var target in controllersToRemove)
        {
            activeAnimations.Remove(target);
        }
    }
    
    /// <summary>
    /// 清理动画池
    /// </summary>
    void CleanupAnimationPool()
    {
        // 这里可以添加动画池的清理逻辑
    }
    
    /// <summary>
    /// 销毁特效对象协程
    /// </summary>
    IEnumerator DestroyEffectAfterAnimation(float duration, GameObject effectObject)
    {
        yield return new WaitForSeconds(duration);
        
        if (effectObject != null)
        {
            Destroy(effectObject);
        }
    }
    
    // 事件处理方法
    void OnAttackStarted(AttackEvent attackEvent)
    {
        if (attackEvent.attacker != null)
        {
            PlayUnitAnimation(attackEvent.attacker, UnitAnimationType.Attack, false);
        }
    }
    
    void OnAttackCompleted(AttackEvent attackEvent)
    {
        if (attackEvent.attacker != null)
        {
            PlayUnitAnimation(attackEvent.attacker, UnitAnimationType.Idle, true);
        }
    }
    
    void OnDamageDealt(Unit attacker, Unit target, float damage)
    {
        if (target != null)
        {
            PlayUnitAnimation(target.gameObject, UnitAnimationType.Hit, false);
            
            // 播放伤害特效
            PlayEffectAnimation(target.transform.position, EffectAnimationType.Damage);
        }
    }
    
    void OnBuildingUpgraded(Building building, int newLevel)
    {
        if (building != null)
        {
            PlayBuildingAnimation(building.gameObject, BuildingAnimationType.Upgrade, false);
            
            // 播放升级特效
            PlayEffectAnimation(building.transform.position, EffectAnimationType.Upgrade);
        }
    }
    
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 播放游戏结束动画
        if (result == GameResult.PlayerVictory)
        {
            PlayEffectAnimation(Vector3.zero, EffectAnimationType.Victory);
        }
        else
        {
            PlayEffectAnimation(Vector3.zero, EffectAnimationType.Defeat);
        }
    }
    
    /// <summary>
    /// 获取动画统计
    /// </summary>
    public AnimationStatistics GetAnimationStatistics()
    {
        animationStats.activeAnimations = activeAnimations.Count;
        animationStats.availableAnimators = animationPool.Count;
        animationStats.totalAnimationTypes = animationLibraries.Count;
        
        return animationStats;
    }
    
    /// <summary>
    /// 重置动画管理器
    /// </summary>
    public void ResetAnimationManager()
    {
        // 停止所有动画
        foreach (var kvp in activeAnimations)
        {
            if (kvp.Value != null)
            {
                kvp.Value.StopAnimation();
            }
        }
        
        activeAnimations.Clear();
        
        if (enableDebugMode)
        {
            Debug.Log("动画管理器重置");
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
/// 动画类型
/// </summary>
public enum AnimationType
{
    Unit,
    Building,
    Effect,
    UI
}

/// <summary>
/// 单位动画类型
/// </summary>
public enum UnitAnimationType
{
    Idle,
    Move,
    Attack,
    Hit,
    Death,
    Victory,
    Defeat
}

/// <summary>
/// 建筑动画类型
/// </summary>
public enum BuildingAnimationType
{
    Idle,
    Construction,
    Upgrade,
    Destruction,
    Production,
    Repair
}

/// <summary>
/// 特效动画类型
/// </summary>
public enum EffectAnimationType
{
    Damage,
    CriticalHit,
    Miss,
    Explosion,
    Upgrade,
    Construction,
    Victory,
    Defeat,
    Teleport,
    Shield
}

/// <summary>
/// UI动画类型
/// </summary>
public enum UIAnimationType
{
    FadeIn,
    FadeOut,
    SlideIn,
    SlideOut,
    ScaleIn,
    ScaleOut,
    Shake,
    Pulse,
    Glow
}

/// <summary>
/// 动画控制器
/// </summary>
public class AnimationController
{
    private Animator animator;
    private Animation animationComponent;
    private AnimationClip currentClip;
    private bool isPlaying;
    private bool isPaused;
    private bool isLooping;
    private float startTime;
    private AnimationType animationType;
    
    public AnimationController(Animator animator, Animation animationComponent)
    {
        this.animator = animator;
        this.animationComponent = animationComponent;
        this.isPlaying = false;
        this.isPaused = false;
        this.isLooping = false;
    }
    
    public void PlayAnimation(AnimationClip clip, bool loop = false)
    {
        if (clip == null) return;
        
        currentClip = clip;
        isLooping = loop;
        isPlaying = true;
        isPaused = false;
        startTime = Time.time;
        
        // 播放动画
        if (animationComponent != null)
        {
            animationComponent.clip = clip;
            animationComponent.Play();
        }
        
        if (animator != null)
        {
            animator.Play(clip.name);
        }
    }
    
    public void StopAnimation()
    {
        isPlaying = false;
        isPaused = false;
        
        if (animationComponent != null)
        {
            animationComponent.Stop();
        }
        
        if (animator != null)
        {
            animator.StopPlayback();
        }
    }
    
    public void PauseAnimation()
    {
        if (isPlaying && !isPaused)
        {
            isPaused = true;
            
            if (animationComponent != null)
            {
                animationComponent.enabled = false;
            }
            
            if (animator != null)
            {
                animator.speed = 0f;
            }
        }
    }
    
    public void ResumeAnimation()
    {
        if (isPlaying && isPaused)
        {
            isPaused = false;
            
            if (animationComponent != null)
            {
                animationComponent.enabled = true;
            }
            
            if (animator != null)
            {
                animator.speed = 1f;
            }
        }
    }
    
    public void Update()
    {
        if (!isPlaying || isPaused) return;
        
        // 检查动画是否完成
        if (currentClip != null && Time.time - startTime >= currentClip.length)
        {
            if (isLooping)
            {
                // 循环播放
                startTime = Time.time;
            }
            else
            {
                // 动画完成
                isPlaying = false;
            }
        }
    }
    
    public bool IsCompleted()
    {
        return !isPlaying && !isLooping;
    }
    
    public bool IsPlaying()
    {
        return isPlaying;
    }
    
    public bool IsPaused()
    {
        return isPaused;
    }
    
    public float GetProgress()
    {
        if (!isPlaying || currentClip == null) return 0f;
        
        float elapsed = Time.time - startTime;
        return Mathf.Clamp01(elapsed / currentClip.length);
    }
    
    public AnimationType GetAnimationType()
    {
        return animationType;
    }
    
    public void SetAnimationType(AnimationType type)
    {
        animationType = type;
    }
}

/// <summary>
/// 动画统计
/// </summary>
[System.Serializable]
public class AnimationStatistics
{
    public int activeAnimations;
    public int availableAnimators;
    public int totalAnimationTypes;
}

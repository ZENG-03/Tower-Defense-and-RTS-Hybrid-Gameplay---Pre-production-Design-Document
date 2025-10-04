using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 动画系统
/// 管理游戏中的所有动画效果、过渡和视觉反馈
/// </summary>
public class AnimationSystem : MonoBehaviour
{
    [Header("动画系统配置")]
    public bool enableAnimations = true;
    public float defaultAnimationSpeed = 1f;
    public float uiAnimationSpeed = 1f;
    public float effectAnimationSpeed = 1f;

    // 单例模式
    private static AnimationSystem _instance;
    public static AnimationSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AnimationSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AnimationSystem");
                    _instance = go.AddComponent<AnimationSystem>();
                }
            }
            return _instance;
        }
    }

    // 动画控制器缓存
    private Dictionary<GameObject, Animator> animatorCache = new Dictionary<GameObject, Animator>();
    private Dictionary<GameObject, Animation> animationCache = new Dictionary<GameObject, Animation>();

    // 动画状态管理
    private Dictionary<string, AnimationState> activeAnimations = new Dictionary<string, AnimationState>();
    private List<AnimationRequest> animationQueue = new List<AnimationRequest>();

    // 动画事件
    public static System.Action<string> OnAnimationStarted;
    public static System.Action<string> OnAnimationCompleted;
    public static System.Action<string> OnAnimationCancelled;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        UpdateActiveAnimations();
        ProcessAnimationQueue();
    }

    /// <summary>
    /// 播放动画
    /// </summary>
    public void PlayAnimation(GameObject target, string animationName, float speed = -1f, bool loop = false)
    {
        if (!enableAnimations || target == null)
            return;

        if (speed < 0)
            speed = defaultAnimationSpeed;

        Animator animator = GetOrCacheAnimator(target);
        if (animator != null)
        {
            PlayAnimatorAnimation(animator, animationName, speed, loop);
        }
        else
        {
            Animation animation = GetOrCacheAnimation(target);
            if (animation != null)
            {
                PlayLegacyAnimation(animation, animationName, speed, loop);
            }
        }

        string animationId = GenerateAnimationId(target, animationName);
        OnAnimationStarted?.Invoke(animationId);
    }

    /// <summary>
    /// 播放UI动画
    /// </summary>
    public void PlayUIAnimation(GameObject uiElement, string animationType, float duration = 0.3f)
    {
        if (!enableAnimations || uiElement == null)
            return;

        switch (animationType.ToLower())
        {
            case "fadein":
                StartCoroutine(FadeUI(uiElement, 0f, 1f, duration));
                break;
            case "fadeout":
                StartCoroutine(FadeUI(uiElement, 1f, 0f, duration));
                break;
            case "scalein":
                StartCoroutine(ScaleUI(uiElement, Vector3.zero, Vector3.one, duration));
                break;
            case "scaleout":
                StartCoroutine(ScaleUI(uiElement, Vector3.one, Vector3.zero, duration));
                break;
            case "slidein_left":
                StartCoroutine(SlideUI(uiElement, new Vector3(-100f, 0f, 0f), Vector3.zero, duration));
                break;
            case "slidein_right":
                StartCoroutine(SlideUI(uiElement, new Vector3(100f, 0f, 0f), Vector3.zero, duration));
                break;
            case "bounce":
                StartCoroutine(BounceUI(uiElement, duration));
                break;
        }
    }

    /// <summary>
    /// 播放特效动画
    /// </summary>
    public void PlayEffectAnimation(string effectName, Vector3 position, Quaternion rotation, float duration = 2f)
    {
        if (!enableAnimations)
            return;

        GameObject effectObject = InstantiateEffect(effectName, position, rotation);
        if (effectObject != null)
        {
            Destroy(effectObject, duration);
        }
    }

    /// <summary>
    /// 停止动画
    /// </summary>
    public void StopAnimation(GameObject target, string animationName = "")
    {
        if (target == null)
            return;

        Animator animator = GetOrCacheAnimator(target);
        if (animator != null)
        {
            if (string.IsNullOrEmpty(animationName))
            {
                animator.StopPlayback();
            }
            else
            {
                animator.SetBool(animationName, false);
            }
        }

        Animation animation = GetOrCacheAnimation(target);
        if (animation != null)
        {
            if (string.IsNullOrEmpty(animationName))
            {
                animation.Stop();
            }
            else
            {
                animation.Stop(animationName);
            }
        }

        string animationId = GenerateAnimationId(target, animationName);
        OnAnimationCancelled?.Invoke(animationId);
    }

    /// <summary>
    /// 动画序列播放
    /// </summary>
    public void PlayAnimationSequence(List<AnimationRequest> sequence)
    {
        animationQueue.AddRange(sequence);
    }

    /// <summary>
    /// 创建屏幕震动效果
    /// </summary>
    public void ScreenShake(float intensity, float duration)
    {
        if (!enableAnimations)
            return;

        StartCoroutine(PerformScreenShake(intensity, duration));
    }

    /// <summary>
    /// 创建伤害数字效果
    /// </summary>
    public void ShowDamageNumber(Vector3 position, int damage, Color color, float duration = 1f)
    {
        if (!enableAnimations)
            return;

        GameObject damageText = CreateDamageText(position, damage.ToString(), color);
        StartCoroutine(AnimateDamageText(damageText, duration));
    }

    /// <summary>
    /// 创建治疗数字效果
    /// </summary>
    public void ShowHealNumber(Vector3 position, int heal, Color color, float duration = 1f)
    {
        if (!enableAnimations)
            return;

        GameObject healText = CreateDamageText(position, "+" + heal.ToString(), color);
        StartCoroutine(AnimateDamageText(healText, duration));
    }

    /// <summary>
    /// 获取或缓存Animator组件
    /// </summary>
    private Animator GetOrCacheAnimator(GameObject target)
    {
        if (!animatorCache.ContainsKey(target))
        {
            animatorCache[target] = target.GetComponent<Animator>();
        }
        return animatorCache[target];
    }

    /// <summary>
    /// 获取或缓存Animation组件
    /// </summary>
    private Animation GetOrCacheAnimation(GameObject target)
    {
        if (!animationCache.ContainsKey(target))
        {
            animationCache[target] = target.GetComponent<Animation>();
        }
        return animationCache[target];
    }

    /// <summary>
    /// 播放Animator动画
    /// </summary>
    private void PlayAnimatorAnimation(Animator animator, string animationName, float speed, bool loop)
    {
        animator.speed = speed;
        animator.SetBool("Loop", loop);

        if (loop)
        {
            animator.Play(animationName, 0, 0f);
        }
        else
        {
            animator.SetTrigger(animationName);
        }
    }

    /// <summary>
    /// 播放传统Animation动画
    /// </summary>
    private void PlayLegacyAnimation(Animation animation, string animationName, float speed, bool loop)
    {
        if (animation.GetClip(animationName) != null)
        {
            AnimationState animState = animation[animationName];
            animState.speed = speed;
            animState.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            animation.Play(animationName);
        }
    }

    /// <summary>
    /// 生成动画ID
    /// </summary>
    private string GenerateAnimationId(GameObject target, string animationName)
    {
        return $"{target.GetInstanceID()}_{animationName}";
    }

    /// <summary>
    /// 更新活跃动画
    /// </summary>
    private void UpdateActiveAnimations()
    {
        // 检查动画完成状态
        List<string> completedAnimations = new List<string>();

        foreach (var activeAnim in activeAnimations)
        {
            AnimationState state = activeAnim.Value;
            if (Time.time >= state.endTime)
            {
                completedAnimations.Add(activeAnim.Key);
            }
        }

        foreach (string animId in completedAnimations)
        {
            activeAnimations.Remove(animId);
            OnAnimationCompleted?.Invoke(animId);
        }
    }

    /// <summary>
    /// 处理动画队列
    /// </summary>
    private void ProcessAnimationQueue()
    {
        if (animationQueue.Count == 0)
            return;

        AnimationRequest request = animationQueue[0];
        if (Time.time >= request.startTime)
        {
            PlayAnimation(request.target, request.animationName, request.speed, request.loop);
            animationQueue.RemoveAt(0);
        }
    }

    /// <summary>
    /// UI淡入淡出协程
    /// </summary>
    private System.Collections.IEnumerator FadeUI(GameObject uiElement, float startAlpha, float endAlpha, float duration)
    {
        CanvasGroup canvasGroup = uiElement.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = uiElement.AddComponent<CanvasGroup>();
        }

        float timer = 0f;
        canvasGroup.alpha = startAlpha;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, timer / duration);
            yield return null;
        }

        canvasGroup.alpha = endAlpha;
    }

    /// <summary>
    /// UI缩放协程
    /// </summary>
    private System.Collections.IEnumerator ScaleUI(GameObject uiElement, Vector3 startScale, Vector3 endScale, float duration)
    {
        RectTransform rectTransform = uiElement.GetComponent<RectTransform>();
        if (rectTransform == null)
            yield break;

        float timer = 0f;
        rectTransform.localScale = startScale;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            rectTransform.localScale = Vector3.Lerp(startScale, endScale, timer / duration);
            yield return null;
        }

        rectTransform.localScale = endScale;
    }

    /// <summary>
    /// UI滑动协程
    /// </summary>
    private System.Collections.IEnumerator SlideUI(GameObject uiElement, Vector3 startPos, Vector3 endPos, float duration)
    {
        RectTransform rectTransform = uiElement.GetComponent<RectTransform>();
        if (rectTransform == null)
            yield break;

        float timer = 0f;
        Vector3 originalPos = rectTransform.anchoredPosition;
        rectTransform.anchoredPosition = originalPos + startPos;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            rectTransform.anchoredPosition = Vector3.Lerp(originalPos + startPos, originalPos + endPos, timer / duration);
            yield return null;
        }

        rectTransform.anchoredPosition = originalPos + endPos;
    }

    /// <summary>
    /// UI弹跳协程
    /// </summary>
    private System.Collections.IEnumerator BounceUI(GameObject uiElement, float duration)
    {
        RectTransform rectTransform = uiElement.GetComponent<RectTransform>();
        if (rectTransform == null)
            yield break;

        Vector3 originalScale = rectTransform.localScale;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float scale = 1f + Mathf.Sin(timer / duration * Mathf.PI * 4) * 0.1f;
            rectTransform.localScale = originalScale * scale;
            yield return null;
        }

        rectTransform.localScale = originalScale;
    }

    /// <summary>
    /// 屏幕震动协程
    /// </summary>
    private System.Collections.IEnumerator PerformScreenShake(float intensity, float duration)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
            yield break;

        Vector3 originalPosition = mainCamera.transform.position;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float shakeIntensity = intensity * (1f - timer / duration);
            Vector3 shakeOffset = new Vector3(
                Random.Range(-shakeIntensity, shakeIntensity),
                Random.Range(-shakeIntensity, shakeIntensity),
                0f
            );

            mainCamera.transform.position = originalPosition + shakeOffset;
            yield return null;
        }

        mainCamera.transform.position = originalPosition;
    }

    /// <summary>
    /// 创建伤害数字文本
    /// </summary>
    private GameObject CreateDamageText(Vector3 position, string text, Color color)
    {
        GameObject damageText = new GameObject("DamageText");
        damageText.transform.position = position;

        UnityEngine.UI.Text textComponent = damageText.AddComponent<UnityEngine.UI.Text>();
        textComponent.text = text;
        textComponent.color = color;
        textComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        textComponent.fontSize = 24;
        textComponent.alignment = TextAnchor.MiddleCenter;

        return damageText;
    }

    /// <summary>
    /// 伤害数字动画协程
    /// </summary>
    private System.Collections.IEnumerator AnimateDamageText(GameObject damageText, float duration)
    {
        float timer = 0f;
        Vector3 startPos = damageText.transform.position;
        Vector3 endPos = startPos + Vector3.up * 2f;

        UnityEngine.UI.Text textComponent = damageText.GetComponent<UnityEngine.UI.Text>();
        Color startColor = textComponent.color;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0f);

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float progress = timer / duration;

            damageText.transform.position = Vector3.Lerp(startPos, endPos, progress);
            textComponent.color = Color.Lerp(startColor, endColor, progress);

            yield return null;
        }

        Destroy(damageText);
    }

    /// <summary>
    /// 实例化特效
    /// </summary>
    private GameObject InstantiateEffect(string effectName, Vector3 position, Quaternion rotation)
    {
        GameObject effectPrefab = Resources.Load<GameObject>($"Effects/{effectName}");
        if (effectPrefab != null)
        {
            return Instantiate(effectPrefab, position, rotation);
        }
        return null;
    }
}

/// <summary>
/// 动画状态
/// </summary>
[System.Serializable]
public class AnimationState
{
    public string animationId;
    public float startTime;
    public float endTime;
    public GameObject target;
}

/// <summary>
/// 动画请求
/// </summary>
[System.Serializable]
public class AnimationRequest
{
    public GameObject target;
    public string animationName;
    public float speed = 1f;
    public bool loop = false;
    public float startTime;
    public float delay = 0f;
}
using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 音频管理器
/// 管理游戏中的所有音效和背景音乐播放
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Header("音频配置")]
    public bool enableAudio = true;
    public bool enableDebugMode = false;
    public float masterVolume = 1f;
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.8f;
    public float uiVolume = 0.6f;
    
    [Header("音频源")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    public AudioSource uiSource;
    public AudioSource ambientSource;
    
    [Header("音效库")]
    public AudioClip[] combatSounds;
    public AudioClip[] buildingSounds;
    public AudioClip[] uiSounds;
    public AudioClip[] ambientSounds;
    public AudioClip[] musicTracks;
    
    [Header("音效池配置")]
    public int maxConcurrentSFX = 10;
    public float sfxPoolLifeTime = 5f;
    
    // 单例模式
    private static AudioManager _instance;
    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<AudioManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                }
            }
            return _instance;
        }
    }
    
    // 音效数据
    private Dictionary<AudioType, AudioClip[]> audioLibraries = new Dictionary<AudioType, AudioClip[]>();
    private Queue<AudioSource> sfxPool = new Queue<AudioSource>();
    private List<AudioSource> activeSFXSources = new List<AudioSource>();
    private AudioSource currentMusicSource;
    private Coroutine musicFadeCoroutine;
    
    // 音效统计
    private AudioStatistics audioStats = new AudioStatistics();
    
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
        
        InitializeAudioSources();
        InitializeAudioLibraries();
        InitializeSFXPool();
        SetupEventListeners();
    }
    
    void Start()
    {
        LoadAudioSettings();
        PlayAmbientSound();
    }
    
    void Update()
    {
        UpdateAudioStatistics();
        CleanupSFXPool();
    }
    
    /// <summary>
    /// 初始化音频源
    /// </summary>
    void InitializeAudioSources()
    {
        // 创建音频源
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
        }
        
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume;
        }
        
        if (uiSource == null)
        {
            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.loop = false;
            uiSource.playOnAwake = false;
            uiSource.volume = uiVolume;
        }
        
        if (ambientSource == null)
        {
            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.loop = true;
            ambientSource.playOnAwake = false;
            ambientSource.volume = 0.3f;
        }
    }
    
    /// <summary>
    /// 初始化音频库
    /// </summary>
    void InitializeAudioLibraries()
    {
        audioLibraries.Clear();
        
        if (combatSounds != null)
        {
            audioLibraries[AudioType.Combat] = combatSounds;
        }
        
        if (buildingSounds != null)
        {
            audioLibraries[AudioType.Building] = buildingSounds;
        }
        
        if (uiSounds != null)
        {
            audioLibraries[AudioType.UI] = uiSounds;
        }
        
        if (ambientSounds != null)
        {
            audioLibraries[AudioType.Ambient] = ambientSounds;
        }
        
        if (musicTracks != null)
        {
            audioLibraries[AudioType.Music] = musicTracks;
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"音频库初始化完成，共 {audioLibraries.Count} 个音频类型");
        }
    }
    
    /// <summary>
    /// 初始化音效池
    /// </summary>
    void InitializeSFXPool()
    {
        for (int i = 0; i < maxConcurrentSFX; i++)
        {
            GameObject sfxObject = new GameObject($"SFX_Pool_{i}");
            sfxObject.transform.SetParent(transform);
            
            AudioSource sfxSource = sfxObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume;
            
            sfxPool.Enqueue(sfxSource);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"音效池初始化完成，共 {maxConcurrentSFX} 个音频源");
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
        
        // UI事件
        // 这里需要根据实际的UI系统添加事件监听
        
        // 游戏状态事件
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
    }
    
    /// <summary>
    /// 播放音效
    /// </summary>
    public void PlaySFX(AudioType audioType, int index = 0, float volume = 1f)
    {
        if (!enableAudio) return;
        
        AudioClip clip = GetAudioClip(audioType, index);
        if (clip == null) return;
        
        AudioSource source = GetSFXSource();
        if (source == null) return;
        
        source.clip = clip;
        source.volume = sfxVolume * volume * masterVolume;
        source.Play();
        
        activeSFXSources.Add(source);
        
        if (enableDebugMode)
        {
            Debug.Log($"播放音效: {audioType} - {clip.name}");
        }
    }
    
    /// <summary>
    /// 播放3D音效
    /// </summary>
    public void Play3DSFX(AudioType audioType, Vector3 position, int index = 0, float volume = 1f)
    {
        if (!enableAudio) return;
        
        AudioClip clip = GetAudioClip(audioType, index);
        if (clip == null) return;
        
        AudioSource source = GetSFXSource();
        if (source == null) return;
        
        source.clip = clip;
        source.volume = sfxVolume * volume * masterVolume;
        source.spatialBlend = 1f; // 3D音效
        source.transform.position = position;
        source.Play();
        
        activeSFXSources.Add(source);
        
        if (enableDebugMode)
        {
            Debug.Log($"播放3D音效: {audioType} - {clip.name} 在位置 {position}");
        }
    }
    
    /// <summary>
    /// 播放UI音效
    /// </summary>
    public void PlayUISFX(UISoundType uiSoundType, float volume = 1f)
    {
        if (!enableAudio) return;
        
        AudioClip clip = GetUISoundClip(uiSoundType);
        if (clip == null) return;
        
        uiSource.clip = clip;
        uiSource.volume = uiVolume * volume * masterVolume;
        uiSource.Play();
        
        if (enableDebugMode)
        {
            Debug.Log($"播放UI音效: {uiSoundType} - {clip.name}");
        }
    }
    
    /// <summary>
    /// 播放背景音乐
    /// </summary>
    public void PlayMusic(int trackIndex = 0, bool fadeIn = true)
    {
        if (!enableAudio) return;
        
        if (musicTracks == null || trackIndex >= musicTracks.Length) return;
        
        AudioClip clip = musicTracks[trackIndex];
        if (clip == null) return;
        
        if (fadeIn && currentMusicSource != null && currentMusicSource.isPlaying)
        {
            StartCoroutine(FadeOutMusic(1f, () => {
                PlayMusicImmediate(clip);
            }));
        }
        else
        {
            PlayMusicImmediate(clip);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"播放背景音乐: {clip.name}");
        }
    }
    
    /// <summary>
    /// 立即播放音乐
    /// </summary>
    void PlayMusicImmediate(AudioClip clip)
    {
        musicSource.clip = clip;
        musicSource.volume = musicVolume * masterVolume;
        musicSource.Play();
        currentMusicSource = musicSource;
        
        if (enableDebugMode)
        {
            Debug.Log($"立即播放音乐: {clip.name}");
        }
    }
    
    /// <summary>
    /// 停止背景音乐
    /// </summary>
    public void StopMusic(bool fadeOut = true)
    {
        if (!enableAudio) return;
        
        if (fadeOut && currentMusicSource != null && currentMusicSource.isPlaying)
        {
            StartCoroutine(FadeOutMusic(1f, () => {
                musicSource.Stop();
                currentMusicSource = null;
            }));
        }
        else
        {
            musicSource.Stop();
            currentMusicSource = null;
        }
        
        if (enableDebugMode)
        {
            Debug.Log("停止背景音乐");
        }
    }
    
    /// <summary>
    /// 播放环境音效
    /// </summary>
    public void PlayAmbientSound(int index = 0)
    {
        if (!enableAudio) return;
        
        AudioClip clip = GetAudioClip(AudioType.Ambient, index);
        if (clip == null) return;
        
        ambientSource.clip = clip;
        ambientSource.volume = 0.3f * masterVolume;
        ambientSource.Play();
        
        if (enableDebugMode)
        {
            Debug.Log($"播放环境音效: {clip.name}");
        }
    }
    
    /// <summary>
    /// 停止环境音效
    /// </summary>
    public void StopAmbientSound()
    {
        if (ambientSource != null)
        {
            ambientSource.Stop();
        }
        
        if (enableDebugMode)
        {
            Debug.Log("停止环境音效");
        }
    }
    
    /// <summary>
    /// 设置主音量
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        
        if (enableDebugMode)
        {
            Debug.Log($"设置主音量: {masterVolume}");
        }
    }
    
    /// <summary>
    /// 设置音乐音量
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        UpdateMusicVolume();
        
        if (enableDebugMode)
        {
            Debug.Log($"设置音乐音量: {musicVolume}");
        }
    }
    
    /// <summary>
    /// 设置音效音量
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        UpdateSFXVolume();
        
        if (enableDebugMode)
        {
            Debug.Log($"设置音效音量: {sfxVolume}");
        }
    }
    
    /// <summary>
    /// 设置UI音量
    /// </summary>
    public void SetUIVolume(float volume)
    {
        uiVolume = Mathf.Clamp01(volume);
        UpdateUIVolume();
        
        if (enableDebugMode)
        {
            Debug.Log($"设置UI音量: {uiVolume}");
        }
    }
    
    /// <summary>
    /// 更新所有音量
    /// </summary>
    void UpdateAllVolumes()
    {
        UpdateMusicVolume();
        UpdateSFXVolume();
        UpdateUIVolume();
        UpdateAmbientVolume();
    }
    
    /// <summary>
    /// 更新音乐音量
    /// </summary>
    void UpdateMusicVolume()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicVolume * masterVolume;
        }
    }
    
    /// <summary>
    /// 更新音效音量
    /// </summary>
    void UpdateSFXVolume()
    {
        if (sfxSource != null)
        {
            sfxSource.volume = sfxVolume * masterVolume;
        }
        
        // 更新池中的音效源音量
        foreach (var source in activeSFXSources)
        {
            if (source != null)
            {
                source.volume = sfxVolume * masterVolume;
            }
        }
    }
    
    /// <summary>
    /// 更新UI音量
    /// </summary>
    void UpdateUIVolume()
    {
        if (uiSource != null)
        {
            uiSource.volume = uiVolume * masterVolume;
        }
    }
    
    /// <summary>
    /// 更新环境音量
    /// </summary>
    void UpdateAmbientVolume()
    {
        if (ambientSource != null)
        {
            ambientSource.volume = 0.3f * masterVolume;
        }
    }
    
    /// <summary>
    /// 获取音频片段
    /// </summary>
    AudioClip GetAudioClip(AudioType audioType, int index)
    {
        if (!audioLibraries.ContainsKey(audioType)) return null;
        
        AudioClip[] clips = audioLibraries[audioType];
        if (clips == null || index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 获取UI音效片段
    /// </summary>
    AudioClip GetUISoundClip(UISoundType uiSoundType)
    {
        if (!audioLibraries.ContainsKey(AudioType.UI)) return null;
        
        AudioClip[] clips = audioLibraries[AudioType.UI];
        if (clips == null) return null;
        
        int index = (int)uiSoundType;
        if (index >= clips.Length) return null;
        
        return clips[index];
    }
    
    /// <summary>
    /// 获取音效源
    /// </summary>
    AudioSource GetSFXSource()
    {
        if (sfxPool.Count > 0)
        {
            return sfxPool.Dequeue();
        }
        
        // 如果池中没有可用的源，创建一个新的
        GameObject sfxObject = new GameObject("SFX_Temp");
        sfxObject.transform.SetParent(transform);
        
        AudioSource source = sfxObject.AddComponent<AudioSource>();
        source.loop = false;
        source.playOnAwake = false;
        source.volume = sfxVolume * masterVolume;
        
        return source;
    }
    
    /// <summary>
    /// 清理音效池
    /// </summary>
    void CleanupSFXPool()
    {
        var sourcesToRemove = new List<AudioSource>();
        
        foreach (var source in activeSFXSources)
        {
            if (source == null || !source.isPlaying)
            {
                sourcesToRemove.Add(source);
            }
        }
        
        foreach (var source in sourcesToRemove)
        {
            activeSFXSources.Remove(source);
            
            if (source != null)
            {
                StartCoroutine(ReturnSFXSourceToPool(source));
            }
        }
    }
    
    /// <summary>
    /// 将音效源返回池中
    /// </summary>
    IEnumerator ReturnSFXSourceToPool(AudioSource source)
    {
        yield return new WaitForSeconds(sfxPoolLifeTime);
        
        if (source != null)
        {
            source.Stop();
            source.clip = null;
            
            if (sfxPool.Count < maxConcurrentSFX)
            {
                sfxPool.Enqueue(source);
            }
            else
            {
                Destroy(source.gameObject);
            }
        }
    }
    
    /// <summary>
    /// 音乐淡出协程
    /// </summary>
    IEnumerator FadeOutMusic(float duration, System.Action onComplete = null)
    {
        if (currentMusicSource == null || !currentMusicSource.isPlaying)
        {
            onComplete?.Invoke();
            yield break;
        }
        
        float startVolume = currentMusicSource.volume;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            
            currentMusicSource.volume = Mathf.Lerp(startVolume, 0f, progress);
            
            yield return null;
        }
        
        currentMusicSource.volume = 0f;
        onComplete?.Invoke();
    }
    
    /// <summary>
    /// 更新音频统计
    /// </summary>
    void UpdateAudioStatistics()
    {
        audioStats.activeSFXSources = activeSFXSources.Count;
        audioStats.availableSFXSources = sfxPool.Count;
        audioStats.isMusicPlaying = currentMusicSource != null && currentMusicSource.isPlaying;
        audioStats.isAmbientPlaying = ambientSource != null && ambientSource.isPlaying;
    }
    
    /// <summary>
    /// 加载音频设置
    /// </summary>
    void LoadAudioSettings()
    {
        // 这里可以从PlayerPrefs或其他存储加载音频设置
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 0.8f);
        uiVolume = PlayerPrefs.GetFloat("UIVolume", 0.6f);
        
        UpdateAllVolumes();
    }
    
    /// <summary>
    /// 保存音频设置
    /// </summary>
    public void SaveAudioSettings()
    {
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
        PlayerPrefs.SetFloat("UIVolume", uiVolume);
        PlayerPrefs.Save();
    }
    
    // 事件处理方法
    void OnAttackStarted(AttackEvent attackEvent)
    {
        PlaySFX(AudioType.Combat, 0, 0.8f); // 攻击开始音效
    }
    
    void OnAttackCompleted(AttackEvent attackEvent)
    {
        PlaySFX(AudioType.Combat, 1, 0.6f); // 攻击完成音效
    }
    
    void OnDamageDealt(Unit attacker, Unit target, float damage)
    {
        Play3DSFX(AudioType.Combat, target.transform.position, 2, 0.7f); // 伤害音效
    }
    
    void OnBuildingUpgraded(Building building, int newLevel)
    {
        Play3DSFX(AudioType.Building, building.transform.position, 0, 0.8f); // 建筑升级音效
    }
    
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        if (result == GameResult.PlayerVictory)
        {
            PlayMusic(1, true); // 胜利音乐
        }
        else
        {
            PlayMusic(2, true); // 失败音乐
        }
    }
    
    /// <summary>
    /// 获取音频统计
    /// </summary>
    public AudioStatistics GetAudioStatistics()
    {
        return audioStats;
    }
    
    /// <summary>
    /// 重置音频管理器
    /// </summary>
    public void ResetAudioManager()
    {
        StopMusic(false);
        StopAmbientSound();
        
        foreach (var source in activeSFXSources)
        {
            if (source != null)
            {
                source.Stop();
            }
        }
        
        activeSFXSources.Clear();
        
        if (enableDebugMode)
        {
            Debug.Log("音频管理器重置");
        }
    }
    
    void OnDestroy()
    {
        SaveAudioSettings();
        
        // 移除事件监听器
        UnifiedAttackSystem.OnAttackStarted -= OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted -= OnAttackCompleted;
        UnifiedAttackSystem.OnDamageDealt -= OnDamageDealt;
        BuildingUpgradeSystem.OnBuildingUpgraded -= OnBuildingUpgraded;
        VictoryConditionSystem.OnGameEnded -= OnGameEnded;
    }
}

/// <summary>
/// 音频类型
/// </summary>
public enum AudioType
{
    Combat,
    Building,
    UI,
    Ambient,
    Music
}

/// <summary>
/// UI音效类型
/// </summary>
public enum UISoundType
{
    ButtonClick,
    ButtonHover,
    PanelOpen,
    PanelClose,
    Notification,
    Error,
    Success,
    Warning
}

/// <summary>
/// 音频统计
/// </summary>
[System.Serializable]
public class AudioStatistics
{
    public int activeSFXSources;
    public int availableSFXSources;
    public bool isMusicPlaying;
    public bool isAmbientPlaying;
}

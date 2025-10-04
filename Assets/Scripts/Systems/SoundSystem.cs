using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 音效系统
/// 管理游戏中的所有音效、音乐和音频效果
/// </summary>
public class SoundSystem : MonoBehaviour
{
    [Header("音效系统配置")]
    public bool enableSound = true;
    public bool enableMusic = true;
    public float masterVolume = 1f;
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.8f;
    public float ambientVolume = 0.5f;

    // 单例模式
    private static SoundSystem _instance;
    public static SoundSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SoundSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SoundSystem");
                    _instance = go.AddComponent<SoundSystem>();
                }
            }
            return _instance;
        }
    }

    // 音频源
    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource ambientSource;
    private List<AudioSource> dynamicSources = new List<AudioSource>();

    // 音频资源
    private Dictionary<string, AudioClip> audioLibrary = new Dictionary<string, AudioClip>();
    private Dictionary<string, AudioClip> musicLibrary = new Dictionary<string, AudioClip>();
    private Dictionary<string, AudioClip> sfxLibrary = new Dictionary<string, AudioClip>();
    private Dictionary<string, AudioClip> ambientLibrary = new Dictionary<string, AudioClip>();

    // 播放状态
    private string currentMusic = "";
    private string currentAmbient = "";
    private Dictionary<string, float> soundCooldowns = new Dictionary<string, float>();

    // 音频池
    private Queue<AudioSource> audioSourcePool = new Queue<AudioSource>();
    private const int MAX_POOL_SIZE = 10;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        UpdateCooldowns();
        UpdateDynamicAudio();
    }

    /// <summary>
    /// 初始化音频系统
    /// </summary>
    void InitializeAudioSystem()
    {
        // 创建音频源
        CreateAudioSources();

        // 加载音频资源
        LoadAudioResources();

        // 设置音频混合器
        SetupAudioMixer();
    }

    /// <summary>
    /// 创建音频源
    /// </summary>
    void CreateAudioSources()
    {
        // 音乐音频源
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.volume = musicVolume * masterVolume;
        musicSource.spatialBlend = 0f; // 2D音频

        // 音效音频源
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.volume = sfxVolume * masterVolume;
        sfxSource.spatialBlend = 0f;

        // 环境音音频源
        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.loop = true;
        ambientSource.volume = ambientVolume * masterVolume;
        ambientSource.spatialBlend = 0f;

        // 初始化音频源池
        for (int i = 0; i < MAX_POOL_SIZE; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.volume = sfxVolume * masterVolume;
            audioSourcePool.Enqueue(source);
        }
    }

    /// <summary>
    /// 加载音频资源
    /// </summary>
    void LoadAudioResources()
    {
        // 加载音乐
        LoadMusic("menu_music", "Audio/Music/menu_theme");
        LoadMusic("battle_music", "Audio/Music/battle_theme");
        LoadMusic("victory_music", "Audio/Music/victory_theme");
        LoadMusic("defeat_music", "Audio/Music/defeat_theme");

        // 加载音效
        LoadSFX("button_click", "Audio/SFX/button_click");
        LoadSFX("unit_attack", "Audio/SFX/unit_attack");
        LoadSFX("building_construct", "Audio/SFX/building_construct");
        LoadSFX("resource_collect", "Audio/SFX/resource_collect");
        LoadSFX("level_up", "Audio/SFX/level_up");
        LoadSFX("enemy_death", "Audio/SFX/enemy_death");
        LoadSFX("tower_fire", "Audio/SFX/tower_fire");

        // 加载环境音
        LoadAmbient("forest_ambient", "Audio/Ambient/forest_birds");
        LoadAmbient("battle_ambient", "Audio/Ambient/battle_sounds");
        LoadAmbient("night_ambient", "Audio/Ambient/night_crickets");

        Debug.Log($"音频资源加载完成 - 音乐:{musicLibrary.Count}, 音效:{sfxLibrary.Count}, 环境音:{ambientLibrary.Count}");
    }

    /// <summary>
    /// 设置音频混合器
    /// </summary>
    void SetupAudioMixer()
    {
        // 这里可以设置Unity的AudioMixer进行更精细的音频控制
        // 暂时使用简单的音量控制
    }

    /// <summary>
    /// 加载音乐
    /// </summary>
    public void LoadMusic(string key, string path)
    {
        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            musicLibrary[key] = clip;
            audioLibrary[key] = clip;
        }
        else
        {
            Debug.LogWarning($"无法加载音乐: {path}");
        }
    }

    /// <summary>
    /// 加载音效
    /// </summary>
    public void LoadSFX(string key, string path)
    {
        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            sfxLibrary[key] = clip;
            audioLibrary[key] = clip;
        }
        else
        {
            Debug.LogWarning($"无法加载音效: {path}");
        }
    }

    /// <summary>
    /// 加载环境音
    /// </summary>
    public void LoadAmbient(string key, string path)
    {
        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            ambientLibrary[key] = clip;
            audioLibrary[key] = clip;
        }
        else
        {
            Debug.LogWarning($"无法加载环境音: {path}");
        }
    }

    /// <summary>
    /// 播放音乐
    /// </summary>
    public void PlayMusic(string musicKey, bool fadeIn = true, float fadeTime = 2f)
    {
        if (!enableMusic || !musicLibrary.ContainsKey(musicKey))
            return;

        if (currentMusic == musicKey)
            return;

        currentMusic = musicKey;

        if (fadeIn)
        {
            StartCoroutine(FadeInMusic(musicLibrary[musicKey], fadeTime));
        }
        else
        {
            musicSource.clip = musicLibrary[musicKey];
            musicSource.Play();
        }
    }

    /// <summary>
    /// 停止音乐
    /// </summary>
    public void StopMusic(bool fadeOut = true, float fadeTime = 2f)
    {
        if (fadeOut)
        {
            StartCoroutine(FadeOutMusic(fadeTime));
        }
        else
        {
            musicSource.Stop();
        }
        currentMusic = "";
    }

    /// <summary>
    /// 播放音效
    /// </summary>
    public void PlaySFX(string sfxKey, float volume = 1f, float pitch = 1f)
    {
        if (!enableSound || !sfxLibrary.ContainsKey(sfxKey))
            return;

        // 检查冷却时间
        if (soundCooldowns.ContainsKey(sfxKey) && soundCooldowns[sfxKey] > 0)
            return;

        AudioSource source = GetAvailableAudioSource();
        if (source != null)
        {
            source.clip = sfxLibrary[sfxKey];
            source.volume = sfxVolume * masterVolume * volume;
            source.pitch = pitch;
            source.Play();

            // 设置短暂冷却以避免音效重叠
            soundCooldowns[sfxKey] = 0.1f;
        }
    }

    /// <summary>
    /// 在位置播放3D音效
    /// </summary>
    public void PlaySFXAtPosition(string sfxKey, Vector3 position, float volume = 1f, float range = 10f)
    {
        if (!enableSound || !sfxLibrary.ContainsKey(sfxKey))
            return;

        GameObject tempObject = new GameObject("TempAudio");
        tempObject.transform.position = position;

        AudioSource source = tempObject.AddComponent<AudioSource>();
        source.clip = sfxLibrary[sfxKey];
        source.volume = sfxVolume * masterVolume * volume;
        source.spatialBlend = 1f; // 3D音频
        source.minDistance = 1f;
        source.maxDistance = range;
        source.Play();

        dynamicSources.Add(source);
        Destroy(tempObject, source.clip.length);
    }

    /// <summary>
    /// 播放环境音
    /// </summary>
    public void PlayAmbient(string ambientKey, bool fadeIn = true, float fadeTime = 3f)
    {
        if (!enableSound || !ambientLibrary.ContainsKey(ambientKey))
            return;

        if (currentAmbient == ambientKey)
            return;

        currentAmbient = ambientKey;

        if (fadeIn)
        {
            StartCoroutine(FadeInAmbient(ambientLibrary[ambientKey], fadeTime));
        }
        else
        {
            ambientSource.clip = ambientLibrary[ambientKey];
            ambientSource.Play();
        }
    }

    /// <summary>
    /// 停止环境音
    /// </summary>
    public void StopAmbient(bool fadeOut = true, float fadeTime = 3f)
    {
        if (fadeOut)
        {
            StartCoroutine(FadeOutAmbient(fadeTime));
        }
        else
        {
            ambientSource.Stop();
        }
        currentAmbient = "";
    }

    /// <summary>
    /// 设置主音量
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
    }

    /// <summary>
    /// 设置音乐音量
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        musicSource.volume = musicVolume * masterVolume;
    }

    /// <summary>
    /// 设置音效音量
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        sfxSource.volume = sfxVolume * masterVolume;

        // 更新池中的音频源
        foreach (AudioSource source in audioSourcePool)
        {
            source.volume = sfxVolume * masterVolume;
        }
    }

    /// <summary>
    /// 设置环境音量
    /// </summary>
    public void SetAmbientVolume(float volume)
    {
        ambientVolume = Mathf.Clamp01(volume);
        ambientSource.volume = ambientVolume * masterVolume;
    }

    /// <summary>
    /// 获取可用的音频源
    /// </summary>
    private AudioSource GetAvailableAudioSource()
    {
        if (audioSourcePool.Count > 0)
        {
            AudioSource source = audioSourcePool.Dequeue();
            audioSourcePool.Enqueue(source); // 重新放回池中
            return source;
        }

        // 如果池为空，创建新的音频源
        AudioSource newSource = gameObject.AddComponent<AudioSource>();
        newSource.volume = sfxVolume * masterVolume;
        return newSource;
    }

    /// <summary>
    /// 更新所有音量
    /// </summary>
    private void UpdateAllVolumes()
    {
        musicSource.volume = musicVolume * masterVolume;
        sfxSource.volume = sfxVolume * masterVolume;
        ambientSource.volume = ambientVolume * masterVolume;

        foreach (AudioSource source in audioSourcePool)
        {
            source.volume = sfxVolume * masterVolume;
        }
    }

    /// <summary>
    /// 更新冷却时间
    /// </summary>
    private void UpdateCooldowns()
    {
        List<string> keysToRemove = new List<string>();
        foreach (var cooldown in soundCooldowns)
        {
            soundCooldowns[cooldown.Key] -= Time.deltaTime;
            if (soundCooldowns[cooldown.Key] <= 0)
            {
                keysToRemove.Add(cooldown.Key);
            }
        }

        foreach (string key in keysToRemove)
        {
            soundCooldowns.Remove(key);
        }
    }

    /// <summary>
    /// 更新动态音频
    /// </summary>
    private void UpdateDynamicAudio()
    {
        // 清理已完成的动态音频源
        dynamicSources.RemoveAll(source => !source.isPlaying);
    }

    /// <summary>
    /// 音乐淡入协程
    /// </summary>
    private System.Collections.IEnumerator FadeInMusic(AudioClip clip, float fadeTime)
    {
        musicSource.clip = clip;
        musicSource.volume = 0f;
        musicSource.Play();

        float timer = 0f;
        float targetVolume = musicVolume * masterVolume;

        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(0f, targetVolume, timer / fadeTime);
            yield return null;
        }

        musicSource.volume = targetVolume;
    }

    /// <summary>
    /// 音乐淡出协程
    /// </summary>
    private System.Collections.IEnumerator FadeOutMusic(float fadeTime)
    {
        float startVolume = musicSource.volume;
        float timer = 0f;

        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, timer / fadeTime);
            yield return null;
        }

        musicSource.Stop();
        musicSource.volume = musicVolume * masterVolume;
    }

    /// <summary>
    /// 环境音淡入协程
    /// </summary>
    private System.Collections.IEnumerator FadeInAmbient(AudioClip clip, float fadeTime)
    {
        ambientSource.clip = clip;
        ambientSource.volume = 0f;
        ambientSource.Play();

        float timer = 0f;
        float targetVolume = ambientVolume * masterVolume;

        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            ambientSource.volume = Mathf.Lerp(0f, targetVolume, timer / fadeTime);
            yield return null;
        }

        ambientSource.volume = targetVolume;
    }

    /// <summary>
    /// 环境音淡出协程
    /// </summary>
    private System.Collections.IEnumerator FadeOutAmbient(float fadeTime)
    {
        float startVolume = ambientSource.volume;
        float timer = 0f;

        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            ambientSource.volume = Mathf.Lerp(startVolume, 0f, timer / fadeTime);
            yield return null;
        }

        ambientSource.Stop();
        ambientSource.volume = ambientVolume * masterVolume;
    }

    /// <summary>
    /// 保存音频设置
    /// </summary>
    public void SaveAudioSettings()
    {
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
        PlayerPrefs.SetFloat("AmbientVolume", ambientVolume);
        PlayerPrefs.SetInt("EnableSound", enableSound ? 1 : 0);
        PlayerPrefs.SetInt("EnableMusic", enableMusic ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 加载音频设置
    /// </summary>
    public void LoadAudioSettings()
    {
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 0.8f);
        ambientVolume = PlayerPrefs.GetFloat("AmbientVolume", 0.5f);
        enableSound = PlayerPrefs.GetInt("EnableSound", 1) == 1;
        enableMusic = PlayerPrefs.GetInt("EnableMusic", 1) == 1;

        UpdateAllVolumes();
    }
}
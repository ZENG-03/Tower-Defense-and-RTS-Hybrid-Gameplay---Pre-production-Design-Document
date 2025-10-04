using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Audio;
#if ADDRESSABLES_ENABLED
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

namespace Core
{
    public class AudioManager : MonoBehaviour
    {
        [Header("音频配置")]
        public AudioConfig audioConfig;
        
        [Header("音频源")]
        public AudioSource musicSource;
        public AudioSource sfxSource;
        public AudioSource uiSource;
        public AudioSource musicSourceB; // 用于跨曲目渐变
        
        [Header("音量设置")]
        [Range(0f, 1f)]
        public float masterVolume = 1f;
        [Range(0f, 1f)]
        public float musicVolume = 0.7f;
        [Range(0f, 1f)]
        public float sfxVolume = 1f;
        [Range(0f, 1f)]
        public float uiVolume = 1f;
        
        [Header("混音与平台配置")]
        public AudioMixer audioMixer;
        public AudioMixerGroup musicGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup uiGroup;
        public string platformKeyPrefix = ""; // 例如 Android/IOS/PC，用于 Addressables 键前缀
        
        private Dictionary<string, AudioClip> audioClips = new Dictionary<string, AudioClip>();
        private string currentMusicName;
        private Coroutine musicFadeCoroutine;
        private Coroutine crossfadeCoroutine;
        
        // 动态音乐状态
        public enum MusicState { Calm, Tension, Battle, Victory, Defeat }
        private MusicState currentState = MusicState.Calm;
        public Dictionary<MusicState, string> stateToMusicKey = new Dictionary<MusicState, string>();
        
        public static AudioManager Instance { get; private set; }
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        void Start()
        {
            InitializeAudio();
        }
        
        void InitializeAudio()
        {
            if (audioConfig == null)
            {
                audioConfig = CreateDefaultAudioConfig();
            }
            
            if (musicSource == null)
                musicSource = gameObject.AddComponent<AudioSource>();
            
            if (sfxSource == null)
                sfxSource = gameObject.AddComponent<AudioSource>();
            
            if (uiSource == null)
                uiSource = gameObject.AddComponent<AudioSource>();
            
            if (musicSourceB == null)
                musicSourceB = gameObject.AddComponent<AudioSource>();
            
            // 绑定混音分组
            if (musicGroup != null)
            {
                musicSource.outputAudioMixerGroup = musicGroup;
                musicSourceB.outputAudioMixerGroup = musicGroup;
            }
            if (sfxGroup != null) sfxSource.outputAudioMixerGroup = sfxGroup;
            if (uiGroup != null) uiSource.outputAudioMixerGroup = uiGroup;
            
            LoadAudioClips();
            UpdateVolumes();
            
            Debug.Log("音频管理器初始化完成");
        }
        
        AudioConfig CreateDefaultAudioConfig()
        {
            AudioConfig config = ScriptableObject.CreateInstance<AudioConfig>();
            config.InitializeDefault();
            return config;
        }
        
        void LoadAudioClips()
        {
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio");
            foreach (var clip in clips)
            {
                audioClips[clip.name] = clip;
            }
        }
        
        public void PlayMusic(string musicName)
        {
            if (audioClips.ContainsKey(musicName))
            {
                if (currentMusicName != musicName)
                {
                    musicSource.clip = audioClips[musicName];
                    musicSource.loop = true;
                    musicSource.Play();
                    currentMusicName = musicName;
                }
            }
        }
        
        public void PlayMusicFade(string musicName, float fadeSeconds = 1f)
        {
            if (string.IsNullOrEmpty(musicName)) return;
            if (!audioClips.ContainsKey(musicName))
            {
                // Addressables 异步加载（可选）
#if ADDRESSABLES_ENABLED
                StartCoroutine(LoadAndPlayMusicAddressable(musicName, fadeSeconds));
                return;
#else
                return;
#endif
            }
            if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
            crossfadeCoroutine = StartCoroutine(CrossfadeTo(musicName, fadeSeconds));
        }

        private IEnumerator CrossfadeTo(string musicName, float fadeSeconds)
        {
            if (musicSource.clip == null)
            {
                musicSource.clip = audioClips[musicName];
                musicSource.loop = true;
                musicSource.volume = musicVolume * masterVolume;
                musicSource.Play();
                currentMusicName = musicName;
                yield break;
            }

            // 准备 B 声道
            musicSourceB.clip = audioClips[musicName];
            musicSourceB.loop = true;
            musicSourceB.volume = 0f;
            musicSourceB.Play();

            float elapsed = 0f;
            float aStart = musicSource.volume;
            float bTarget = musicVolume * masterVolume;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeSeconds);
                musicSource.volume = Mathf.Lerp(aStart, 0f, t);
                musicSourceB.volume = Mathf.Lerp(0f, bTarget, t);
                yield return null;
            }
            musicSource.Stop();
            // 交换引用，使 musicSource 始终为主
            var tmp = musicSource;
            musicSource = musicSourceB;
            musicSourceB = tmp;
            currentMusicName = musicName;
        }

        public void StopMusicFade(float fadeSeconds = 0.8f)
        {
            if (musicFadeCoroutine != null) StopCoroutine(musicFadeCoroutine);
            musicFadeCoroutine = StartCoroutine(FadeOut(musicSource, fadeSeconds, () =>
            {
                musicSource.Stop();
                currentMusicName = null;
            }));
        }

        private IEnumerator FadeOut(AudioSource src, float fadeSeconds, System.Action onDone)
        {
            float start = src.volume;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeSeconds);
                src.volume = Mathf.Lerp(start, 0f, t);
                yield return null;
            }
            onDone?.Invoke();
        }
        
        public void PlaySFX(string sfxName)
        {
            if (audioClips.ContainsKey(sfxName))
            {
                sfxSource.PlayOneShot(audioClips[sfxName]);
            }
        }
        
        public void PlayUI(string uiName)
        {
            if (audioClips.ContainsKey(uiName))
            {
                uiSource.PlayOneShot(audioClips[uiName]);
            }
        }
        
        public void StopMusic()
        {
            musicSource.Stop();
            currentMusicName = null;
        }
        
        public void PauseMusic()
        {
            musicSource.Pause();
        }
        
        public void ResumeMusic()
        {
            musicSource.UnPause();
        }

        // 动态音乐状态机：根据状态映射曲目并跨淡切换
        public void SetMusicState(MusicState state, float fadeSeconds = 1f)
        {
            if (currentState == state) return;
            currentState = state;
            if (stateToMusicKey != null && stateToMusicKey.TryGetValue(state, out var key) && !string.IsNullOrEmpty(key))
            {
                PlayMusicFade(ResolvePlatformKey(key), fadeSeconds);
            }
        }
        
        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }
        
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }
        
        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }
        
        public void SetUIVolume(float volume)
        {
            uiVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }
        
        void UpdateVolumes()
        {
            if (musicSource != null)
                musicSource.volume = musicVolume * masterVolume;
            
            if (sfxSource != null)
                sfxSource.volume = sfxVolume * masterVolume;
            
            if (uiSource != null)
                uiSource.volume = uiVolume * masterVolume;
            
            if (audioMixer != null)
            {
                // 可选：将线性音量转换为 dB（避免-∞）
                audioMixer.SetFloat("MasterVolume", LinearToDb(masterVolume));
                audioMixer.SetFloat("MusicVolume", LinearToDb(musicVolume));
                audioMixer.SetFloat("SFXVolume", LinearToDb(sfxVolume));
                audioMixer.SetFloat("UIVolume", LinearToDb(uiVolume));
            }
        }

        private float LinearToDb(float v)
        {
            if (v <= 0.0001f) return -80f;
            return 20f * Mathf.Log10(v);
        }

        private string ResolvePlatformKey(string key)
        {
            if (string.IsNullOrEmpty(platformKeyPrefix)) return key;
            return platformKeyPrefix + "/" + key;
        }

#if ADDRESSABLES_ENABLED
        private IEnumerator LoadAndPlayMusicAddressable(string key, float fadeSeconds)
        {
            string finalKey = ResolvePlatformKey(key);
            var handle = Addressables.LoadAssetAsync<AudioClip>(finalKey);
            yield return handle;
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                var clip = handle.Result;
                if (clip != null)
                {
                    audioClips[key] = clip;
                    if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
                    crossfadeCoroutine = StartCoroutine(CrossfadeTo(key, fadeSeconds));
                }
            }
            else
            {
                Debug.LogWarning($"Addressables 加载失败: {finalKey}");
            }
        }
#endif
    }
}

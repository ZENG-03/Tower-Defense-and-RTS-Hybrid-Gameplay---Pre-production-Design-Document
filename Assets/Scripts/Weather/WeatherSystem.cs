using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 动态天气系统
/// 管理天气变化、环境效果和天气对游戏的影响
/// </summary>
public class WeatherSystem : MonoBehaviour
{
    [Header("天气系统配置")]
    public bool enableWeatherSystem = true;
    public bool enableDebugMode = false;
    public float weatherUpdateInterval = 1f; // 天气更新间隔（秒）
    
    [Header("天气参数")]
    public float weatherChangeInterval = 300f; // 5分钟天气变化间隔
    public float weatherTransitionDuration = 60f; // 1分钟天气过渡时间
    public float weatherIntensity = 1f; // 天气强度
    
    [Header("天气效果")]
    public GameObject[] weatherParticles;
    public AudioClip[] weatherSounds;
    public Material[] weatherMaterials;
    
    // 单例模式
    private static WeatherSystem _instance;
    public static WeatherSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<WeatherSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("WeatherSystem");
                    _instance = go.AddComponent<WeatherSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 天气数据
    private WeatherData currentWeather;
    private WeatherData targetWeather;
    private WeatherData previousWeather;
    private List<WeatherData> weatherHistory = new List<WeatherData>();
    
    // 天气状态
    private bool isTransitioning = false;
    private float transitionProgress = 0f;
    private float lastWeatherChange = 0f;
    
    // 天气效果
    private ParticleSystem currentWeatherParticles;
    private AudioSource weatherAudioSource;
    private List<WeatherEffect> activeEffects = new List<WeatherEffect>();
    
    // 天气统计
    private WeatherStatistics weatherStats = new WeatherStatistics();
    
    // 事件系统
    public static System.Action<WeatherType> OnWeatherChanged;
    public static System.Action<WeatherType, WeatherType> OnWeatherTransitionStarted;
    public static System.Action<WeatherType, WeatherType> OnWeatherTransitionCompleted;
    public static System.Action<WeatherEffect> OnWeatherEffectStarted;
    public static System.Action<WeatherEffect> OnWeatherEffectEnded;
    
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
    }
    
    void Start()
    {
        InitializeWeatherSystem();
        SetupEventListeners();
        StartWeatherCycle();
    }
    
    void Update()
    {
        if (enableWeatherSystem)
        {
            UpdateWeatherSystem();
            UpdateWeatherEffects();
            UpdateWeatherTransition();
        }
    }
    
    /// <summary>
    /// 初始化天气系统
    /// </summary>
    void InitializeWeatherSystem()
    {
        // 初始化天气音频源
        weatherAudioSource = gameObject.AddComponent<AudioSource>();
        weatherAudioSource.loop = true;
        weatherAudioSource.volume = 0.3f;
        weatherAudioSource.playOnAwake = false;
        
        // 设置初始天气
        currentWeather = new WeatherData
        {
            weatherType = WeatherType.Clear,
            intensity = 0.5f,
            temperature = 20f,
            humidity = 50f,
            windSpeed = 5f,
            windDirection = Vector3.forward,
            duration = 300f,
            startTime = Time.time
        };
        
        targetWeather = currentWeather;
        previousWeather = currentWeather;
        
        weatherHistory.Clear();
        activeEffects.Clear();
        
        if (enableDebugMode)
        {
            Debug.Log("天气系统初始化完成");
        }
    }
    
    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 游戏事件
        UnifiedAttackSystem.OnAttackStarted += OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted += OnAttackCompleted;
        BuildingUpgradeSystem.OnBuildingUpgraded += OnBuildingUpgraded;
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
    }
    
    /// <summary>
    /// 更新天气系统
    /// </summary>
    void UpdateWeatherSystem()
    {
        // 检查是否需要改变天气
        if (Time.time - lastWeatherChange > weatherChangeInterval && !isTransitioning)
        {
            ChangeWeather();
        }
        
        // 更新天气统计
        UpdateWeatherStatistics();
    }
    
    /// <summary>
    /// 更新天气效果
    /// </summary>
    void UpdateWeatherEffects()
    {
        var effectsToRemove = new List<WeatherEffect>();
        
        foreach (var effect in activeEffects)
        {
            effect.Update();
            
            if (effect.IsCompleted())
            {
                effectsToRemove.Add(effect);
            }
        }
        
        // 移除完成的效果
        foreach (var effect in effectsToRemove)
        {
            activeEffects.Remove(effect);
            OnWeatherEffectEnded?.Invoke(effect);
        }
    }
    
    /// <summary>
    /// 更新天气过渡
    /// </summary>
    void UpdateWeatherTransition()
    {
        if (isTransitioning)
        {
            transitionProgress += Time.deltaTime / weatherTransitionDuration;
            
            if (transitionProgress >= 1f)
            {
                CompleteWeatherTransition();
            }
            else
            {
                UpdateTransitionWeather();
            }
        }
    }
    
    /// <summary>
    /// 改变天气
    /// </summary>
    void ChangeWeather()
    {
        WeatherType newWeatherType = GetRandomWeatherType();
        
        if (newWeatherType != currentWeather.weatherType)
        {
            StartWeatherTransition(newWeatherType);
        }
    }
    
    /// <summary>
    /// 开始天气过渡
    /// </summary>
    void StartWeatherTransition(WeatherType newWeatherType)
    {
        previousWeather = currentWeather;
        targetWeather = GenerateWeatherData(newWeatherType);
        
        isTransitioning = true;
        transitionProgress = 0f;
        lastWeatherChange = Time.time;
        
        if (enableDebugMode)
        {
            Debug.Log($"开始天气过渡: {currentWeather.weatherType} -> {newWeatherType}");
        }
        
        OnWeatherTransitionStarted?.Invoke(currentWeather.weatherType, newWeatherType);
    }
    
    /// <summary>
    /// 更新过渡天气
    /// </summary>
    void UpdateTransitionWeather()
    {
        // 插值计算当前天气参数
        currentWeather.intensity = Mathf.Lerp(previousWeather.intensity, targetWeather.intensity, transitionProgress);
        currentWeather.temperature = Mathf.Lerp(previousWeather.temperature, targetWeather.temperature, transitionProgress);
        currentWeather.humidity = Mathf.Lerp(previousWeather.humidity, targetWeather.humidity, transitionProgress);
        currentWeather.windSpeed = Mathf.Lerp(previousWeather.windSpeed, targetWeather.windSpeed, transitionProgress);
        currentWeather.windDirection = Vector3.Lerp(previousWeather.windDirection, targetWeather.windDirection, transitionProgress);
        
        // 更新天气效果
        UpdateWeatherVisualEffects();
        UpdateWeatherAudioEffects();
    }
    
    /// <summary>
    /// 完成天气过渡
    /// </summary>
    void CompleteWeatherTransition()
    {
        currentWeather = targetWeather;
        isTransitioning = false;
        transitionProgress = 0f;
        
        // 添加到历史记录
        weatherHistory.Add(currentWeather);
        if (weatherHistory.Count > 100) // 限制历史记录数量
        {
            weatherHistory.RemoveAt(0);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"完成天气过渡: {currentWeather.weatherType}");
        }
        
        OnWeatherChanged?.Invoke(currentWeather.weatherType);
        OnWeatherTransitionCompleted?.Invoke(previousWeather.weatherType, currentWeather.weatherType);
    }
    
    /// <summary>
    /// 生成天气数据
    /// </summary>
    WeatherData GenerateWeatherData(WeatherType weatherType)
    {
        WeatherData weather = new WeatherData
        {
            weatherType = weatherType,
            startTime = Time.time,
            duration = Random.Range(180f, 600f) // 3-10分钟
        };
        
        // 根据天气类型设置参数
        switch (weatherType)
        {
            case WeatherType.Clear:
                weather.intensity = Random.Range(0.1f, 0.3f);
                weather.temperature = Random.Range(20f, 30f);
                weather.humidity = Random.Range(30f, 60f);
                weather.windSpeed = Random.Range(2f, 8f);
                break;
                
            case WeatherType.Cloudy:
                weather.intensity = Random.Range(0.3f, 0.6f);
                weather.temperature = Random.Range(15f, 25f);
                weather.humidity = Random.Range(60f, 80f);
                weather.windSpeed = Random.Range(5f, 12f);
                break;
                
            case WeatherType.Rain:
                weather.intensity = Random.Range(0.6f, 1f);
                weather.temperature = Random.Range(10f, 20f);
                weather.humidity = Random.Range(80f, 95f);
                weather.windSpeed = Random.Range(8f, 15f);
                break;
                
            case WeatherType.Storm:
                weather.intensity = Random.Range(0.8f, 1f);
                weather.temperature = Random.Range(5f, 15f);
                weather.humidity = Random.Range(90f, 100f);
                weather.windSpeed = Random.Range(15f, 25f);
                break;
                
            case WeatherType.Snow:
                weather.intensity = Random.Range(0.5f, 0.9f);
                weather.temperature = Random.Range(-5f, 5f);
                weather.humidity = Random.Range(70f, 90f);
                weather.windSpeed = Random.Range(3f, 10f);
                break;
                
            case WeatherType.Fog:
                weather.intensity = Random.Range(0.4f, 0.8f);
                weather.temperature = Random.Range(8f, 18f);
                weather.humidity = Random.Range(85f, 100f);
                weather.windSpeed = Random.Range(1f, 5f);
                break;
        }
        
        weather.windDirection = new Vector3(
            Random.Range(-1f, 1f),
            0f,
            Random.Range(-1f, 1f)
        ).normalized;
        
        return weather;
    }
    
    /// <summary>
    /// 更新天气视觉效果
    /// </summary>
    void UpdateWeatherVisualEffects()
    {
        // 更新粒子系统
        if (currentWeatherParticles != null)
        {
            var main = currentWeatherParticles.main;
            main.startLifetime = 2f / currentWeather.windSpeed;
            main.startSpeed = currentWeather.windSpeed * 2f;
        }
        
        // 更新材质
        UpdateWeatherMaterials();
        
        // 更新光照
        UpdateWeatherLighting();
    }
    
    /// <summary>
    /// 更新天气音频效果
    /// </summary>
    void UpdateWeatherAudioEffects()
    {
        if (weatherAudioSource != null)
        {
            weatherAudioSource.volume = currentWeather.intensity * 0.3f;
            weatherAudioSource.pitch = 1f + (currentWeather.windSpeed - 10f) * 0.1f;
        }
    }
    
    /// <summary>
    /// 更新天气材质
    /// </summary>
    void UpdateWeatherMaterials()
    {
        // 这里需要根据实际的材质系统更新材质
        // 例如：调整水面材质、天空盒材质等
    }
    
    /// <summary>
    /// 更新天气光照
    /// </summary>
    void UpdateWeatherLighting()
    {
        Light mainLight = FindObjectOfType<Light>();
        if (mainLight != null)
        {
            // 根据天气调整光照
            float intensityMultiplier = 1f - (currentWeather.intensity * 0.5f);
            mainLight.intensity = Mathf.Lerp(mainLight.intensity, intensityMultiplier, Time.deltaTime);
            
            // 调整光照颜色
            Color lightColor = Color.white;
            switch (currentWeather.weatherType)
            {
                case WeatherType.Clear:
                    lightColor = new Color(1f, 0.95f, 0.8f);
                    break;
                case WeatherType.Cloudy:
                    lightColor = new Color(0.9f, 0.9f, 0.95f);
                    break;
                case WeatherType.Rain:
                    lightColor = new Color(0.8f, 0.85f, 0.9f);
                    break;
                case WeatherType.Storm:
                    lightColor = new Color(0.6f, 0.7f, 0.8f);
                    break;
                case WeatherType.Snow:
                    lightColor = new Color(0.9f, 0.95f, 1f);
                    break;
                case WeatherType.Fog:
                    lightColor = new Color(0.85f, 0.85f, 0.9f);
                    break;
            }
            
            mainLight.color = Color.Lerp(mainLight.color, lightColor, Time.deltaTime);
        }
    }
    
    /// <summary>
    /// 开始天气循环
    /// </summary>
    void StartWeatherCycle()
    {
        // 启动天气粒子系统
        StartWeatherParticles(currentWeather.weatherType);
        
        // 启动天气音效
        StartWeatherAudio(currentWeather.weatherType);
        
        // 启动天气效果
        StartWeatherEffects(currentWeather.weatherType);
    }
    
    /// <summary>
    /// 启动天气粒子系统
    /// </summary>
    void StartWeatherParticles(WeatherType weatherType)
    {
        // 停止当前粒子系统
        if (currentWeatherParticles != null)
        {
            currentWeatherParticles.Stop();
            Destroy(currentWeatherParticles.gameObject);
        }
        
        // 启动新的粒子系统
        int particleIndex = (int)weatherType;
        if (weatherParticles != null && particleIndex < weatherParticles.Length && weatherParticles[particleIndex] != null)
        {
            GameObject particleObject = Instantiate(weatherParticles[particleIndex]);
            currentWeatherParticles = particleObject.GetComponent<ParticleSystem>();
            
            if (currentWeatherParticles != null)
            {
                currentWeatherParticles.Play();
            }
        }
    }
    
    /// <summary>
    /// 启动天气音效
    /// </summary>
    void StartWeatherAudio(WeatherType weatherType)
    {
        if (weatherAudioSource != null)
        {
            int audioIndex = (int)weatherType;
            if (weatherSounds != null && audioIndex < weatherSounds.Length && weatherSounds[audioIndex] != null)
            {
                weatherAudioSource.clip = weatherSounds[audioIndex];
                weatherAudioSource.Play();
            }
        }
    }
    
    /// <summary>
    /// 启动天气效果
    /// </summary>
    void StartWeatherEffects(WeatherType weatherType)
    {
        // 创建天气效果
        WeatherEffect effect = new WeatherEffect
        {
            effectType = weatherType,
            intensity = currentWeather.intensity,
            duration = currentWeather.duration,
            startTime = Time.time
        };
        
        activeEffects.Add(effect);
        OnWeatherEffectStarted?.Invoke(effect);
    }
    
    /// <summary>
    /// 获取随机天气类型
    /// </summary>
    WeatherType GetRandomWeatherType()
    {
        WeatherType[] weatherTypes = { 
            WeatherType.Clear, 
            WeatherType.Cloudy, 
            WeatherType.Rain, 
            WeatherType.Storm, 
            WeatherType.Snow, 
            WeatherType.Fog 
        };
        
        return weatherTypes[Random.Range(0, weatherTypes.Length)];
    }
    
    /// <summary>
    /// 更新天气统计
    /// </summary>
    void UpdateWeatherStatistics()
    {
        weatherStats.currentWeather = currentWeather.weatherType;
        weatherStats.currentIntensity = currentWeather.intensity;
        weatherStats.currentTemperature = currentWeather.temperature;
        weatherStats.currentHumidity = currentWeather.humidity;
        weatherStats.currentWindSpeed = currentWeather.windSpeed;
        weatherStats.isTransitioning = isTransitioning;
        weatherStats.transitionProgress = transitionProgress;
        weatherStats.activeEffects = activeEffects.Count;
    }
    
    // 事件处理方法
    void OnAttackStarted(AttackEvent attackEvent)
    {
        // 天气对攻击的影响
        ApplyWeatherEffectToAttack(attackEvent);
    }
    
    void OnAttackCompleted(AttackEvent attackEvent)
    {
        // 天气对攻击完成的影响
    }
    
    void OnBuildingUpgraded(Building building, int newLevel)
    {
        // 天气对建筑升级的影响
        ApplyWeatherEffectToBuilding(building);
    }
    
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 游戏结束时的天气效果
        if (result == GameResult.PlayerVictory)
        {
            StartWeatherTransition(WeatherType.Clear);
        }
        else
        {
            StartWeatherTransition(WeatherType.Storm);
        }
    }
    
    /// <summary>
    /// 应用天气效果到攻击
    /// </summary>
    void ApplyWeatherEffectToAttack(AttackEvent attackEvent)
    {
        float weatherModifier = 1f;
        
        switch (currentWeather.weatherType)
        {
            case WeatherType.Rain:
                weatherModifier = 0.9f; // 雨天降低攻击精度
                break;
            case WeatherType.Storm:
                weatherModifier = 0.8f; // 暴风雨大幅降低攻击精度
                break;
            case WeatherType.Fog:
                weatherModifier = 0.85f; // 雾天降低攻击精度
                break;
            case WeatherType.Snow:
                weatherModifier = 0.95f; // 雪天轻微降低攻击精度
                break;
        }
        
        // 应用天气修正
        attackEvent.damage *= weatherModifier;
    }
    
    /// <summary>
    /// 应用天气效果到建筑
    /// </summary>
    void ApplyWeatherEffectToBuilding(Building building)
    {
        float weatherModifier = 1f;
        
        switch (currentWeather.weatherType)
        {
            case WeatherType.Rain:
                weatherModifier = 1.1f; // 雨天建筑升级速度提升
                break;
            case WeatherType.Storm:
                weatherModifier = 0.8f; // 暴风雨建筑升级速度降低
                break;
            case WeatherType.Snow:
                weatherModifier = 0.9f; // 雪天建筑升级速度轻微降低
                break;
        }
        
        // 应用天气修正
        // 这里需要根据实际的建筑系统应用修正
    }
    
    // 公共方法
    public WeatherData GetCurrentWeather()
    {
        return currentWeather;
    }
    
    public WeatherData GetTargetWeather()
    {
        return targetWeather;
    }
    
    public List<WeatherData> GetWeatherHistory()
    {
        return new List<WeatherData>(weatherHistory);
    }
    
    public List<WeatherEffect> GetActiveEffects()
    {
        return new List<WeatherEffect>(activeEffects);
    }
    
    public WeatherStatistics GetWeatherStatistics()
    {
        return weatherStats;
    }
    
    public void ForceWeatherChange(WeatherType newWeatherType)
    {
        StartWeatherTransition(newWeatherType);
    }
    
    public void SetWeatherIntensity(float intensity)
    {
        weatherIntensity = Mathf.Clamp01(intensity);
        currentWeather.intensity = weatherIntensity;
    }
    
    /// <summary>
    /// 重置天气系统
    /// </summary>
    public void ResetWeatherSystem()
    {
        // 停止所有效果
        if (currentWeatherParticles != null)
        {
            currentWeatherParticles.Stop();
        }
        
        if (weatherAudioSource != null)
        {
            weatherAudioSource.Stop();
        }
        
        activeEffects.Clear();
        weatherHistory.Clear();
        
        // 重置天气
        currentWeather = GenerateWeatherData(WeatherType.Clear);
        targetWeather = currentWeather;
        previousWeather = currentWeather;
        
        isTransitioning = false;
        transitionProgress = 0f;
        
        if (enableDebugMode)
        {
            Debug.Log("天气系统重置");
        }
    }
    
    void OnDestroy()
    {
        // 移除事件监听器
        UnifiedAttackSystem.OnAttackStarted -= OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted -= OnAttackCompleted;
        BuildingUpgradeSystem.OnBuildingUpgraded -= OnBuildingUpgraded;
        VictoryConditionSystem.OnGameEnded -= OnGameEnded;
    }
}

/// <summary>
/// 天气类型
/// </summary>
public enum WeatherType
{
    Clear,
    Cloudy,
    Rain,
    Storm,
    Snow,
    Fog
}

/// <summary>
/// 天气数据
/// </summary>
[System.Serializable]
public class WeatherData
{
    public WeatherType weatherType;
    public float intensity;
    public float temperature;
    public float humidity;
    public float windSpeed;
    public Vector3 windDirection;
    public float duration;
    public float startTime;
}

/// <summary>
/// 天气效果
/// </summary>
[System.Serializable]
public class WeatherEffect
{
    public WeatherType effectType;
    public float intensity;
    public float duration;
    public float startTime;
    public bool isCompleted;
    
    public void Update()
    {
        if (Time.time - startTime >= duration)
        {
            isCompleted = true;
        }
    }
    
    public bool IsCompleted()
    {
        return isCompleted;
    }
}

/// <summary>
/// 天气统计
/// </summary>
[System.Serializable]
public class WeatherStatistics
{
    public WeatherType currentWeather;
    public float currentIntensity;
    public float currentTemperature;
    public float currentHumidity;
    public float currentWindSpeed;
    public bool isTransitioning;
    public float transitionProgress;
    public int activeEffects;
}

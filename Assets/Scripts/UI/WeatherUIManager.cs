using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TD_RTS.UI
{
    /// <summary>
    /// 天气UI管理器
    /// 显示当前天气状态和效果信息
    /// </summary>
    public class WeatherUIManager : MonoBehaviour
    {
        [Header("UI引用")]
        [SerializeField] private GameObject weatherPanel;
        [SerializeField] private Image weatherIcon;
        [SerializeField] private TextMeshProUGUI weatherNameText;
        [SerializeField] private TextMeshProUGUI weatherDescriptionText;
        [SerializeField] private Slider weatherProgressBar;
        [SerializeField] private TextMeshProUGUI timeRemainingText;

        [Header("天气图标")]
        [SerializeField] private Sprite clearIcon;
        [SerializeField] private Sprite rainIcon;
        [SerializeField] private Sprite sandstormIcon;
        [SerializeField] private Sprite thunderstormIcon;
        [SerializeField] private Sprite meteorShowerIcon;
        [SerializeField] private Sprite fogIcon;

        [Header("动画设置")]
        [SerializeField] private float fadeInDuration = 0.5f;
        [SerializeField] private float fadeOutDuration = 0.5f;

        private CanvasGroup canvasGroup;
        private Core.WeatherType currentWeather = Core.WeatherType.Clear;
        private float weatherDuration = 0f;
        private float weatherStartTime = 0f;

        private void Awake()
        {
            canvasGroup = weatherPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = weatherPanel.AddComponent<CanvasGroup>();
            }

            // 初始隐藏
            weatherPanel.SetActive(false);
            canvasGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            // 订阅天气事件
            if (Core.WeatherSystem.Instance != null)
            {
                Core.WeatherSystem.Instance.OnWeatherChanged += OnWeatherChanged;
                Core.WeatherSystem.Instance.OnWeatherEffectApplied += OnWeatherEffectApplied;
                Core.WeatherSystem.Instance.OnWeatherEffectRemoved += OnWeatherEffectRemoved;
            }
        }

        private void OnDisable()
        {
            // 取消订阅天气事件
            if (Core.WeatherSystem.Instance != null)
            {
                Core.WeatherSystem.Instance.OnWeatherChanged -= OnWeatherChanged;
                Core.WeatherSystem.Instance.OnWeatherEffectApplied -= OnWeatherEffectApplied;
                Core.WeatherSystem.Instance.OnWeatherEffectRemoved -= OnWeatherEffectRemoved;
            }
        }

        private void Update()
        {
            if (currentWeather != Core.WeatherType.Clear && weatherDuration > 0f)
            {
                UpdateWeatherProgress();
            }
        }

        /// <summary>
        /// 天气变化事件处理
        /// </summary>
        private void OnWeatherChanged(Core.WeatherType oldWeather, Core.WeatherType newWeather)
        {
            currentWeather = newWeather;

            if (newWeather == Core.WeatherType.Clear)
            {
                // 晴好天气，隐藏UI
                HideWeatherPanel();
            }
            else
            {
                // 有天气效果，显示UI
                ShowWeatherPanel(newWeather);
            }
        }

        /// <summary>
        /// 天气效果应用事件处理
        /// </summary>
        private void OnWeatherEffectApplied(Core.WeatherType weatherType)
        {
            // 可以添加特殊效果，如屏幕闪烁等
            PlayWeatherEffectAnimation(weatherType);
        }

        /// <summary>
        /// 天气效果移除事件处理
        /// </summary>
        private void OnWeatherEffectRemoved(Core.WeatherType weatherType)
        {
            // 效果移除时的处理
        }

        /// <summary>
        /// 显示天气面板
        /// </summary>
        private void ShowWeatherPanel(Core.WeatherType weatherType)
        {
            weatherPanel.SetActive(true);

            // 设置天气信息
            UpdateWeatherDisplay(weatherType);

            // 淡入动画
            StartCoroutine(FadeInPanel());
        }

        /// <summary>
        /// 隐藏天气面板
        /// </summary>
        private void HideWeatherPanel()
        {
            StartCoroutine(FadeOutPanel());
        }

        /// <summary>
        /// 更新天气显示
        /// </summary>
        private void UpdateWeatherDisplay(Core.WeatherType weatherType)
        {
            // 设置图标
            weatherIcon.sprite = GetWeatherIcon(weatherType);

            // 设置名称和描述
            var weatherInfo = GetWeatherInfo(weatherType);
            weatherNameText.text = weatherInfo.name;
            weatherDescriptionText.text = weatherInfo.description;

            // 初始化进度条
            if (Core.WeatherSystem.Instance != null)
            {
                weatherDuration = Core.WeatherSystem.Instance.GetWeatherTimeRemaining();
                weatherStartTime = Time.time;
                UpdateWeatherProgress();
            }
        }

        /// <summary>
        /// 更新天气进度
        /// </summary>
        private void UpdateWeatherProgress()
        {
            if (weatherDuration <= 0f) return;

            float elapsed = Time.time - weatherStartTime;
            float remaining = Mathf.Max(0f, weatherDuration - elapsed);
            float progress = remaining / weatherDuration;

            weatherProgressBar.value = progress;

            // 更新剩余时间文本
            int minutes = Mathf.FloorToInt(remaining / 60f);
            int seconds = Mathf.FloorToInt(remaining % 60f);
            timeRemainingText.text = $"{minutes:00}:{seconds:00}";
        }

        /// <summary>
        /// 获取天气图标
        /// </summary>
        private Sprite GetWeatherIcon(Core.WeatherType weatherType)
        {
            switch (weatherType)
            {
                case Core.WeatherType.Rain:
                    return rainIcon;
                case Core.WeatherType.Sandstorm:
                    return sandstormIcon;
                case Core.WeatherType.Thunderstorm:
                    return thunderstormIcon;
                case Core.WeatherType.MeteorShower:
                    return meteorShowerIcon;
                case Core.WeatherType.Fog:
                    return fogIcon;
                default:
                    return clearIcon;
            }
        }

        /// <summary>
        /// 获取天气信息
        /// </summary>
        private (string name, string description) GetWeatherInfo(Core.WeatherType weatherType)
        {
            switch (weatherType)
            {
                case Core.WeatherType.Rain:
                    return ("暴雨", "防御塔攻击速度降低，地面单位移动速度减慢，资源获取增加");
                case Core.WeatherType.Sandstorm:
                    return ("沙尘暴", "视野范围大幅降低，隐形单位效果增强，所有单位持续受伤");
                case Core.WeatherType.Thunderstorm:
                    return ("雷电风暴", "随机对防御塔造成伤害，机械单位暂时瘫痪");
                case Core.WeatherType.MeteorShower:
                    return ("流星雨", "随机掉落资源或造成范围伤害");
                case Core.WeatherType.Fog:
                    return ("雾气", "视野范围降低，隐形单位效果增强");
                default:
                    return ("晴好", "天气正常，无特殊效果");
            }
        }

        /// <summary>
        /// 播放天气效果动画
        /// </summary>
        private void PlayWeatherEffectAnimation(Core.WeatherType weatherType)
        {
            // 根据天气类型播放不同的动画效果
            switch (weatherType)
            {
                case Core.WeatherType.Thunderstorm:
                    // 屏幕闪烁效果
                    StartCoroutine(ScreenFlash());
                    break;
                case Core.WeatherType.MeteorShower:
                    // 流星划过效果
                    StartCoroutine(MeteorShowerEffect());
                    break;
                case Core.WeatherType.Earthquake:
                    // 屏幕震动效果（通过环境事件系统触发）
                    break;
            }
        }

        /// <summary>
        /// 屏幕闪烁协程
        /// </summary>
        private System.Collections.IEnumerator ScreenFlash()
        {
            // 创建全屏闪烁效果
            GameObject flashObj = new GameObject("WeatherFlash");
            Image flashImage = flashObj.AddComponent<Image>();
            flashImage.color = new Color(1f, 1f, 1f, 0.3f);
            flashObj.transform.SetParent(transform.root, false);

            RectTransform rectTransform = flashObj.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.sizeDelta = Vector2.zero;

            // 闪烁动画
            float flashDuration = 0.2f;
            float elapsed = 0f;

            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.PingPong(elapsed * 10f, 1f) * 0.3f;
                flashImage.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }

            Destroy(flashObj);
        }

        /// <summary>
        /// 流星雨效果协程
        /// </summary>
        private System.Collections.IEnumerator MeteorShowerEffect()
        {
            // 创建流星划过效果
            for (int i = 0; i < 5; i++)
            {
                CreateMeteorTrail();
                yield return new WaitForSeconds(Random.Range(0.1f, 0.3f));
            }
        }

        /// <summary>
        /// 创建流星轨迹
        /// </summary>
        private void CreateMeteorTrail()
        {
            GameObject meteorObj = new GameObject("MeteorTrail");
            Image meteorImage = meteorObj.AddComponent<Image>();
            meteorImage.color = new Color(1f, 0.8f, 0.6f, 0.8f);

            meteorObj.transform.SetParent(transform.root, false);

            RectTransform rectTransform = meteorObj.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(10f, 2f);

            // 随机起始位置（屏幕顶部）
            Vector2 startPos = new Vector2(
                Random.Range(-Screen.width/2, Screen.width/2),
                Screen.height/2 + 50f
            );

            // 随机结束位置（屏幕底部）
            Vector2 endPos = new Vector2(
                startPos.x + Random.Range(-200f, 200f),
                -Screen.height/2 - 50f
            );

            rectTransform.anchoredPosition = startPos;

            // 移动动画
            StartCoroutine(MoveMeteor(meteorObj, startPos, endPos));
        }

        /// <summary>
        /// 移动流星协程
        /// </summary>
        private System.Collections.IEnumerator MoveMeteor(GameObject meteor, Vector2 start, Vector2 end)
        {
            float duration = 0.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                Vector2 currentPos = Vector2.Lerp(start, end, t);
                meteor.GetComponent<RectTransform>().anchoredPosition = currentPos;

                // 淡出效果
                float alpha = 1f - t;
                meteor.GetComponent<Image>().color = new Color(1f, 0.8f, 0.6f, alpha * 0.8f);

                yield return null;
            }

            Destroy(meteor);
        }

        /// <summary>
        /// 面板淡入协程
        /// </summary>
        private System.Collections.IEnumerator FadeInPanel()
        {
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = elapsed / fadeInDuration;
                yield return null;
            }
            canvasGroup.alpha = 1f;
        }

        /// <summary>
        /// 面板淡出协程
        /// </summary>
        private System.Collections.IEnumerator FadeOutPanel()
        {
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - (elapsed / fadeOutDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            weatherPanel.SetActive(false);
        }

        /// <summary>
        /// 强制刷新天气显示
        /// </summary>
        public void RefreshWeatherDisplay()
        {
            if (Core.WeatherSystem.Instance != null)
            {
                Core.WeatherType current = Core.WeatherSystem.Instance.GetCurrentWeather();
                OnWeatherChanged(currentWeather, current);
            }
        }
    }
}
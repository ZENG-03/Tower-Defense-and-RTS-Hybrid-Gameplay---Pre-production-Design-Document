using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Text;
using TMPro;
using System.IO;
using UnityEngine.EventSystems;

namespace TD_RTS.Core
{
    /// <summary>
    /// 基于 Unity UI (Canvas + TextMeshPro) 的 AI 调试面板
    /// - 在运行时自动创建 Canvas（若场景中无 Canvas）并在其上建立调试面板
    /// - 显示 AI 状态 & 小结（左上），显示事件日志（可滚动）
    /// - 快捷键：F9 显示/隐藏，F10 切换日志显示，L 清空日志，PageUp/PageDown 翻页，鼠标滚轮滚动
    /// - 该版本增加：日志过滤、导出为 .txt/.csv/.json、图表导出为 PNG、按日志类别筛选、平滑窗参数调节、图表交互提示
    /// </summary>
    [DisallowMultipleComponent]
    public class AIDebugHUDCanvas : MonoBehaviour
    {
        public KeyCode toggleKey = KeyCode.F9;
        public KeyCode toggleLogKey = KeyCode.F10;
        public KeyCode clearLogKey = KeyCode.L;
        public bool visible = true;
        public float refreshInterval = 0.25f;
        public int maxLogLinesToShow = 40;

        private Canvas canvas;
        private RectTransform panelRt;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI logText;
        private TMP_InputField filterInput;
        private Button exportButton;
        private ScrollRect logScrollRect;
        private RectTransform logContentRt;
        private float lastRefresh = 0f;
        private int logStartIndex = 0;
        private string currentFilter = "";

        // 图表：使用自定义 UI Graphic 绘制高质量折线
        private LineChartGraphic chartGraphic;
        private RectTransform chartRect;
        private int chartW = 220;
        private int chartH = 64;

        // UI elements for extended features
        private UnityEngine.UI.Toggle exportFilteredToggle;
        private UnityEngine.UI.Slider smoothingSlider;
        private TextMeshProUGUI smoothingLabel;
        // 日志类别复选框组（动态生成）
        private readonly Dictionary<AIBehaviorController.LogCategory, UnityEngine.UI.Toggle> categoryToggles = new();
        private readonly HashSet<AIBehaviorController.LogCategory> selectedCategories = new();
        private RectTransform categoryContainerRt;
        private Button exportChartButton;
        // 导出格式选择
        private Dropdown exportFormatDropdown;

        private TextMeshProUGUI chartTooltip; // 图表悬浮提示
        private RectTransform chartTooltipArrowRt;
        private Image chartTooltipArrowImg;

        void Awake()
        {
            BuildUIIfNeeded();
        }

        void BuildUIIfNeeded()
        {
            // 如果脚本挂在预制面板（已生成），复用面板内元素
            if (transform.Find("StatusText") != null)
            {
                statusText = transform.Find("StatusText").GetComponent<TextMeshProUGUI>();
                var fi = transform.Find("FilterInput"); if (fi!=null) filterInput = fi.GetComponent<TMP_InputField>();
                var eb = transform.Find("ExportButton"); if (eb!=null) exportButton = eb.GetComponent<UnityEngine.UI.Button>();
                var tog = transform.Find("ExportFilteredOnlyToggle"); if (tog!=null) exportFilteredToggle = tog.GetComponent<UnityEngine.UI.Toggle>();
                var chart = transform.Find("SurvivalChart"); if (chart!=null) { chartRect = chart.GetComponent<RectTransform>(); chartGraphic = chart.GetComponent<LineChartGraphic>(); if (chartGraphic==null) chartGraphic = chart.gameObject.AddComponent<LineChartGraphic>(); }
                var logScroll = transform.Find("LogScroll"); if (logScroll!=null) logScrollRect = logScroll.GetComponent<UnityEngine.UI.ScrollRect>();
                var content = transform.Find("LogScroll/Viewport/Content"); if (content!=null) logText = content.GetComponent<TextMeshProUGUI>();
                var sld = transform.Find("SmoothingSlider"); if (sld!=null) smoothingSlider = sld.GetComponent<UnityEngine.UI.Slider>();
                var sLabel = transform.Find("SmoothingLabel"); if (sLabel!=null) smoothingLabel = sLabel.GetComponent<TextMeshProUGUI>();
                // 复用已存在的分类切换容器（若有）
                var catCont = transform.Find("CategoryFilters"); if (catCont!=null) categoryContainerRt = catCont.GetComponent<RectTransform>();
                // 复用导出格式下拉（若在 prefab 中存在）
                var fmt = transform.Find("ExportFormatDropdown"); if (fmt!=null) exportFormatDropdown = fmt.GetComponent<Dropdown>();

                // 绑定回调
                if (filterInput != null) filterInput.onValueChanged.AddListener(OnFilterChanged);
                if (exportButton != null) exportButton.onClick.AddListener(OnExportClicked);
                if (smoothingSlider != null) smoothingSlider.onValueChanged.AddListener(OnSmoothingSliderChanged);

                // 初始化滑条与标签
                int defaultWindow = 1; if (AIBehaviorController.Instance!=null && AIBehaviorController.Instance.tuning!=null) defaultWindow = Mathf.Max(1, AIBehaviorController.Instance.tuning.survivalSmoothingWindow);
                if (smoothingSlider != null) { smoothingSlider.minValue = 1; smoothingSlider.maxValue = 20; smoothingSlider.wholeNumbers = true; smoothingSlider.value = defaultWindow; }
                if (smoothingLabel != null) smoothingLabel.text = $"Smooth: {defaultWindow}";

                // 创建类别复选框（若未在 prefab 中存在）
                if (categoryContainerRt == null) CreateCategoryToggles(panelRt);
                else InitializeCategoryTogglesFromContainer(categoryContainerRt);

                return; // 已复用，不再创建新 UI
            }

            // Find existing Canvas
            canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                var go = new GameObject("AI_Debug_Canvas");
                canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                go.AddComponent<CanvasScaler>();
                go.AddComponent<GraphicRaycaster>();
                DontDestroyOnLoad(go);
            }

            // Create panel
            var panelGO = new GameObject("AI_Debug_Panel");
            panelGO.transform.SetParent(canvas.transform, false);
            panelRt = panelGO.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0f, 1f);
            panelRt.anchorMax = new Vector2(0f, 1f);
            panelRt.pivot = new Vector2(0f, 1f);
            panelRt.anchoredPosition = new Vector2(10f, -10f);
            panelRt.sizeDelta = new Vector2(520f, 380f);
            var img = panelGO.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.6f);

            // 状态文本（Status Text）
            var statusGO = new GameObject("StatusText");
            statusGO.transform.SetParent(panelGO.transform, false);
            var stRt = statusGO.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 1f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -8f);
            stRt.sizeDelta = new Vector2(0f, 120f);
            statusText = statusGO.AddComponent<TextMeshProUGUI>();
            statusText.fontSize = 14;
            statusText.color = Color.green;
            statusText.enableWordWrapping = true;
            statusText.richText = true;
            statusText.text = "AI Debug";

            // 过滤输入（TMP 输入框）
            var inputGO = new GameObject("FilterInput");
            inputGO.transform.SetParent(panelGO.transform, false);
            var inpRt = inputGO.AddComponent<RectTransform>();
            inpRt.anchorMin = new Vector2(0f, 1f);
            inpRt.anchorMax = new Vector2(0.6f, 1f);
            inpRt.pivot = new Vector2(0f, 1f);
            inpRt.anchoredPosition = new Vector2(8f, -132f);
            inpRt.sizeDelta = new Vector2(280f, 28f);
            var placeholderGO = new GameObject("Placeholder"); placeholderGO.transform.SetParent(inputGO.transform, false);
            var placeholder = placeholderGO.AddComponent<TextMeshProUGUI>(); placeholder.text = "Filter (contains)..."; placeholder.fontSize = 12; placeholder.color = new Color(0.7f,0.7f,0.7f,1f);
            var inputTextGO = new GameObject("InputText"); inputTextGO.transform.SetParent(inputGO.transform, false);
            var inputText = inputTextGO.AddComponent<TextMeshProUGUI>(); inputText.fontSize = 12; inputText.color = Color.white;
            filterInput = inputGO.AddComponent<TMP_InputField>();
            filterInput.textComponent = inputText; filterInput.placeholder = placeholder; filterInput.onValueChanged.AddListener(OnFilterChanged);

            // 导出按钮（Export button）
            var btnGO = new GameObject("ExportButton"); btnGO.transform.SetParent(panelGO.transform, false);
            var btnRt = btnGO.AddComponent<RectTransform>(); btnRt.anchorMin = new Vector2(1f, 1f); btnRt.anchorMax = new Vector2(1f, 1f); btnRt.pivot = new Vector2(1f, 1f); btnRt.anchoredPosition = new Vector2(-8f, -132f); btnRt.sizeDelta = new Vector2(100f, 28f);
            exportButton = btnGO.AddComponent<Button>(); var btnImg = btnGO.AddComponent<Image>(); btnImg.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
            var btnTextGO = new GameObject("Text"); btnTextGO.transform.SetParent(btnGO.transform, false); var btnText = btnTextGO.AddComponent<TextMeshProUGUI>(); btnText.text = "Export Log"; btnText.alignment = TextAlignmentOptions.Center; btnText.fontSize = 12;
            exportButton.onClick.AddListener(OnExportClicked);

            // 导出图表按钮（Export Chart button (PNG)）
            var expChartGO = new GameObject("ExportChartButton"); expChartGO.transform.SetParent(panelGO.transform, false);
            var expChartRt = expChartGO.AddComponent<RectTransform>(); expChartRt.anchorMin = new Vector2(1f, 1f); expChartRt.anchorMax = new Vector2(1f, 1f); expChartRt.pivot = new Vector2(1f, 1f); expChartRt.anchoredPosition = new Vector2(-8f, -164f); expChartRt.sizeDelta = new Vector2(100f, 24f);
            exportChartButton = expChartGO.AddComponent<Button>(); var ecImg = expChartGO.AddComponent<Image>(); ecImg.color = new Color(0.18f,0.18f,0.18f,0.9f);
            var ecTextGO = new GameObject("Text"); ecTextGO.transform.SetParent(expChartGO.transform, false); var ecText = ecTextGO.AddComponent<TextMeshProUGUI>(); ecText.text = "Export Chart"; ecText.alignment = TextAlignmentOptions.Center; ecText.fontSize = 11;
            exportChartButton.onClick.AddListener(OnExportChartClicked);

            // 类别筛选容器（Category filters container）
            var catContGO = new GameObject("CategoryFilters"); catContGO.transform.SetParent(panelGO.transform, false); categoryContainerRt = catContGO.AddComponent<RectTransform>(); categoryContainerRt.anchorMin = new Vector2(0.62f,1f); categoryContainerRt.anchorMax = new Vector2(1f,1f); categoryContainerRt.pivot = new Vector2(1f,1f); categoryContainerRt.anchoredPosition = new Vector2(-8f,-132f); categoryContainerRt.sizeDelta = new Vector2(180f,60f);
            CreateCategoryToggles(categoryContainerRt);

            // Chart 使用自定义 UI Graphic（LineChartGraphic）绘制（Chart: custom graphic）
            var chartGO = new GameObject("SurvivalChart"); chartGO.transform.SetParent(panelGO.transform, false);
            var chartRt = chartGO.AddComponent<RectTransform>(); chartRt.anchorMin = new Vector2(0.62f, 1f); chartRt.anchorMax = new Vector2(1f, 1f); chartRt.pivot = new Vector2(1f, 1f); chartRt.anchoredPosition = new Vector2(-8f, -8f); chartRt.sizeDelta = new Vector2(180f, 92f);
            chartRect = chartRt;
            chartGraphic = chartGO.AddComponent<LineChartGraphic>();
            chartGraphic.raycastTarget = true; // 用于接收鼠标事件（可扩展为悬浮提示）

            // 创建悬浮提示（隐藏）Tooltip（含箭头）
            var tooltipGO = new GameObject("ChartTooltip"); tooltipGO.transform.SetParent(chartGO.transform, false);
            var ttRt = tooltipGO.AddComponent<RectTransform>(); ttRt.anchorMin = new Vector2(0f,1f); ttRt.anchorMax = new Vector2(0f,1f); ttRt.pivot = new Vector2(0.5f,0f); ttRt.anchoredPosition = new Vector2(0f,0f); ttRt.sizeDelta = new Vector2(88f,28f);
            var ttImg = tooltipGO.AddComponent<Image>(); ttImg.color = new Color(0f,0f,0f,0.85f);
            // 给 tooltip 添加边框（Outline）与阴影（Shadow）以增强可读性
            var ttOutline = tooltipGO.AddComponent<UnityEngine.UI.Outline>(); ttOutline.effectColor = new Color(1f,1f,1f,0.06f); ttOutline.effectDistance = new Vector2(1f,-1f);
            var ttShadow = tooltipGO.AddComponent<UnityEngine.UI.Shadow>(); ttShadow.effectColor = new Color(0f,0f,0f,0.6f); ttShadow.effectDistance = new Vector2(2f,-2f);
            chartTooltip = tooltipGO.AddComponent<TextMeshProUGUI>(); chartTooltip.text = ""; chartTooltip.fontSize = 12; chartTooltip.color = Color.white; chartTooltip.alignment = TextAlignmentOptions.Center;
            chartTooltip.rectTransform.sizeDelta = new Vector2(88f,28f);
            chartTooltip.margin = new Vector4(6,6,6,6);
            chartTooltip.gameObject.SetActive(false);
            // 三角箭头（指向数据点）：程序生成一个小三角形贴图并作为 Image
            var arrowGO = new GameObject("ChartTooltipArrow"); arrowGO.transform.SetParent(chartGO.transform, false);
            chartTooltipArrowRt = arrowGO.AddComponent<RectTransform>(); chartTooltipArrowRt.sizeDelta = new Vector2(12f,6f);
            chartTooltipArrowImg = arrowGO.AddComponent<Image>();
            // 生成三角形纹理
            Texture2D tri = new Texture2D(12,6,TextureFormat.RGBA32,false);
            for (int y=0;y<6;y++){
                for (int x=0;x<12;x++){
                    int mid = 6;
                    int half = Mathf.RoundToInt((float)(6 - y) * (6f/6f));
                    bool inside = (x >= mid - half && x <= mid + half);
                    tri.SetPixel(x,y, inside? new Color(0f,0f,0f,0.85f) : new Color(0,0,0,0));
                }
            }
            tri.Apply();
            var triSprite = Sprite.Create(tri, new Rect(0,0,tri.width, tri.height), new Vector2(0.5f,1f));
            chartTooltipArrowImg.sprite = triSprite; chartTooltipArrowImg.raycastTarget = false; arrowGO.SetActive(false);

            // Smoothing slider
            var sldGO = new GameObject("SmoothingSlider"); sldGO.transform.SetParent(panelGO.transform, false);
            var sldRt = sldGO.AddComponent<RectTransform>(); sldRt.anchorMin = new Vector2(0.62f, 1f); sldRt.anchorMax = new Vector2(1f, 1f); sldRt.pivot = new Vector2(1f, 1f); sldRt.anchoredPosition = new Vector2(-8f, -108f); sldRt.sizeDelta = new Vector2(180f, 20f);
            smoothingSlider = sldGO.AddComponent<UnityEngine.UI.Slider>(); smoothingSlider.minValue = 1; smoothingSlider.maxValue = 20; smoothingSlider.wholeNumbers = true; smoothingSlider.value = 3; smoothingSlider.onValueChanged.AddListener(OnSmoothingSliderChanged);
            // Slider background & fill (simple)
            var sldBg = sldRt.gameObject.AddComponent<UnityEngine.UI.Image>(); sldBg.color = new Color(0.2f,0.2f,0.2f,0.9f);
            // label
            var sLabelGO = new GameObject("SmoothingLabel"); sLabelGO.transform.SetParent(panelGO.transform, false); var sLabelRt = sLabelGO.AddComponent<RectTransform>(); sLabelRt.anchorMin = new Vector2(0.62f,1f); sLabelRt.anchorMax = new Vector2(1f,1f); sLabelRt.pivot=new Vector2(1f,1f); sLabelRt.anchoredPosition = new Vector2(-8f, -92f); sLabelRt.sizeDelta = new Vector2(180f, 16f);
            smoothingLabel = sLabelGO.AddComponent<TextMeshProUGUI>(); smoothingLabel.fontSize = 12; smoothingLabel.color = Color.white; smoothingLabel.text = "Smooth: 3";

            // axis labels for chart
            var axisTop = new GameObject("ChartAxisTop"); axisTop.transform.SetParent(panelGO.transform,false); var atRt = axisTop.AddComponent<RectTransform>(); atRt.anchorMin=new Vector2(0.62f,1f); atRt.anchorMax=new Vector2(0.62f,1f); atRt.pivot=new Vector2(0f,1f); atRt.anchoredPosition=new Vector2(-6f,-8f); atRt.sizeDelta=new Vector2(30f,16f); var atText = axisTop.AddComponent<TextMeshProUGUI>(); atText.text = "1.0"; atText.fontSize=12; atText.color=Color.white;
            var axisBottom = new GameObject("ChartAxisBottom"); axisBottom.transform.SetParent(panelGO.transform,false); var abRt = axisBottom.AddComponent<RectTransform>(); abRt.anchorMin=new Vector2(0.62f,1f); abRt.anchorMax=new Vector2(0.62f,1f); abRt.pivot=new Vector2(0f,1f); abRt.anchoredPosition=new Vector2(-6f,-96f); abRt.sizeDelta=new Vector2(30f,16f); var abText = axisBottom.AddComponent<TextMeshProUGUI>(); abText.text = "0.0"; abText.fontSize=12; abText.color=Color.white;
            // time axis labels
            var tStart = new GameObject("ChartTimeStart"); tStart.transform.SetParent(panelGO.transform,false); var tsRt = tStart.AddComponent<RectTransform>(); tsRt.anchorMin=new Vector2(0.62f,1f); tsRt.anchorMax=new Vector2(0.62f,1f); tsRt.pivot=new Vector2(0f,1f); tsRt.anchoredPosition=new Vector2(-8f,-104f); tsRt.sizeDelta=new Vector2(60f,14f); var tsText = tStart.AddComponent<TextMeshProUGUI>(); tsText.text = "t-N"; tsText.fontSize = 10; tsText.color=Color.white;
            var tEnd = new GameObject("ChartTimeEnd"); tEnd.transform.SetParent(panelGO.transform,false); var teRt = tEnd.AddComponent<RectTransform>(); teRt.anchorMin=new Vector2(1f,1f); teRt.anchorMax=new Vector2(1f,1f); teRt.pivot=new Vector2(1f,1f); teRt.anchoredPosition=new Vector2(-8f,-104f); teRt.sizeDelta=new Vector2(60f,14f); var teText = tEnd.AddComponent<TextMeshProUGUI>(); teText.text = "Now"; teText.fontSize = 10; teText.color=Color.white;

            // Log Scroll
            var scrollGO = new GameObject("LogScroll"); scrollGO.transform.SetParent(panelGO.transform, false);
            var scrollRt = scrollGO.AddComponent<RectTransform>(); scrollRt.anchorMin = new Vector2(0f, 0f); scrollRt.anchorMax = new Vector2(1f, 1f); scrollRt.pivot = new Vector2(0.5f, 0f); scrollRt.anchoredPosition = new Vector2(0f, 8f); scrollRt.sizeDelta = new Vector2(0f, -172f);
            logScrollRect = scrollGO.AddComponent<ScrollRect>(); var scrollImg = scrollGO.AddComponent<Image>(); scrollImg.color = new Color(0f, 0f, 0f, 0f);
            var vp = new GameObject("Viewport"); vp.transform.SetParent(scrollGO.transform, false); var vpRt = vp.AddComponent<RectTransform>(); vpRt.anchorMin = new Vector2(0f, 0f); vpRt.anchorMax = new Vector2(1f, 1f); vpRt.pivot = new Vector2(0.5f, 0.5f); vpRt.sizeDelta = Vector2.zero; var mask = vp.AddComponent<Mask>(); mask.showMaskGraphic = false; vp.AddComponent<Image>().color = new Color(1, 1, 1, 0f);
            var content = new GameObject("Content"); content.transform.SetParent(vp.transform, false); logContentRt = content.AddComponent<RectTransform>(); logContentRt.anchorMin = new Vector2(0f, 0f); logContentRt.anchorMax = new Vector2(1f, 1f); logContentRt.pivot = new Vector2(0.5f, 1f); logContentRt.anchoredPosition = Vector2.zero; logContentRt.sizeDelta = new Vector2(0f, 0f);
            logText = content.AddComponent<TextMeshProUGUI>(); logText.fontSize = 13; logText.color = Color.white; logText.richText = true; logText.alignment = TextAlignmentOptions.TopLeft;
            logScrollRect.viewport = vpRt; logScrollRect.content = logContentRt; logScrollRect.horizontal = false; logScrollRect.vertical = true;

            // Export format dropdown
            var formatDropdownGO = new GameObject("ExportFormatDropdown"); formatDropdownGO.transform.SetParent(panelGO.transform, false);
            var formatDropdownRt = formatDropdownGO.AddComponent<RectTransform>(); formatDropdownRt.anchorMin = new Vector2(0.62f, 1f); formatDropdownRt.anchorMax = new Vector2(1f, 1f); formatDropdownRt.pivot = new Vector2(1f, 1f); formatDropdownRt.anchoredPosition = new Vector2(-8f, -196f); formatDropdownRt.sizeDelta = new Vector2(180f, 28f);
            exportFormatDropdown = formatDropdownGO.AddComponent<Dropdown>();
            exportFormatDropdown.options.Clear();
            exportFormatDropdown.options.Add(new Dropdown.OptionData("TXT"));
            exportFormatDropdown.options.Add(new Dropdown.OptionData("CSV"));
            exportFormatDropdown.options.Add(new Dropdown.OptionData("JSON"));
            exportFormatDropdown.value = 0;

            visible = tuning == null ? true : tuning.enableUIDebug;
            panelGO.SetActive(visible);
        }

        // 在指定容器中创建按类别的复选框
        void CreateCategoryToggles(RectTransform container)
        {
            if (container == null) return;
            // 清空已有
            foreach (Transform c in container) Destroy(c.gameObject);
            float y = -4f; float height = 18f; int cols = 2; int idx = 0;
            foreach (AIBehaviorController.LogCategory cat in System.Enum.GetValues(typeof(AIBehaviorController.LogCategory)))
            {
                var go = new GameObject(cat.ToString()+"_Toggle"); go.transform.SetParent(container, false);
                var rt = go.AddComponent<RectTransform>(); rt.anchorMin = new Vector2(0f,1f); rt.anchorMax = new Vector2(0f,1f); rt.pivot=new Vector2(0f,1f);
                int col = idx % cols; int row = idx / cols; rt.anchoredPosition = new Vector2(col * 88f + 2f, y - row * (height+2f)); rt.sizeDelta = new Vector2(86f, height);
                var tog = go.AddComponent<UnityEngine.UI.Toggle>(); var bg = go.AddComponent<Image>(); bg.color = new Color(0.15f,0.15f,0.9f);
                var lblGO = new GameObject("Label"); lblGO.transform.SetParent(go.transform, false); var lbl = lblGO.AddComponent<TextMeshProUGUI>(); lbl.text = cat.ToString(); lbl.fontSize = 11; lbl.color = Color.white; lbl.alignment = TextAlignmentOptions.Left; lbl.rectTransform.anchoredPosition = new Vector2(6f,0f);
                categoryToggles[cat] = tog; selectedCategories.Add(cat); tog.isOn = true;
                var localCat = cat; tog.onValueChanged.AddListener((v)=> OnCategoryToggled(localCat, v));
                idx++;
            }
            // adjust container height if needed
            container.sizeDelta = new Vector2(container.sizeDelta.x, Mathf.Max(30f, ((idx+1)/cols) * (height+4f)));
        }
        void InitializeCategoryTogglesFromContainer(RectTransform container)
        {
            foreach (Transform c in container)
            {
                var tog = c.GetComponent<UnityEngine.UI.Toggle>(); if (tog==null) continue; var lbl = c.GetComponentInChildren<TextMeshProUGUI>(); if (lbl==null) continue;
                if (System.Enum.TryParse<AIBehaviorController.LogCategory>(lbl.text, out var cat)) { categoryToggles[cat] = tog; selectedCategories.Add(cat); tog.onValueChanged.AddListener((v)=> OnCategoryToggled(cat, v)); }
            }
        }
        void OnCategoryToggled(AIBehaviorController.LogCategory cat, bool on)
        {
            if (on) selectedCategories.Add(cat); else selectedCategories.Remove(cat);
            Refresh();
        }

        void OnFilterChanged(string s)
        {
            currentFilter = s ?? string.Empty;
            logStartIndex = 0;
            Refresh();
        }

        // New callback for smoothing slider
        void OnSmoothingSliderChanged(float v)
        {
            int window = Mathf.Max(1, Mathf.RoundToInt(v));
            if (smoothingLabel != null) smoothingLabel.text = $"Smooth: {window}";
            // 写回到调参对象（若存在）
            var ai = AIBehaviorController.Instance; if (ai!=null && ai.tuning!=null) ai.tuning.survivalSmoothingWindow = window;
        }

        // 尝试获取保存文件路径（编辑器优先弹出保存对话框，运行时回退到 persistentDataPath）
        bool TryGetSaveFilePath(string title, string defaultName, string ext, out string outPath)
        {
            outPath = null;
#if UNITY_EDITOR
            outPath = UnityEditor.EditorUtility.SaveFilePanel(title, Application.dataPath, defaultName, ext);
            return !string.IsNullOrEmpty(outPath);
#else
            // 运行时：尝试反射 StandaloneFileBrowser (SFB) 或 SimpleFileBrowser
            try
            {
                var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
                foreach (var asm in assemblies)
                {
                    var sfbType = asm.GetType("SFB.StandaloneFileBrowser");
                    if (sfbType != null)
                    {
                        // 调用 SFB API: SaveFilePanel(string title, string directory, string defaultName, string extension)
                        var mi = sfbType.GetMethod("SaveFilePanel", new System.Type[] { typeof(string), typeof(string), typeof(string), typeof(string) });
                        if (mi != null)
                        {
                            var res = mi.Invoke(null, new object[] { title, Application.persistentDataPath, defaultName, ext });
                            if (res is string s && !string.IsNullOrEmpty(s)) { outPath = s; return true; }
                        }
                    }
                    var sfbSimple = asm.GetType("SimpleFileBrowser.FileBrowser");
                    if (sfbSimple != null)
                    {
                        // SimpleFileBrowser: ShowSaveDialog(callback, ... ) - difficult to sync; skip
                    }
                }
            }
            catch { }
            // 回退：使用 Application.persistentDataPath
            outPath = Path.Combine(Application.persistentDataPath, defaultName);
            return true;
#endif
        }

        // 根据导出格式将条目写入目标路径
        void WriteLogEntriesToFile(string path, List<AIBehaviorController.LogEntry> entries, string format)
        {
            if (string.IsNullOrEmpty(path) || entries == null) return;
            format = (format ?? "txt").ToLowerInvariant();
            if (format == "txt")
            {
                var lines = new List<string>(); foreach (var e in entries) lines.Add(e.ToString()); File.WriteAllLines(path, lines);
            }
            else if (format == "csv")
            {
                var sb = new StringBuilder(); sb.AppendLine("time,category,message");
                foreach (var e in entries)
                {
                    string msg = e.message?.Replace("\"", "\"\"") ?? ""; // 双引号转义
                    sb.AppendFormat("\"{0}\",\"{1}\",\"{2}\"\n", e.time.ToString("o"), e.category.ToString(), msg);
                }
                File.WriteAllText(path, sb.ToString());
            }
            else if (format == "json")
            {
                var sb = new StringBuilder(); sb.Append("[");
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i]; string msg = e.message?.Replace("\\", "\\\\").Replace("\"", "\\\"") ?? "";
                    sb.Append('{'); sb.AppendFormat("\"time\":\"{0}\",\"category\":\"{1}\",\"message\":\"{2}\"", e.time.ToString("o"), e.category.ToString(), msg); sb.Append('}');
                    if (i < entries.Count - 1) sb.Append(',');
                }
                sb.Append(']'); File.WriteAllText(path, sb.ToString());
            }
        }

        void OnExportClicked()
        {
            var ai = AIBehaviorController.Instance; if (ai == null) return;
            var entriesAll = ai.EventLogEntries;
            if (entriesAll == null || entriesAll.Count == 0) return;
            var filteredEntries = new List<AIBehaviorController.LogEntry>();
            foreach (var e in entriesAll)
            {
                if (selectedCategories.Count > 0 && !selectedCategories.Contains(e.category)) continue;
                if (!string.IsNullOrEmpty(currentFilter) && !e.message.ToLowerInvariant().Contains(currentFilter.ToLowerInvariant())) continue;
                filteredEntries.Add(e);
            }
            if (filteredEntries.Count == 0) return;

            // 读取导出格式（若未设置，默认 txt）
            string format = "txt";
            if (exportFormatDropdown != null) { format = exportFormatDropdown.options[exportFormatDropdown.value].text.ToLowerInvariant(); }

            string defaultName = $"ai_eventlog_{System.DateTime.Now:yyyyMMdd_HHmmss}.{format}";
            // 使用异步/回调的保存对话封装，支持多种运行时文件对话框实现
            StartSaveFileDialog("Save AI Event Log", defaultName, format, (path) => {
                if (string.IsNullOrEmpty(path)) return;
                try
                {
                    WriteLogEntriesToFile(path, filteredEntries, format);
                    ai.AddEvent($"导出日志 -> {path} (lines={filteredEntries.Count})", AIBehaviorController.LogCategory.System);
#if UNITY_EDITOR
                    UnityEditor.EditorUtility.RevealInFinder(path);
#endif
                }
                catch (System.Exception ex)
                {
                    ai.AddEvent($"导出失败: {ex.Message}", AIBehaviorController.LogCategory.Error);
                }
            });
        }

        void OnExportChartClicked()
        {
            if (chartGraphic == null) return; var ai = AIBehaviorController.Instance; if (ai==null) return;
            string defaultName = $"ai_survival_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
            StartSaveFileDialog("Save Chart PNG", defaultName, "png", (path) => {
                if (string.IsNullOrEmpty(path)) return;
                try
                {
                    var bytes = chartGraphic.EncodeToPNG(); if (bytes != null && bytes.Length > 0) File.WriteAllBytes(path, bytes);
                    ai.AddEvent($"导出图表 -> {path}", AIBehaviorController.LogCategory.System);
#if UNITY_EDITOR
                    UnityEditor.EditorUtility.RevealInFinder(path);
#endif
                }
                catch (System.Exception ex)
                {
                    ai.AddEvent($"导出图表失败: {ex.Message}", AIBehaviorController.LogCategory.Error);
                }
            });
        }

        // 异步/回调式保存对话封装：编辑器环境同步返回；运行时优先直接调用 StandaloneFileBrowser（需把插件复制到项目并定义 SFB_AVAILABLE），如果项目中集成 SimpleFileBrowser 则使用其回调式 API；否则回退到 persistentDataPath
        void StartSaveFileDialog(string title, string defaultName, string ext, System.Action<string> onResult)
        {
            if (onResult == null) return;
#if UNITY_EDITOR
            string path = UnityEditor.EditorUtility.SaveFilePanel(title, Application.dataPath, defaultName, ext);
            onResult(string.IsNullOrEmpty(path) ? null : path);
            return;
#endif
#if SFB_AVAILABLE
            try
            {
                // 直接调用 StandaloneFileBrowser（SFB）同步接口（确保已将 SFB 插入项目）
                string path = SFB.StandaloneFileBrowser.SaveFilePanel(title, Application.persistentDataPath, defaultName, ext);
                onResult(string.IsNullOrEmpty(path) ? null : path);
                return;
            }
            catch { }
#endif
#if SIMPLE_FILEBROWSER_AVAILABLE
            try
            {
                // SimpleFileBrowser 是回调式 API，带成功/取消回调
                // 下面假设 SimpleFileBrowser.FileBrowser.ShowSaveDialog(Action<string> onSuccess, Action onCancel, string initialPath = null, string title = null, string defaultName = null)
                SimpleFileBrowser.FileBrowser.ShowSaveDialog((path) => { onResult(path); }, () => { onResult(null); }, Application.persistentDataPath, title, defaultName);
                return;
            }
            catch { }
#endif
            // 回退路径：直接在 persistentDataPath 下写一个默认文件名
            var fallback = Path.Combine(Application.persistentDataPath, defaultName);
            onResult(fallback);
        }

        void Update()
        {
            if (Input.GetKeyDown(toggleKey)) { visible = !visible; if (panelRt != null) panelRt.gameObject.SetActive(visible); }
            if (Input.GetKeyDown(toggleLogKey)) { ToggleLogVisibility(); }
            if (Input.GetKeyDown(clearLogKey)) { ClearLog(); }
            if (!visible) return;
            if (Time.time - lastRefresh > refreshInterval) { Refresh(); lastRefresh = Time.time; }
            HandleInputScroll();
        }

        void ToggleLogVisibility()
        {
            if (logText == null) return; logText.gameObject.SetActive(!logText.gameObject.activeSelf);
        }
        void ClearLog()
        {
            if (AIBehaviorController.Instance != null) AIBehaviorController.Instance.ClearEventLog();
        }

        void HandleInputScroll()
        {
            if (logText == null) return;
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                if (scroll > 0f) PageUp(); else PageDown();
            }
            if (Input.GetKeyDown(KeyCode.PageUp)) PageUp();
            if (Input.GetKeyDown(KeyCode.PageDown)) PageDown();
        }

        void PageUp() { logStartIndex = Mathf.Max(0, logStartIndex - maxLogLinesToShow); }
        void PageDown() { logStartIndex = Mathf.Max(0, logStartIndex + maxLogLinesToShow); }

        void Refresh()
        {
            var ai = AIBehaviorController.Instance; if (ai == null) return;
            var sb = new StringBuilder();
            sb.AppendLine($"<b>AI 状态:</b> {ai.CurrentAIState}");
            sb.AppendLine($"攻击波: {(ai.IsAttackWaveActive ? (ai.IsRetreating?"撤退中":"进行中") : (ai.IsRecovering?"恢复集结":"空闲"))}  单位:{ai.CurrentAttackUnitCount}/{ai.InitialAttackUnitCount}");
            sb.AppendLine($"冷却剩余: {ai.AttackCooldownRemaining:F1}s  路径数: {ai.ActivePathCount} 重算: {ai.RepathAttempts}");
            sb.AppendLine($"当前目标: {ai.GetCurrentAttackTargetInfo()}");
            var aim = AIManager.Instance; if (aim != null) { var desired = aim.GetDesiredTriplet(); var targets = aim.GetTargetsTriplet(); sb.AppendLine($"编制(目标/期望): 斥候 {targets.scouts}/{desired.scouts} 轻坦 {targets.light}/{desired.light} 重坦 {targets.heavy}/{desired.heavy}"); sb.AppendLine($"推荐进攻规模: {aim.GetRecommendedAttackForce()}"); }
            statusText.text = sb.ToString();

            // 日志显示 with filter
            if (AIBehaviorController.Instance != null)
            {
                var entries = AIBehaviorController.Instance.EventLogEntries;
                if (entries != null && entries.Count > 0)
                {
                    var filtered = new List<string>();
                    foreach (var e in entries)
                    {
                        if (selectedCategories.Count>0 && !selectedCategories.Contains(e.category)) continue;
                        if (!string.IsNullOrEmpty(currentFilter) && !e.message.ToLowerInvariant().Contains(currentFilter.ToLowerInvariant())) continue;
                        filtered.Add(e.ToString());
                    }
                    int total = filtered.Count;
                    int start = Mathf.Clamp(total - maxLogLinesToShow - logStartIndex, 0, total);
                    var sb2 = new StringBuilder();
                    for (int i = start; i < total - logStartIndex; i++) sb2.AppendLine(filtered[i]);
                    logText.text = sb2.ToString();
                }
                else logText.text = "(No events)";
            }

            // Chart draw
            DrawSurvivalChart();
        }

        void DrawSurvivalChart()
        {
            if (chartGraphic == null) return;
            var ai = AIBehaviorController.Instance; if (ai == null) return;
            var hist = ai.GetSurvivalHistory();
            // clear
            chartGraphic.SetValues(null);
            if (hist == null || hist.Count == 0) { return; }
            int w = chartW; int h = chartH;
            // 使用 LineChartGraphic 来绘制网格与刻度，不在这里直接像素绘制
            Color line = Color.cyan;
            int nSamples = Mathf.Max(1, hist.Count);
             // smoothing using moving average from tuning
             int window = 1;
             if (ai != null && ai.tuning != null) window = Mathf.Max(1, ai.tuning.survivalSmoothingWindow);
             int n = hist.Count;
             var smooth = new List<float>(n);
             for (int i = 0; i < n; i++)
             {
                 int start = Mathf.Max(0, i - (window - 1)); int end = i; float sum = 0f; int cnt = 0;
                 for (int k = start; k <= end; k++) { sum += hist[k]; cnt++; }
                 smooth.Add(cnt > 0 ? (sum / cnt) : hist[i]);
             }
            // 将平滑后的数据送入图表控件以绘制（LineChartGraphic 负责绘制网格与折线）
             chartGraphic.SetValues(smooth);
             // 订阅悬浮事件（用于显示数值提示）
             if (chartGraphic.onHover == null) chartGraphic.onHover = (val, localPos) => {
                 // 如果值为 NaN，表示离开
                 if (float.IsNaN(val)) { if (chartTooltip!=null) { chartTooltip.gameObject.SetActive(false); if(chartTooltipArrowRt!=null) chartTooltipArrowRt.gameObject.SetActive(false);} return; }
                 if (chartTooltip!=null) {
                     // 计算对应时间（近似）：samples are spaced by hpCheckInterval (fallback 1.5s)
                     float intervalSec = (ai != null && ai.tuning != null) ? Mathf.Max(0.01f, ai.tuning.hpCheckInterval) : 1.5f;
                     int sampleCount = smooth != null ? smooth.Count : 1;
                     // compute fractional index from localPos.x relative to chart rect
                     var rect = chartGraphic.GetPixelAdjustedRect();
                     float tNorm = Mathf.InverseLerp(rect.xMin, rect.xMax, localPos.x);
                     float fIdx = Mathf.Lerp(0f, Mathf.Max(0, sampleCount - 1), tNorm);
                     float ageSec = (sampleCount - 1 - fIdx) * intervalSec; // age relative to Now
                     var timeStamp = System.DateTime.Now - System.TimeSpan.FromSeconds(ageSec);

                     chartTooltip.gameObject.SetActive(true);
                     // 显示插值数值与绝对时间戳 (HH:mm:ss)
                     chartTooltip.text = $"{val:F2}\n{timeStamp:HH:mm:ss}";

                     // 计算 tooltip 放置并做边界夹紧
                     Vector2 preferred = localPos + new Vector2(0f, 14f);
                     var ttRt = chartTooltip.rectTransform;
                     Vector2 ttSize = ttRt.sizeDelta;
                     float halfW = ttSize.x * 0.5f;
                     float halfH = ttSize.y * 0.5f;
                     float clampedX = Mathf.Clamp(preferred.x, rect.xMin + halfW, rect.xMax - halfW);
                     float clampedY = Mathf.Clamp(preferred.y, rect.yMin + halfH, rect.yMax - halfH);
                     ttRt.anchoredPosition = new Vector2(clampedX, clampedY);

                     // 处理箭头：若 tooltip 位于点上方则箭头在 tooltip 底部向下；若 tooltip 在点下方则箭头在 tooltip 顶部向上
                     if (chartTooltipArrowRt != null && chartTooltipArrowImg != null)
                     {
                         chartTooltipArrowRt.gameObject.SetActive(true);
                         float arrowH = chartTooltipArrowRt.sizeDelta.y;
                         Vector2 arrowPos;
                         if (ttRt.anchoredPosition.y >= localPos.y)
                         {
                             // tooltip 在点上方，箭头应在 tooltip 底部并朝下（默认贴图向下）
                             chartTooltipArrowRt.localEulerAngles = Vector3.zero;
                             float yPos = ttRt.anchoredPosition.y - halfH - (arrowH * 0.5f);
                             float xPos = Mathf.Clamp(localPos.x, rect.xMin + halfW, rect.xMax - halfW);
                             arrowPos = new Vector2(xPos, yPos);
                         }
                         else
                         {
                             // tooltip 在点下方，箭头应在 tooltip 顶部并朝上（旋转180）
                             chartTooltipArrowRt.localEulerAngles = new Vector3(0, 0, 180f);
                             float yPos = ttRt.anchoredPosition.y + halfH + (arrowH * 0.5f);
                             float xPos = Mathf.Clamp(localPos.x, rect.xMin + halfW, rect.xMax - halfW);
                             arrowPos = new Vector2(xPos, yPos);
                         }
                         chartTooltipArrowRt.anchoredPosition = arrowPos;
                     }
                 }
             };
             // 更新时间轴文字（若存在）
             var startLabel = transform.Find("ChartTimeStart")?.GetComponent<TextMeshProUGUI>();
             var endLabel = transform.Find("ChartTimeEnd")?.GetComponent<TextMeshProUGUI>();
             if (startLabel != null) startLabel.text = $"-{nSamples}";
             if (endLabel != null) endLabel.text = "Now";
         }

        // UI 控件：在 Canvas UI 上绘制折线图（支持样本平滑与交互提示）
        public class LineChartGraphic : MaskableGraphic, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
        {
            public Color lineColor = Color.cyan;
            public float lineThickness = 2f;
            public Color gridColor = new Color(1f,1f,1f,0.08f);
            // 可在 Inspector 调整的 Catmull-Rom 采样密度（密度越高曲线越平滑，但成本也越高）
            [SerializeField, Range(1, 16)]
            public int samplesPerSegment = 6;
            private List<float> values = new List<float>(); // 假设值范围 [0,1]
            private bool hover = false;
            private Vector2 hoverLocalPos = Vector2.zero;
            private int hoverIndex = -1;

            // 当鼠标/触摸在图表上移动时触发的回调 (value, localPosition)
            public System.Action<float, Vector2> onHover;

            public void SetValues(List<float> v)
            {
                values.Clear(); if (v!=null) values.AddRange(v);
                SetVerticesDirty();
            }

            // 导出为 PNG：在内存中创建 Texture2D 并绘制网格与折线（改进：使用线段采样以更平滑）
            public byte[] EncodeToPNG(int texW = 600, int texH = 200)
            {
                Texture2D tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
                // 背景透明
                var cols = new Color32[texW * texH]; for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(0, 0, 0, 0);
                tex.SetPixels32(cols);
                if (values == null || values.Count == 0) { return tex.EncodeToPNG(); }
                // 绘制水平网格
                for (int gy = 0; gy <= 4; gy++)
                {
                    int y = Mathf.RoundToInt(gy / 4f * (texH - 1));
                    DrawHorizontal(tex, y, new Color(1f,1f,1f,0.08f));
                }
                int n = values.Count;
                // 采样 Catmull-Rom 曲线以获得更平滑的线条
                var pts = new List<Vector2>();
                for (int i=0;i<n;i++)
                {
                    float t = n==1?0f:(i/(float)(n-1));
                    float v = Mathf.Clamp01(values[i]);
                    pts.Add(new Vector2(Mathf.RoundToInt(t * (texW - 1)), Mathf.RoundToInt(v * (texH - 1))));
                }
                if (pts.Count >= 2)
                {
                    var samp = SampleCatmullRom(pts, samplesPerSegment);
                    Vector2 prev = samp[0];
                    for (int i=1;i<samp.Count;i++) { var p = samp[i]; DrawLine(tex, (int)prev.x, (int)prev.y, (int)p.x, (int)p.y, lineColor); prev = p; }
                }
                tex.Apply();
                var bytes = tex.EncodeToPNG(); Object.DestroyImmediate(tex);
                return bytes;
            }

            void DrawHorizontal(Texture2D tex, int y, Color col){ for (int x=0;x<tex.width;x++) tex.SetPixel(x,y,col); }
            void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
            {
                int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
                int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
                int err = dx + dy;
                while (true)
                {
                    if (x0 >= 0 && x0 < tex.width && y0 >= 0 && y0 < tex.height) tex.SetPixel(x0, y0, col);
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err; if (e2 >= dy) { err += dy; x0 += sx; } if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var rect = GetPixelAdjustedRect();
                int w = Mathf.Max(1, Mathf.FloorToInt(rect.width));
                int h = Mathf.Max(1, Mathf.FloorToInt(rect.height));
                // 绘制水平网格线
                int rows = 4;
                for (int i = 0; i <= rows; i++)
                {
                    float y = rect.yMin + (rect.height * i / (float)rows);
                    AddLine(vh, new Vector2(rect.xMin, y), new Vector2(rect.xMax, y), gridColor, 1f);
                }
                if (values == null || values.Count == 0) return;
                int n = values.Count;
                // 生成点集（归一化到 rect）
                var pts = new List<Vector2>();
                for (int i=0;i<n;i++)
                {
                    float t = n==1?0f:(i/(float)(n-1));
                    float v = Mathf.Clamp01(values[i]);
                    pts.Add(new Vector2(rect.xMin + rect.width * t, rect.yMin + rect.height * v));
                }
                // 使用 Catmull-Rom 对点集进行采样以提高曲线平滑度
                var sampled = SampleCatmullRom(pts, samplesPerSegment);
                // 绘制平滑线段
                for (int i=1;i<sampled.Count;i++) AddThickLine(vh, sampled[i-1], sampled[i], lineColor, lineThickness);

                // 如果悬浮，绘制标记点与竖线
                if (hover && hoverIndex>=0 && hoverIndex < values.Count)
                {
                    Vector2 p = pts[Mathf.Clamp(hoverIndex,0,pts.Count-1)];
                    // 竖线
                    AddLine(vh, new Vector2(p.x, rect.yMin), new Vector2(p.x, rect.yMax), new Color(1f,1f,1f,0.12f), 1f);
                    // 小圆点（使用四边形表示）
                    AddThickLine(vh, p + new Vector2(-2f,0f), p + new Vector2(2f,0f), Color.yellow, 4f);
                }
            }

            void AddLine(VertexHelper vh, Vector2 a, Vector2 b, Color c, float thickness)
            {
                AddThickLine(vh, a, b, c, thickness);
            }

            void AddThickLine(VertexHelper vh, Vector2 a, Vector2 b, Color c, float thickness)
            {
                Vector2 dir = (b - a).normalized;
                Vector2 n = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
                UIVertex v0 = UIVertex.simpleVert; v0.color = c; v0.position = a - n;
                UIVertex v1 = UIVertex.simpleVert; v1.color = c; v1.position = a + n;
                UIVertex v2 = UIVertex.simpleVert; v2.color = c; v2.position = b + n;
                UIVertex v3 = UIVertex.simpleVert; v3.color = c; v3.position = b - n;
                int idx = vh.currentVertCount;
                vh.AddVert(v0); vh.AddVert(v1); vh.AddVert(v2); vh.AddVert(v3);
                vh.AddTriangle(idx, idx+1, idx+2); vh.AddTriangle(idx, idx+2, idx+3);
            }

            // Catmull-Rom 曲线采样（对端点重复以确保边界插值）
            List<Vector2> SampleCatmullRom(List<Vector2> pts, int samplesPerSegment)
            {
                var res = new List<Vector2>();
                if (pts == null || pts.Count == 0) return res;
                if (pts.Count == 1) { res.Add(pts[0]); return res; }
                // 构造扩展点集合
                var ext = new List<Vector2>();
                ext.Add(pts[0]);
                ext.AddRange(pts);
                ext.Add(pts[pts.Count-1]);
                for (int i=1;i<ext.Count-2;i++)
                {
                    Vector2 p0 = ext[i-1]; Vector2 p1 = ext[i]; Vector2 p2 = ext[i+1]; Vector2 p3 = ext[i+2];
                    for (int s=0;s<samplesPerSegment;s++)
                    {
                        float t = s/(float)samplesPerSegment;
                        Vector2 p = CatmullRom(p0,p1,p2,p3,t);
                        res.Add(p);
                    }
                }
                // 最后添加最后一点
                res.Add(pts[pts.Count-1]);
                return res;
            }
            Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
            {
                // 0.5 tension
                float t2 = t*t; float t3 = t2*t;
                return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f*p0 - 5f*p1 + 4f*p2 - p3) * t2 + (-p0 + 3f*p1 - 3f*p2 + p3) * t3);
            }

            public void OnPointerEnter(PointerEventData eventData) { hover = true; }
            public void OnPointerExit(PointerEventData eventData) { hover = false; hoverIndex = -1; onHover?.Invoke(float.NaN, Vector2.zero); SetVerticesDirty(); }
            public void OnPointerMove(PointerEventData eventData)
            {
                if (values == null || values.Count == 0) return;
                // 将屏幕点转换为本地坐标
                RectTransform rt = rectTransform;
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out localPoint);
                // localPoint 相对于 rect 的中心，转换为 0..1 横向比例
                var rect = GetPixelAdjustedRect();
                float t = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
                // fractional index
                float fIdx = Mathf.Lerp(0f, Mathf.Max(0, values.Count - 1), t);
                int idx = Mathf.Clamp(Mathf.FloorToInt(fIdx), 0, values.Count - 1);
                hoverIndex = idx; hoverLocalPos = localPoint;
                // 使用 Catmull-Rom 在一维上插值以获得更平滑的悬停值
                float frac = fIdx - idx;
                // gather four samples (clamped)
                float p1 = values[Mathf.Clamp(idx, 0, values.Count - 1)];
                float p0 = values[Mathf.Clamp(idx - 1, 0, values.Count - 1)];
                float p2 = values[Mathf.Clamp(idx + 1, 0, values.Count - 1)];
                float p3 = values[Mathf.Clamp(idx + 2, 0, values.Count - 1)];
                float interpVal = CatmullRom1D(p0, p1, p2, p3, frac);
                // map interpVal back to local point y for passing to tooltip positioning
                float y = rect.yMin + rect.height * Mathf.Clamp01(interpVal);
                Vector2 interpLocal = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, t), y);
                onHover?.Invoke(interpVal, interpLocal);
                SetVerticesDirty();
            }

            // 1D Catmull-Rom 标量插值
            float CatmullRom1D(float p0, float p1, float p2, float p3, float t)
            {
                float t2 = t * t; float t3 = t2 * t;
                return 0.5f * (2f * p1 + ( -p0 + p2) * t + (2f*p0 - 5f*p1 + 4f*p2 - p3) * t2 + ( -p0 + 3f*p1 - 3f*p2 + p3) * t3);
            }
        }
    }
}

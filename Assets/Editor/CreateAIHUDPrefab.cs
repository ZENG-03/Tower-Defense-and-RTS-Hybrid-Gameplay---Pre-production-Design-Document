#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 编辑器工具：生成一个用于 AI 调试的 HUD 预制体（保存到 Resources）
/// - 自动创建 Canvas + Panel + 常用 UI 元素
/// - 尝试在项目中查找一个默认的 TMP_FontAsset 并绑定给生成的 TMP 组件
/// - 采用 LayoutGroup 与 LayoutElement 组织，使布局更紧凑；包含：图标占位、状态文本、过滤输入、导出格式下拉、类别筛选容器、导出与导出图表按钮
/// </summary>
public static class CreateAIHUDPrefab
{
    [MenuItem("TD_RTS/Create/AI Debug HUD Prefab (Resources)")]
    public static void CreatePrefab()
    {
        // 创建根 Canvas
        var canvasGO = new GameObject("AI_Debug_Canvas_Prefab");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // 面板（承载所有 UI）
        var panel = new GameObject("AI_Debug_Panel"); panel.transform.SetParent(canvasGO.transform, false);
        var rt = panel.AddComponent<RectTransform>(); rt.anchorMin = new Vector2(0f,1f); rt.anchorMax=new Vector2(0f,1f); rt.pivot=new Vector2(0f,1f); rt.anchoredPosition=new Vector2(10f,-10f); rt.sizeDelta=new Vector2(520f,380f);
        var img = panel.AddComponent<UnityEngine.UI.Image>(); img.color = new Color(0f,0f,0f,0.6f);
        // 使用 VerticalLayoutGroup 将面板分为：顶部状态+控制条 与 下方日志区，并使用 ContentSizeFitter + LayoutElement 保持紧凑
        var vlg = panel.AddComponent<VerticalLayoutGroup>(); vlg.padding = new RectOffset(6,6,6,6); vlg.spacing = 6; vlg.childControlHeight = false; vlg.childControlWidth = true;

        // 顶部：状态行（图标 + 状态文本）
        var topRow = new GameObject("TopRow"); topRow.transform.SetParent(panel.transform,false); var topRt = topRow.AddComponent<RectTransform>(); topRt.sizeDelta = new Vector2(0f,28f);
        var topH = topRow.AddComponent<HorizontalLayoutGroup>(); topH.childAlignment = TextAnchor.MiddleLeft; topH.spacing = 6; topH.childForceExpandWidth = true;
        // 图标占位：尝试查找项目内可用的 Sprite，如果找到则替换占位
        var iconGO = new GameObject("HUDIcon"); iconGO.transform.SetParent(topRow.transform,false); var iconImg = iconGO.AddComponent<Image>(); iconImg.color = new Color(1f,1f,1f,0.05f); var iconRt = iconGO.GetComponent<RectTransform>(); iconRt.sizeDelta = new Vector2(20f,20f);
        // 尝试在项目中找到合适的 Sprite（优先 AI/ICON 相关）
        string[] iconGuids = AssetDatabase.FindAssets("t:Sprite AI_Icon");
        if (iconGuids == null || iconGuids.Length == 0) iconGuids = AssetDatabase.FindAssets("t:Sprite");
        if (iconGuids != null && iconGuids.Length > 0)
        {
            string p = AssetDatabase.GUIDToAssetPath(iconGuids[0]);
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (s != null) iconImg.sprite = s;
            else
            {
                // 如果是 Texture2D，则尝试创建 Sprite（编辑器环境）
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (tex != null) iconImg.sprite = Sprite.Create(tex, new Rect(0,0,tex.width, tex.height), new Vector2(0.5f,0.5f));
            }
        }
        // 使用 LayoutElement 让图标紧凑
        var iconLE = iconGO.AddComponent<LayoutElement>(); iconLE.preferredWidth = 20f; iconLE.preferredHeight = 20f; iconLE.minWidth = 16f;

        // 状态文本
        var status = new GameObject("StatusText"); status.transform.SetParent(topRow.transform,false);
        var stRt = status.AddComponent<RectTransform>(); stRt.sizeDelta = new Vector2(0f,20f);
        var stText = status.AddComponent<TextMeshProUGUI>(); stText.fontSize=14; stText.color=Color.green; stText.text="AI Debug"; stText.richText=true;
        var stLE = status.AddComponent<LayoutElement>(); stLE.flexibleWidth = 1f; stLE.minHeight = 18f;

        // 控制条：过滤输入、导出格式下拉、导出过滤开关、导出按钮、导出图表按钮
        var ctrlRow = new GameObject("ControlRow"); ctrlRow.transform.SetParent(panel.transform,false); var ctrlRt = ctrlRow.AddComponent<RectTransform>(); ctrlRt.sizeDelta = new Vector2(0f,28f);
        var ctrlH = ctrlRow.AddComponent<HorizontalLayoutGroup>(); ctrlH.childAlignment = TextAnchor.MiddleLeft; ctrlH.spacing = 6; ctrlH.childForceExpandWidth = false;

        // Filter Input
        var inputGO = new GameObject("FilterInput"); inputGO.transform.SetParent(ctrlRow.transform,false);
        var inpRt = inputGO.AddComponent<RectTransform>(); inpRt.sizeDelta=new Vector2(260f,24f);
        var inputText = new GameObject("InputText"); inputText.transform.SetParent(inputGO.transform,false); var txt = inputText.AddComponent<TextMeshProUGUI>(); txt.text = ""; txt.raycastTarget=false; txt.fontSize = 12;
        var input = inputGO.AddComponent<TMP_InputField>(); input.textComponent = txt; var inple = inputGO.AddComponent<LayoutElement>(); inple.preferredWidth = 260f; inple.preferredHeight = 24f;

        // Export format dropdown
        var formatGO = new GameObject("ExportFormatDropdown"); formatGO.transform.SetParent(ctrlRow.transform,false); var fmtRt = formatGO.AddComponent<RectTransform>(); fmtRt.sizeDelta = new Vector2(90f,24f);
        var dropdown = formatGO.AddComponent<Dropdown>(); dropdown.options.Clear(); dropdown.options.Add(new Dropdown.OptionData("TXT")); dropdown.options.Add(new Dropdown.OptionData("CSV")); dropdown.options.Add(new Dropdown.OptionData("JSON")); dropdown.value = 0; var fmtLE = formatGO.AddComponent<LayoutElement>(); fmtLE.preferredWidth = 90f; fmtLE.preferredHeight = 24f;

        // Export filtered toggle
        var toggleGO = new GameObject("ExportFilteredOnlyToggle"); toggleGO.transform.SetParent(ctrlRow.transform,false); var togRt = toggleGO.AddComponent<RectTransform>(); togRt.sizeDelta = new Vector2(140f,24f);
        var toggle = toggleGO.AddComponent<UnityEngine.UI.Toggle>(); var togBg = toggleGO.AddComponent<UnityEngine.UI.Image>(); togBg.color = new Color(0.2f,0.2f,0.2f,0.9f);
        var togLabelGO = new GameObject("Label"); togLabelGO.transform.SetParent(toggleGO.transform,false); var togLabel = togLabelGO.AddComponent<TextMeshProUGUI>(); togLabel.text = "仅导出过滤日志"; togLabel.fontSize = 12; togLabel.color = Color.white; togLabel.alignment = TextAlignmentOptions.Left;
        var togLE = toggleGO.AddComponent<LayoutElement>(); togLE.preferredWidth = 140f; togLE.preferredHeight = 24f;

        // Export button
        var btnGO = new GameObject("ExportButton"); btnGO.transform.SetParent(ctrlRow.transform,false); var btnRt = btnGO.AddComponent<RectTransform>(); btnRt.sizeDelta = new Vector2(90f,24f);
        var btn = btnGO.AddComponent<UnityEngine.UI.Button>(); var btnImg = btnGO.AddComponent<UnityEngine.UI.Image>(); btnImg.color = new Color(0.2f,0.2f,0.2f,0.95f);
        var btnTextGO = new GameObject("Text"); btnTextGO.transform.SetParent(btnGO.transform,false); var btnText = btnTextGO.AddComponent<TextMeshProUGUI>(); btnText.text = "导出日志"; btnText.alignment = TextAlignmentOptions.Center; btnText.fontSize = 12; btnText.color = Color.white;
        var btnLE = btnGO.AddComponent<LayoutElement>(); btnLE.preferredWidth = 90f; btnLE.preferredHeight = 24f;
        // 更好看的按钮交互色（ColorBlock）
        var cb = new ColorBlock(); cb.normalColor = new Color(0.18f,0.18f,0.18f,0.95f); cb.highlightedColor = new Color(0.26f,0.26f,0.26f,0.95f); cb.pressedColor = new Color(0.14f,0.14f,0.14f,0.95f); cb.disabledColor = new Color(0.1f,0.1f,0.1f,0.6f); cb.colorMultiplier = 1f; cb.fadeDuration = 0.1f; btn.colors = cb;
        // 给按钮文字加一层阴影以便在深色背景上更清晰
        var btnTextShadow = btnTextGO.AddComponent<UnityEngine.UI.Shadow>(); btnTextShadow.effectColor = new Color(0,0,0,0.6f); btnTextShadow.effectDistance = new Vector2(1f,-1f);

        // Export Chart button
        var expChartGO = new GameObject("ExportChartButton"); expChartGO.transform.SetParent(ctrlRow.transform,false); var ecRt = expChartGO.AddComponent<RectTransform>(); ecRt.sizeDelta = new Vector2(90f,24f);
        var expChartBtn = expChartGO.AddComponent<UnityEngine.UI.Button>(); var ecImg = expChartGO.AddComponent<UnityEngine.UI.Image>(); ecImg.color = new Color(0.16f,0.16f,0.16f,0.95f);
        var ecTextGO = new GameObject("Text"); ecTextGO.transform.SetParent(expChartGO.transform,false); var ecText = ecTextGO.AddComponent<TextMeshProUGUI>(); ecText.text = "导出图表"; ecText.alignment = TextAlignmentOptions.Center; ecText.fontSize = 11; ecText.color = Color.white;
        var ecLE = expChartGO.AddComponent<LayoutElement>(); ecLE.preferredWidth = 90f; ecLE.preferredHeight = 24f;
        // 使用相同的 ColorBlock
        expChartBtn.colors = cb;
        var ecTextShadow = ecTextGO.AddComponent<UnityEngine.UI.Shadow>(); ecTextShadow.effectColor = new Color(0,0,0,0.6f); ecTextShadow.effectDistance = new Vector2(1f,-1f);

        // 日志滚动区域（占面板剩余空间）
        var scrollGO = new GameObject("LogScroll"); scrollGO.transform.SetParent(panel.transform,false); var scrollRt = scrollGO.AddComponent<RectTransform>(); scrollRt.sizeDelta = new Vector2(0f, -0f);
        var scroll = scrollGO.AddComponent<UnityEngine.UI.ScrollRect>(); var scrollImg = scrollGO.AddComponent<UnityEngine.UI.Image>(); scrollImg.color = new Color(0f,0f,0f,0f);
        var vp = new GameObject("Viewport"); vp.transform.SetParent(scrollGO.transform,false); var vpRt = vp.AddComponent<RectTransform>(); vpRt.sizeDelta=Vector2.zero; var mask = vp.AddComponent<UnityEngine.UI.Mask>(); mask.showMaskGraphic=false; vp.AddComponent<UnityEngine.UI.Image>().color=new Color(1,1,1,0f);
        var content = new GameObject("Content"); content.transform.SetParent(vp.transform,false); var contRt = content.AddComponent<RectTransform>(); contRt.anchorMin=new Vector2(0f,0f); contRt.anchorMax=new Vector2(1f,1f); contRt.pivot=new Vector2(0.5f,1f); contRt.sizeDelta=Vector2.zero;
        var logText = content.AddComponent<TextMeshProUGUI>(); logText.fontSize=13; logText.color=Color.white; logText.richText=true; logText.alignment = TextAlignmentOptions.TopLeft;
        scroll.viewport = vpRt; scroll.content = contRt; scroll.horizontal = false; scroll.vertical = true;

        // 类别筛选容器
        var catCont = new GameObject("CategoryFilters"); catCont.transform.SetParent(panel.transform,false); var catRt = catCont.AddComponent<RectTransform>(); catRt.sizeDelta = new Vector2(180f,60f);

        // 图表占位（prefab 中包含 LineChartGraphic，运行时会被 AIDebugHUDCanvas 使用）
        var chartGO = new GameObject("SurvivalChart"); chartGO.transform.SetParent(panel.transform,false); var chartRt = chartGO.AddComponent<RectTransform>(); chartRt.sizeDelta = new Vector2(180f,92f);
        var chartComp = chartGO.AddComponent<RawImage>();

        // Smoothing slider（占位）
        var sldGO = new GameObject("SmoothingSlider"); sldGO.transform.SetParent(panel.transform,false); var sldRt = sldGO.AddComponent<RectTransform>(); sldRt.sizeDelta = new Vector2(180f,20f);
        var sld = sldGO.AddComponent<UnityEngine.UI.Slider>(); sld.minValue=1; sld.maxValue=20; sld.wholeNumbers=true; sld.value=3; var sldBg2 = sldGO.AddComponent<UnityEngine.UI.Image>(); sldBg2.color = new Color(0.2f,0.2f,0.2f,0.9f);
        var sLabelGO = new GameObject("SmoothingLabel"); sLabelGO.transform.SetParent(panel.transform,false); var sLabelRt = sLabelGO.AddComponent<RectTransform>(); sLabelRt.sizeDelta=new Vector2(180f,16f); var sLabel = sLabelGO.AddComponent<TextMeshProUGUI>(); sLabel.fontSize=12; sLabel.color=Color.white; sLabel.text="Smooth: 3";

        // 尝试找到一个默认的 TMP 字体并应用到所有 TMP 组件（找到则使用第一个）
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        TMP_FontAsset defaultFont = null;
        if (guids != null && guids.Length > 0)
        {
            // 选择第一个找到的 TMP_FontAsset 作为默认字体（若想指定特定字体，请替换为资源路径）
            string p = AssetDatabase.GUIDToAssetPath(guids[0]);
            defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
        }
        if (defaultFont != null)
        {
            // apply to all TMP components under canvasGO
            var tmps = canvasGO.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var t in tmps) t.font = defaultFont;
            // also apply to TMP InputField text component
            var inputFields = canvasGO.GetComponentsInChildren<TMP_InputField>(true);
            foreach (var f in inputFields) if(f.textComponent!=null) f.textComponent.font = defaultFont;
            // apply to TMP components created for toggle/labels
            var tmpLabels = canvasGO.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var lab in tmpLabels) lab.font = defaultFont;
        }

        // 确保 Resources 文件夹存在
        string resourcesPath = "Assets/Resources";
        if (!AssetDatabase.IsValidFolder(resourcesPath)) AssetDatabase.CreateFolder("Assets", "Resources");

        string prefabPath = "Assets/Resources/AI_DebugHUD.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGO, prefabPath);
        AssetDatabase.SaveAssets();
        // Instantiate the prefab into the current scene and select it for immediate editing
        if (prefab != null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (instance != null)
            {
                // ensure root object is positioned at origin and active
                instance.transform.position = Vector3.zero;
                instance.name = "AI_DebugHUD_Instance";
                Selection.activeGameObject = instance;
            }
        }
        EditorUtility.DisplayDialog("AI Debug HUD", "Prefab created: " + prefabPath, "OK");
        GameObject.DestroyImmediate(canvasGO);
    }
}
#endif

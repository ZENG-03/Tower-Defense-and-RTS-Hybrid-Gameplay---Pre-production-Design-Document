// 新增文件: Assets/Scripts/UI/CapturePanelController.cs
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

/// <summary>
/// CapturePanelController: 运行时 Unity UI 面板，用于显示占领任务与运输机群信息（进度、剩余时间、燃料、取消按钮）
/// 用法: 将此脚本挂在任意场景 GameObject；脚本会在运行时自动创建 Canvas 与面板（若场景中不存在）。
/// 注意: 依赖 UnityEngine.UI。若项目使用 TextMeshPro 请按需改写。
/// </summary>
public class CapturePanelController : MonoBehaviour
{
    public MapCaptureSystem mapCaptureSystem;
    public FleetTransportSystem fleetTransportSystem;
    // 允许在 Inspector 或 prefab 中指定样式资源
    public UIStylesSO styles;

    // 刷新间隔
    public float refreshInterval = 0.5f;

    // 根 UI
    private Canvas canvas;
    private RectTransform panelRect;

    // 内容区域
    private RectTransform captureContent;
    private RectTransform transportContent;

    // 缓存 UI 条目
    private Dictionary<Vector2Int, GameObject> captureEntries = new Dictionary<Vector2Int, GameObject>();
    private Dictionary<string, GameObject> transportEntries = new Dictionary<string, GameObject>();

    // TMP 类型引用（反射获取，若为 null 则使用 Unity UI Text）
    private System.Type tmpType = null;
    // 说明：使用反射以避免直接依赖 TextMeshPro 包；若项目中安装了 TMP，则优先使用以获得更好的文本渲染和字体控制
    private PropertyInfo tmpTextProp = null;

    void Start()
    {
        // 检测是否存在 TextMeshPro 可用（通过类型查找）
        tmpType = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        if (tmpType != null)
        {
            tmpTextProp = tmpType.GetProperty("text");
        }

        if (mapCaptureSystem == null) mapCaptureSystem = FindObjectOfType<MapCaptureSystem>();
        if (fleetTransportSystem == null) fleetTransportSystem = FindObjectOfType<FleetTransportSystem>();

        EnsureUI();
        StartCoroutine(RefreshLoop());
    }

    void OnDestroy()
    {
        StopAllCoroutines();
    }

    private IEnumerator RefreshLoop()
    {
        while (true)
        {
            RefreshUI();
            yield return new WaitForSeconds(Mathf.Max(0.05f, refreshInterval));
        }
    }

    private void EnsureUI()
    {
        // 如果场景已有 Canvas 名为 AutoCaptureCanvas，则使用它
        GameObject existing = GameObject.Find("AutoCaptureCanvas");
        if (existing != null)
        {
            canvas = existing.GetComponent<Canvas>();
        }

        if (canvas == null)
        {
            GameObject go = new GameObject("AutoCaptureCanvas");
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
        }

        // 创建或查找主面板
        GameObject panel = GameObject.Find("CapturePanelRoot");
        if (panel == null)
        {
            panel = new GameObject("CapturePanelRoot");
            panel.transform.SetParent(canvas.transform, false);
            panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0.1f);
            panelRect.anchorMax = new Vector2(0f, 0.9f);
            panelRect.sizeDelta = new Vector2(320, 0);
            panelRect.pivot = new Vector2(0f, 0.5f);

            var img = panel.AddComponent<Image>();
            // 如果提供了样式资源则应用样式颜色
            if (styles != null)
            {
                img.color = styles.Neutral900 * 0.9f;
            }
            else
            {
                img.color = new Color(0f, 0f, 0f, 0.6f);
            }

            VerticalLayoutGroup vlg = panel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 8;
            ContentSizeFitter csf = panel.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 标题
            var titleGO = CreateText("Title", "占领与运输面板", 18, TextAnchor.MiddleLeft);
            titleGO.transform.SetParent(panel.transform, false);

            // 占领任务部分（标题）
            var capLabel = CreateText("CapLabel", "占领任务", 14, TextAnchor.MiddleLeft);
            capLabel.transform.SetParent(panel.transform, false);

            // 占领任务的滚动视图
            var capScroll = CreateScrollArea("CaptureScroll");
            capScroll.transform.SetParent(panel.transform, false);
            captureContent = capScroll.transform.Find("Viewport/Content").GetComponent<RectTransform>();

            // 运输机群部分（标题）
            var trLabel = CreateText("TrLabel", "空运机群", 14, TextAnchor.MiddleLeft);
            trLabel.transform.SetParent(panel.transform, false);

            var trScroll = CreateScrollArea("TransportScroll");
            trScroll.transform.SetParent(panel.transform, false);
            transportContent = trScroll.transform.Find("Viewport/Content").GetComponent<RectTransform>();
        }
        else
        {
            panelRect = panel.GetComponent<RectTransform>();
            captureContent = panel.transform.Find("CaptureScroll/Viewport/Content") as RectTransform;
            transportContent = panel.transform.Find("TransportScroll/Viewport/Content") as RectTransform;
            // 如果此实例未设置 styles，尝试从 Resources 加载默认样式
            if (styles == null)
            {
                var res = Resources.Load<UIStylesSO>("UIStylesSO");
                if (res != null) styles = res;
            }
        }
    }

    private GameObject CreateText(string name, string text, int fontSize, TextAnchor anchor)
    {
        GameObject go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();

        if (tmpType != null)
        {
            var tmp = go.AddComponent(tmpType);
            if (tmpTextProp != null) tmpTextProp.SetValue(tmp, text, null);
            // 通过反射尝试设置 fontSize 和 color（适配 TextMeshPro）
            var fontSizeProp = tmpType.GetProperty("fontSize");
            var colorProp = tmpType.GetProperty("color");
            if (fontSizeProp != null) fontSizeProp.SetValue(tmp, fontSize, null);
            if (colorProp != null) colorProp.SetValue(tmp, Color.white, null);
            return go;
        }
        else
        {
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = fontSize;
            txt.color = Color.white;
            txt.alignment = anchor;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            return go;
        }
    }

    private void SetText(GameObject go, string value)
    {
        if (go == null) return;
        if (tmpType != null)
        {
            var comp = go.GetComponent(tmpType);
            if (comp != null && tmpTextProp != null)
            {
                tmpTextProp.SetValue(comp, value, null);
                return;
            }
        }
        var txt = go.GetComponent<Text>();
        if (txt != null) txt.text = value;
    }

    private string GetText(GameObject go)
    {
        if (go == null) return string.Empty;
        if (tmpType != null)
        {
            var comp = go.GetComponent(tmpType);
            if (comp != null && tmpTextProp != null)
            {
                return tmpTextProp.GetValue(comp)?.ToString() ?? string.Empty;
            }
        }
        var txt = go.GetComponent<Text>();
        if (txt != null) return txt.text;
        return string.Empty;
    }

    private GameObject CreateScrollArea(string name)
    {
        GameObject scrollGO = new GameObject(name);
        var rt = scrollGO.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300, 120);

        var scroll = scrollGO.AddComponent<ScrollRect>();
        var img = scrollGO.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.25f);

        // 视窗（Viewport）
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollGO.transform, false);
        var vrt = viewport.AddComponent<RectTransform>();
        vrt.anchorMin = new Vector2(0, 0);
        vrt.anchorMax = new Vector2(1, 1);
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        var mask = viewport.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        var vimg = viewport.AddComponent<Image>();
        vimg.color = new Color(0,0,0,0);

        // 内容（Content）
        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        var crt = content.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0, 1);
        crt.anchorMax = new Vector2(1, 1);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.anchoredPosition = Vector2.zero;
        var vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.childForceExpandHeight = false;
        vlg.childControlHeight = true;

        scroll.content = crt;
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.horizontal = false;

        return scrollGO;
    }

    private void RefreshUI()
    {
        // 更新占领任务
        if (mapCaptureSystem != null && captureContent != null)
        {
            var tasks = mapCaptureSystem.GetActiveCaptureTasks();
            // 标记存在的键
            var present = new HashSet<Vector2Int>();
            foreach (var t in tasks)
            {
                present.Add(t.position);
                if (!captureEntries.ContainsKey(t.position))
                {
                    var entry = CreateCaptureEntry(t);
                    entry.transform.SetParent(captureContent, false);
                    captureEntries[t.position] = entry;
                }
                UpdateCaptureEntry(captureEntries[t.position], t);
            }
            // 移除已完成的 UI
            var toRemove = new List<Vector2Int>();
            foreach (var kv in captureEntries)
            {
                if (!present.Contains(kv.Key)) toRemove.Add(kv.Key);
            }
            foreach (var r in toRemove)
            {
                Destroy(captureEntries[r]);
                captureEntries.Remove(r);
            }
        }

        // 更新运输列表
        if (fleetTransportSystem != null && transportContent != null)
        {
            var trans = fleetTransportSystem.ActiveTransports;
            var presentIds = new HashSet<string>();
            foreach (var t in trans)
            {
                if (t == null) continue;
                presentIds.Add(t.unitId);
                if (!transportEntries.ContainsKey(t.unitId))
                {
                    var e = CreateTransportEntry(t);
                    e.transform.SetParent(transportContent, false);
                    transportEntries[t.unitId] = e;
                }
                UpdateTransportEntry(transportEntries[t.unitId], t);
            }
            var toRem = new List<string>();
            foreach (var kv in transportEntries)
            {
                if (!presentIds.Contains(kv.Key)) toRem.Add(kv.Key);
            }
            foreach (var r in toRem)
            {
                Destroy(transportEntries[r]);
                transportEntries.Remove(r);
            }
        }
    }

    private GameObject CreateCaptureEntry(MapCaptureSystem.CaptureTaskInfo t)
    {
        GameObject go = new GameObject("CaptureEntry_" + t.position.x + "_" + t.position.y);
        var hrt = go.AddComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(280, 28);
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.childForceExpandWidth = true;

        var txtGO = CreateText("Label", string.Format("({0},{1}) - {2}", t.position.x, t.position.y, t.owner ?? "Neutral"), 14, TextAnchor.MiddleLeft);
        txtGO.transform.SetParent(go.transform, false);

        var timeGO = CreateText("Time", string.Format("{0:F1}s", t.remainingTime), 12, TextAnchor.MiddleRight);
        timeGO.transform.SetParent(go.transform, false);

        var btn = CreateButton("取消", 80);
        btn.transform.SetParent(go.transform, false);
        var btnComp = btn.GetComponent<Button>();
        // 使用局部拷贝以避免闭包捕获问题（事件回调中安全使用位置值）
        Vector2Int pos = t.position;
        btnComp.onClick.AddListener(() => { if (mapCaptureSystem != null) mapCaptureSystem.CancelCapture(pos); });

        return go;
    }

    private void UpdateCaptureEntry(GameObject entry, MapCaptureSystem.CaptureTaskInfo t)
    {
        if (entry == null) return;
        var children = entry.GetComponentsInChildren<Transform>(true);
        // 假设第一个文本子项为标签、第二个为时间（按创建顺序）
        if (children.Length >= 2)
        {
            SetText(children[1].gameObject, string.Format("({0},{1}) - {2}", t.position.x, t.position.y, t.owner ?? "Neutral"));
        }
        if (children.Length >= 3)
        {
            SetText(children[2].gameObject, string.Format("{0:F1}s", t.remainingTime));
        }
    }

    private GameObject CreateTransportEntry(Unit t)
    {
        GameObject go = new GameObject("TransportEntry_" + t.unitId);
        var hrt = go.AddComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(280, 36);
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.childForceExpandWidth = true;

        var txtGO = CreateText("Label", string.Format("{0} ({1})", t.unitId, t.teamId), 14, TextAnchor.MiddleLeft);
        txtGO.transform.SetParent(go.transform, false);

        // 燃料滑条（保留 Unity UI Slider）
        GameObject sliderGO = new GameObject("FuelSlider");
        sliderGO.transform.SetParent(go.transform, false);
        var slider = sliderGO.AddComponent<Slider>();
        slider.minValue = 0f; slider.maxValue = 1f; slider.interactable = false;
        var srt = sliderGO.GetComponent<RectTransform>(); srt.sizeDelta = new Vector2(120, 18);

        var btn = CreateButton("取消", 60);
        btn.transform.SetParent(go.transform, false);
        var btnComp = btn.GetComponent<Button>();
        string id = t.unitId;
        // 直接传入 Unit 实例以便 CancelTransport 能处理（注意这里传入的是引用类型，事件触发时 t 仍然有效）
        btnComp.onClick.AddListener(() => { if (fleetTransportSystem != null) fleetTransportSystem.CancelTransport(t); });

        return go;
    }

    private void UpdateTransportEntry(GameObject entry, Unit t)
    {
        if (entry == null) return;
        var children = entry.GetComponentsInChildren<Transform>(true);
        if (children.Length >= 1)
        {
            SetText(children[1].gameObject, string.Format("{0} ({1})", t.unitId, t.teamId));
        }
        var slider = entry.GetComponentInChildren<Slider>();
        if (slider != null)
        {
            slider.value = (t.maxFuel <= 0f) ? 0f : Mathf.Clamp01(t.fuel / t.maxFuel);
        }
    }

    private GameObject CreateButton(string label, float width)
    {
        GameObject go = new GameObject("Button_" + label);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, 24);
        var img = go.AddComponent<Image>();
        // 如果有样式则应用样式颜色
        if (styles != null)
        {
            img.color = styles.Danger;
        }
        else
        {
            img.color = new Color(0.8f, 0.2f, 0.2f, 1f);
        }
        var btn = go.AddComponent<Button>();

        var txtGO = CreateText("Text", label, 12, TextAnchor.MiddleCenter);
        txtGO.transform.SetParent(go.transform, false);
        return go;
    }
}

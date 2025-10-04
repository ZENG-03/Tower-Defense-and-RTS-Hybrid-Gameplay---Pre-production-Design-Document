#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// 编辑器工具：创建 CapturePanel 预制体并应用 UIStylesSO 配置
public static class CreateCapturePanelPrefab
{
    [MenuItem("Tools/Create CapturePanel Prefab")]
    public static void CreatePrefab()
    {
        string prefabDir = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(prefabDir))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        // 创建临时场景对象构建 UI
        var canvasGO = new GameObject("CapturePanelCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        var panel = new GameObject("CapturePanelRoot");
        panel.transform.SetParent(canvasGO.transform, false);
        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.1f);
        rect.anchorMax = new Vector2(0f, 0.9f);
        rect.sizeDelta = new Vector2(320, 0);
        rect.pivot = new Vector2(0f, 0.5f);
        var img = panel.AddComponent<UnityEngine.UI.Image>();

        // 从 UIStylesSO 应用颜色（如果存在）
        UIStylesSO styles = AssetDatabase.LoadAssetAtPath<UIStylesSO>("Assets/Resources/UIStylesSO.asset");
        if (styles != null)
        {
            img.color = styles.Neutral900 * 0.8f;
        }
        else
        {
            img.color = new Color(0f, 0f, 0f, 0.6f);
        }

        // 为结构添加垂直布局组
        var vlg = panel.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8,8,8,8);
        vlg.spacing = 8;

        var csf = panel.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        // 尝试挂载运行时控制器，方便预制体即用
        var controllerType = System.Type.GetType("CapturePanelController, Assembly-CSharp");
        Component controllerComp = null;
        if (controllerType != null)
        {
            controllerComp = panel.AddComponent(controllerType);
        }
        else
        {
            // 回退方案：尝试按脚本名添加组件（若程序集不同），若失败则留空，用户可手动添加 CapturePanelController
            var comp = panel.AddComponent(typeof(UnityEngine.MonoBehaviour));
            DestroyImmediate(comp);
        }

        // 如果添加了 CapturePanelController，尝试为其分配 Resources 中的 UIStylesSO
        if (controllerComp != null)
        {
            var styles = AssetDatabase.LoadAssetAtPath<UIStylesSO>("Assets/Resources/UIStylesSO.asset");
            if (styles != null)
            {
                var prop = controllerType.GetField("styles");
                if (prop != null)
                {
                    prop.SetValue(controllerComp, styles);
                }
                else
                {
                    // 尝试属性注入
                    var p = controllerType.GetProperty("styles");
                    if (p != null) p.SetValue(controllerComp, styles, null);
                }
            }
            else
            {
                // 回退方案：尝试从 Resources 根据名称加载并赋值（若资源位于 Resources 下）
                var res = Resources.Load<UIStylesSO>("UIStylesSO");
                if (res != null)
                {
                    var prop2 = controllerType.GetField("styles");
                    if (prop2 != null) prop2.SetValue(controllerComp, res);
                }
            }
        }

        // 标题
        var title = CreateText("Title", "占领与运输面板", 18, panel.transform);
        // 占领标签
        var capLabel = CreateText("CapLabel", "占领任务", 14, panel.transform);
        // 占领滚动区域
        var capScroll = CreateScrollArea("CaptureScroll", panel.transform);
        // 运输标签
        var trLabel = CreateText("TrLabel", "空运机群", 14, panel.transform);
        var trScroll = CreateScrollArea("TransportScroll", panel.transform);

        // 如果有样式资源，应用按钮颜色
        if (styles != null)
        {
            var buttons = panel.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            foreach (var b in buttons)
            {
                var bg = b.GetComponent<UnityEngine.UI.Image>(); if (bg != null) bg.color = styles.Danger;
            }
        }

        // 保存为预制体
        string prefabPath = prefabDir + "/CapturePanel.prefab";
        PrefabUtility.SaveAsPrefabAsset(canvasGO, prefabPath, out bool success);
        if (success)
        {
            Debug.Log("Created CapturePanel prefab at " + prefabPath);
        }
        else
        {
            Debug.LogWarning("Failed to create CapturePanel prefab.");
        }

        // 清理临时对象
        GameObject.DestroyImmediate(canvasGO);
        AssetDatabase.Refresh();
    }

    private static GameObject CreateText(string name, string text, int fontSize, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        // 尝试使用 TextMeshPro，如果可用则创建 TextMeshProUGUI，否则回退到 Unity UI Text
        var tmpType = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        if (tmpType != null)
        {
            var tmp = go.AddComponent(tmpType);
            // 使用反射设置属性
            var textProp = tmpType.GetProperty("text");
            var fontSizeProp = tmpType.GetProperty("fontSize");
            var colorProp = tmpType.GetProperty("color");
            if (textProp != null) textProp.SetValue(tmp, text, null);
            if (fontSizeProp != null) fontSizeProp.SetValue(tmp, fontSize, null);
            if (colorProp != null) colorProp.SetValue(tmp, Color.white, null);
            // alignment via enum or property (try simple approach)
            return go;
        }
        else
        {
            var txt = go.AddComponent<UnityEngine.UI.Text>();
            txt.text = text;
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.fontSize = fontSize;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            return go;
        }
    }

    private static GameObject CreateScrollArea(string name, Transform parent)
    {
        GameObject scrollGO = new GameObject(name);
        scrollGO.transform.SetParent(parent, false);
        var rt = scrollGO.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300, 120);

        var img = scrollGO.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color(0f, 0f, 0f, 0.25f);
        var scroll = scrollGO.AddComponent<UnityEngine.UI.ScrollRect>();

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollGO.transform, false);
        var vimg = viewport.AddComponent<UnityEngine.UI.Image>();
        vimg.color = new Color(0,0,0,0);
        var mask = viewport.AddComponent<UnityEngine.UI.Mask>();
        mask.showMaskGraphic = false;
        var vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = new Vector2(0,0); vrt.anchorMax = new Vector2(1,1); vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;

        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        var crt = content.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0,1); crt.anchorMax = new Vector2(1,1); crt.pivot = new Vector2(0.5f, 1f);
        var vlg = content.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        vlg.childForceExpandHeight = false; vlg.childControlHeight = true;

        scroll.content = crt;
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.horizontal = false;

        return scrollGO;
    }
}
#endif

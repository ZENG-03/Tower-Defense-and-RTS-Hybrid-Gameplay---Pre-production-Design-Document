#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

/// <summary>
/// CreateHUDAndPrefab 的实现：
/// - 从 EditorPrefs 读取 HUD 设置（字体、图标、烘焙背景、颜色、圆角、模板参数）
/// - 在场景中创建一个 Canvas + Button 布局，并将样式应用
/// - 将该布局保存为 prefab 到 Assets/Editor/HUDGenerated
///
/// 该实现为通用演示版。如需更复杂的布局（TextMeshPro、不同的层级结构等），请在此基础上扩展。
/// </summary>
public static class CreateHUDAndPrefab
{
    public static void CreateAll()
    {
        // 读取编辑器偏好设置（如果存在）
        string fontPath = EditorPrefs.GetString("HUD_FontPath", "");
        string iconPath = EditorPrefs.GetString("HUD_ButtonIconPath", "");
        string bakedPath = EditorPrefs.GetString("HUD_ButtonBackgroundPath", "");
        string topHex = EditorPrefs.GetString("HUD_ButtonTopColor", "#42999999");
        string bottomHex = EditorPrefs.GetString("HUD_ButtonBottomColor", "#2E2E2EFF");
        int corner = EditorPrefs.GetInt("HUD_ButtonCorner", 8);

        // 模板参数
        int btnWidth = EditorPrefs.GetInt("HUD_ButtonWidth", 200);
        int btnHeight = EditorPrefs.GetInt("HUD_ButtonHeight", 64);
        int fontSize = EditorPrefs.GetInt("HUD_ButtonFontSize", 20);
        string labelText = EditorPrefs.GetString("HUD_ButtonLabelText", "Button");
        int iconOffsetX = EditorPrefs.GetInt("HUD_ButtonIconOffsetX", 28);
        int spritePpu = EditorPrefs.GetInt("HUD_SpritePpu", 100);
        int bakeW = EditorPrefs.GetInt("HUD_BakeWidth", 256);
        int bakeH = EditorPrefs.GetInt("HUD_BakeHeight", 96);

        Font font = null;
        Sprite iconSprite = null;
        Sprite bakedSprite = null;
        Color topColor = Color.white;
        Color bottomColor = Color.gray;

        if (!string.IsNullOrEmpty(fontPath)) font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (!string.IsNullOrEmpty(iconPath)) iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        if (!string.IsNullOrEmpty(bakedPath)) bakedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bakedPath);
        ColorUtility.TryParseHtmlString(topHex, out topColor);
        ColorUtility.TryParseHtmlString(bottomHex, out bottomColor);

        string folder = "Assets/Editor/HUDGenerated";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Editor", "HUDGenerated");
        }

        // 创建临时 Canvas 对象
        GameObject rootCanvasGO = new GameObject("HUD_Sample_Canvas");
        Canvas canvas = rootCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvasGO.AddComponent<CanvasScaler>();
        rootCanvasGO.AddComponent<GraphicRaycaster>();

        // 创建一个容器 Panel
        GameObject panelGO = new GameObject("HUD_Panel");
        panelGO.transform.SetParent(rootCanvasGO.transform, false);
        RectTransform panelRT = panelGO.AddComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.sizeDelta = new Vector2(400, 200);

        // 创建按钮（使用模板尺寸）
        GameObject btnGO = new GameObject("HUD_Button");
        btnGO.transform.SetParent(panelGO.transform, false);
        RectTransform btnRT = btnGO.AddComponent<RectTransform>();
        btnRT.sizeDelta = new Vector2(btnWidth, btnHeight);

        Image bgImage = btnGO.AddComponent<Image>();
        Button btn = btnGO.AddComponent<Button>();

        // 如果有烘焙的九宫格 Sprite，就使用它并设为 Sliced
        if (bakedSprite != null)
        {
            bgImage.sprite = bakedSprite;
            bgImage.type = Image.Type.Sliced;
            bgImage.color = Color.white; // 使用贴图本身颜色
        }
        else
        {
            // 没有烘焙图时使用顶部颜色作为主色
            bgImage.color = topColor;
        }

        // 创建图标（如果有）
        GameObject iconGO = null;
        if (iconSprite != null)
        {
            iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(btnGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0, 0.5f);
            iconRT.anchorMax = new Vector2(0, 0.5f);
            iconRT.anchoredPosition = new Vector2(iconOffsetX, 0);
            iconRT.sizeDelta = new Vector2(32, 32);
            Image iconImg = iconGO.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
        }

        // 创建文本（使用模板文字和字号）
        GameObject textGO = new GameObject("Label");
        textGO.transform.SetParent(btnGO.transform, false);
        RectTransform textRT = textGO.AddComponent<RectTransform>();
        textRT.anchorMin = new Vector2(0.5f, 0.5f);
        textRT.anchorMax = new Vector2(0.5f, 0.5f);
        textRT.anchoredPosition = new Vector2(iconSprite != null ? iconOffsetX : 0, 0);
        textRT.sizeDelta = new Vector2(Mathf.Max(80, btnWidth - 64), Mathf.Max(20, btnHeight - 20));

        Text label = textGO.AddComponent<Text>();
        label.text = labelText;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        if (font != null) label.font = font;
        else label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = Mathf.Max(8, fontSize);

        // 添加运行时组件以便保存样式数据：UIButtonStyle
        var style = btnGO.AddComponent<TD_RTS.UI.UIButtonStyle>();
        style.topColor = topColor;
        style.bottomColor = bottomColor;
        style.cornerRadius = corner;
        style.texWidth = Mathf.Clamp(bakeW, 8, 2048);
        style.texHeight = Mathf.Clamp(bakeH, 8, 2048);
        if (iconSprite != null) style.icon = iconSprite;
        style.background = bgImage;
        // 尝试为 style 的 label/icon 引用赋值
        style.iconImage = iconGO != null ? iconGO.GetComponent<Image>() : null;
        style.label = label;

        // 如果没有外部烘焙贴图，则将运行时生成的贴图保存为资源并赋值给 bgImage，保证 prefab 包含贴图
        if (bakedSprite == null)
        {
            try
            {
                // 生成并保存为资源，使用时间戳防止覆盖
                string saveName = $"HUD_Button_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
                string savedPath = style.SaveGeneratedSpriteToAsset(folder, saveName, spritePpu);
                if (!string.IsNullOrEmpty(savedPath))
                {
                    Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(savedPath);
                    if (loaded != null)
                    {
                        bgImage.sprite = loaded;
                        bgImage.type = Image.Type.Sliced;
                        bgImage.color = Color.white;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("CreateHUDAndPrefab: failed to save runtime generated sprite - " + ex);
            }
        }

        // 将临时对象保存为 prefab
        string prefabPath = folder + "/HUD_Button.prefab";

        // 如果 prefab 已存在，询问用户覆盖/另存/取消
        bool proceedSave = true;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            int option = EditorUtility.DisplayDialogComplex("Prefab 已存在", "目标 prefab 已存在，选择操作：", "覆盖", "取消", "另存为新文件");
            // DisplayDialogComplex 返回 0=ok,1=cancel,2=alt
            if (option == 1)
            {
                // 取消
                proceedSave = false;
            }
            else if (option == 2)
            {
                // 另存为新文件（添加时间戳）
                string fileName = $"HUD_Button_{System.DateTime.Now:yyyyMMdd_HHmmss}.prefab";
                prefabPath = folder + "/" + fileName;
            }
            // option == 0 -> 覆盖，继续
        }

        if (proceedSave)
        {
            try
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(rootCanvasGO, prefabPath, InteractionMode.UserAction);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Create HUD", $"HUD prefab created at {prefabPath}", "OK");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("CreateHUDAndPrefab: failed to create prefab - " + ex);
                EditorUtility.DisplayDialog("Error", "创建 HUD prefab 失败，请查看控制台。", "OK");
            }
            finally
            {
                // 清理场景中的临时对象
                Object.DestroyImmediate(rootCanvasGO);
            }
        }
        else
        {
            // 用户取消 -> 清理并返回
            Object.DestroyImmediate(rootCanvasGO);
            EditorUtility.DisplayDialog("Cancelled", "已取消 prefab 创建。", "OK");
        }
    }
}
#endif

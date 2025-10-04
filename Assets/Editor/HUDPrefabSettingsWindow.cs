#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

public class HUDPrefabSettingsWindow : EditorWindow
{
    // 默认字体
    Font font;
    // 按钮图标
    Sprite buttonIcon;
    // 顶部颜色
    Color topColor = new Color(0.26f,0.26f,0.26f,1f);
    // 底部颜色
    Color bottomColor = new Color(0.18f,0.18f,0.18f,1f);
    // 圆角半径
    int cornerRadius = 8;
    // 烘焙宽度
    int bakeWidth = 256;
    // 烘焙高度
    int bakeHeight = 96;

    // 新增：按钮模板参数
    int btnWidth = 200;
    int btnHeight = 64;
    int fontSize = 20;
    string labelText = "Button";
    int iconOffsetX = 28;
    // 纹理导入 PPU
    int spritePpu = 100;
    int iconSize = 32;
    TextAnchor labelAlignment = TextAnchor.MiddleCenter;
    // 缓存策略：静态贴图缓存上限
    int spriteCacheLimit = 32;

    // Addressables 支持
    bool addressablesAvailable = false;
    bool useAddressables = false;
    string addressableGroupName = "";
    string addressPrefix = "";
    string[] addressableGroupOptions = new string[0];
    int addressableGroupIndex = 0;
    UnityEngine.Object addressableSettingsObj = null;
    string addressLabels = ""; // comma separated
    UnityEngine.Object[] addressableGroupObjects = new UnityEngine.Object[0];
    UnityEngine.Object addressableGroupSelectedObj = null;

    // 预览纹理（仅编辑器窗口中显示）
    Texture2D previewTex;

    // 新增：缓存上一次用于判断是否需要更新预览的值
    Color prevTopColor;
    Color prevBottomColor;
    int prevCornerRadius;
    int prevBakeWidth;
    int prevBakeHeight;
    string prevBakedPath;
    int prevBtnWidth;
    int prevBtnHeight;
    int prevFontSize;
    string prevLabelText;
    int prevIconOffsetX;
    int prevSpritePpu;
    int prevIconSize;
    TextAnchor prevLabelAlignment;
    int prevSpriteCacheLimit;

    HUDProjectSettings projectSettings;
    enum Lang { Chinese = 0, English = 1 }
    Lang lang = Lang.Chinese;
    // 本地化字典（仅覆盖主要 UI 文本，更多键可按需添加）
    string L(string key)
    {
        // 中文优先
        if (lang == Lang.Chinese)
        {
            switch (key)
            {
                case "title": return "HUD 预设设置";
                case "defaults": return "HUD 预设默认";
                case "template": return "预设模板";
                case "preview": return "预览";
                case "save": return "保存设置";
                case "export": return "导出模板";
                case "import": return "导入模板";
                case "create": return "立即创建 HUD";
                case "bake": return "烘焙按钮背景";
                case "clearBake": return "清除烘焙背景";
                case "applyScene": return "应用到当前场景的 HUD";
                case "recentTemplates": return "最近的模板";
                case "importSelected": return "导入选中模板";
                default: return key;
            }
        }
        // English fallback
        switch (key)
        {
            case "title": return "HUD Prefab Settings";
            case "defaults": return "HUD Prefab Defaults";
            case "template": return "Prefab Template";
            case "preview": return "Preview";
            case "save": return "Save Settings";
            case "export": return "Export Template";
            case "import": return "Import Template";
            case "create": return "Create HUD Now";
            case "bake": return "Bake Button Background";
            case "clearBake": return "Clear Baked Background";
            case "applyScene": return "Apply To Existing HUD in Scene";
            case "recentTemplates": return "Recent Templates";
            case "importSelected": return "Import Selected Template";
            default: return key;
        }
    }

    [MenuItem("Tools/HUD Prefab Settings")]
    public static void ShowWindow()
    {
        var w = GetWindow<HUDPrefabSettingsWindow>("HUD 预设设置");
        w.minSize = new Vector2(360, 320);
    }

    void OnEnable()
    {
        //从 EditorPrefs 加载
        string fontPath = EditorPrefs.GetString("HUD_FontPath", "");
        if (!string.IsNullOrEmpty(fontPath)) font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        string iconPath = EditorPrefs.GetString("HUD_ButtonIconPath", "");
        if (!string.IsNullOrEmpty(iconPath)) buttonIcon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        string topHex = EditorPrefs.GetString("HUD_ButtonTopColor", "#42999999");
        string bottomHex = EditorPrefs.GetString("HUD_ButtonBottomColor", "#2E2E2EFF");
        ColorUtility.TryParseHtmlString(topHex, out topColor);
        ColorUtility.TryParseHtmlString(bottomHex, out bottomColor);
        cornerRadius = EditorPrefs.GetInt("HUD_ButtonCorner", 8);
        // 加载模板参数
        btnWidth = EditorPrefs.GetInt("HUD_ButtonWidth", 200);
        btnHeight = EditorPrefs.GetInt("HUD_ButtonHeight", 64);
        fontSize = EditorPrefs.GetInt("HUD_ButtonFontSize", 20);
        labelText = EditorPrefs.GetString("HUD_ButtonLabelText", "Button");
        iconOffsetX = EditorPrefs.GetInt("HUD_ButtonIconOffsetX", 28);
        spritePpu = EditorPrefs.GetInt("HUD_SpritePpu", 100);
        iconSize = EditorPrefs.GetInt("HUD_ButtonIconSize", 32);
        labelAlignment = (TextAnchor)EditorPrefs.GetInt("HUD_ButtonLabelAlignment", (int)TextAnchor.MiddleCenter);
        spriteCacheLimit = EditorPrefs.GetInt("HUD_SpriteCacheLimit", 32);
        // load or create project-level settings (ScriptableObject)
        projectSettings = HUDProjectSettings.LoadOrCreate();
        // apply project settings defaults if EditorPrefs not set
        if (!EditorPrefs.HasKey("HUD_SpriteCacheLimit")) spriteCacheLimit = projectSettings.spriteCacheLimit;
        if (!EditorPrefs.HasKey("HUD_SpritePpu")) spritePpu = projectSettings.spritePpu;

        // Addressables 设置加载
        useAddressables = EditorPrefs.GetBool("HUD_UseAddressables", false);
        addressableGroupName = EditorPrefs.GetString("HUD_AddressablesGroup", "");
        addressPrefix = EditorPrefs.GetString("HUD_AddressPrefix", "");
        addressLabels = EditorPrefs.GetString("HUD_AddressLabels", "");
        string settingsPath = EditorPrefs.GetString("HUD_AddressablesSettingsPath", "");
        if (!string.IsNullOrEmpty(settingsPath)) addressableSettingsObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(settingsPath);
        // 检测 Addressables 包（反射）并列出分组
        var aasType = System.Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettings, Unity.Addressables.Editor");
        addressablesAvailable = aasType != null;
        if (addressablesAvailable)
        {
            TryLoadAddressableGroups();
        }
        // 初始化缓存值
        prevTopColor = topColor;
        prevBottomColor = bottomColor;
        prevCornerRadius = cornerRadius;
        prevBakeWidth = bakeWidth;
        prevBakeHeight = bakeHeight;
        prevBakedPath = EditorPrefs.GetString("HUD_ButtonBackgroundPath", "");
        prevBtnWidth = btnWidth;
        prevBtnHeight = btnHeight;
        prevFontSize = fontSize;
        prevLabelText = labelText;
        prevIconOffsetX = iconOffsetX;
        prevSpritePpu = spritePpu;
        prevIconSize = iconSize;
        prevLabelAlignment = labelAlignment;
        // 初始化预览（优先显示已烘焙资源）
        GeneratePreview();
    }

    void OnDisable()
    {
        if (previewTex != null) { DestroyImmediate(previewTex); previewTex = null; }
    }

    void OnGUI()
    {
        // 顶部语言选择
        lang = (Lang)EditorGUILayout.Popup((int)lang, new string[]{"中文","English"}, GUILayout.Width(150));
        GUILayout.Label(L("defaults"), EditorStyles.boldLabel);
        EditorGUILayout.Space();
        font = (Font)EditorGUILayout.ObjectField("默认字体", font, typeof(Font), false);
        buttonIcon = (Sprite)EditorGUILayout.ObjectField("按钮图标 (可选)", buttonIcon, typeof(Sprite), false);
        EditorGUILayout.Space();
        topColor = EditorGUILayout.ColorField("按钮顶部颜色", topColor);
        bottomColor = EditorGUILayout.ColorField("按钮底部颜色", bottomColor);
        cornerRadius = EditorGUILayout.IntSlider("按钮圆角半径", cornerRadius, 0, 32);
        EditorGUILayout.Space();
        bakeWidth = EditorGUILayout.IntField("烘焙宽度 (像素)", bakeWidth);
        bakeHeight = EditorGUILayout.IntField("烘焙高度 (像素)", bakeHeight);
        EditorGUILayout.Space();
        GUILayout.Label(L("template"), EditorStyles.boldLabel);
        btnWidth = EditorGUILayout.IntField("按钮宽度 (像素)", btnWidth);
        btnHeight = EditorGUILayout.IntField("按钮高度 (像素)", btnHeight);
        fontSize = EditorGUILayout.IntField("标签字体大小", fontSize);
        labelText = EditorGUILayout.TextField("标签文本", labelText);
        iconOffsetX = EditorGUILayout.IntField("图标偏移 X", iconOffsetX);
        iconSize = EditorGUILayout.IntField("图标大小 (像素)", iconSize);
        labelAlignment = (TextAnchor)EditorGUILayout.EnumPopup("标签对齐方式", labelAlignment);
        spriteCacheLimit = EditorGUILayout.IntField("贴图缓存上限", spriteCacheLimit);
        spritePpu = EditorGUILayout.IntField("纹理像素每单位", spritePpu);
        EditorGUILayout.Space();
        // Addressables UI（仅在包存在时显示）
        if (addressablesAvailable)
        {
            useAddressables = EditorGUILayout.Toggle("使用 Addressables", useAddressables);
            if (useAddressables)
            {
                // settings object field
                addressableSettingsObj = EditorGUILayout.ObjectField("Addressables 设置", addressableSettingsObj, typeof(UnityEngine.Object), false);
                if (addressableSettingsObj != null)
                {
                    string p = AssetDatabase.GetAssetPath(addressableSettingsObj);
                    EditorGUILayout.LabelField("设置路径", p);
                }
                // 分组下拉
                if (addressableGroupOptions != null && addressableGroupOptions.Length > 0)
                {
                    addressableGroupIndex = Mathf.Clamp(addressableGroupIndex, 0, addressableGroupOptions.Length - 1);
                    addressableGroupIndex = EditorGUILayout.Popup("Addressables 分组", addressableGroupIndex, addressableGroupOptions);
                    addressableGroupName = addressableGroupOptions[addressableGroupIndex];
                    // 同步显示为对象引用，方便用户识别（Group 对象来自 AddressableAssetSettings.groups）
                    if (addressableGroupObjects != null && addressableGroupObjects.Length > addressableGroupIndex)
                    {
                        addressableGroupSelectedObj = addressableGroupObjects[addressableGroupIndex];
                        EditorGUILayout.ObjectField("选中分组对象", addressableGroupSelectedObj, typeof(UnityEngine.Object), false);
                    }
                }
                else
                {
                    EditorGUILayout.LabelField("未找到 Addressables 分组。");
                }
                addressPrefix = EditorGUILayout.TextField("地址前缀", addressPrefix);
                addressLabels = EditorGUILayout.TextField("地址标签 (逗号分隔)", addressLabels);
            }
        }
        else
        {
            EditorGUILayout.HelpBox("未检测到 Addressables 包。请安装 Addressables 包以启用集成。", MessageType.Info);
        }

        // TextMeshPro 帮助区：提供说明与一键复制 define 到剪贴板（不自动修改 PlayerSettings）
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("TextMeshPro (TMP) 支持", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("若项目安装了 TextMeshPro，可启用强类型支持以在 Inspector 中直接使用 TextMeshProUGUI 字段。工具不会自动修改 PlayerSettings；你可以手动添加脚本定义 TMP_PRESENT。", MessageType.Info);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("复制 define 到剪贴板 (TMP_PRESENT)"))
        {
            EditorGUIUtility.systemCopyBuffer = "TMP_PRESENT";
            EditorUtility.DisplayDialog("已复制", "已把脚本定义符号 'TMP_PRESENT' 复制到剪贴板，请按需将其添加到 PlayerSettings -> Scripting Define Symbols。", "OK");
        }
        if (GUILayout.Button("如何启用 (说明)"))
        {
            EditorUtility.DisplayDialog("启用说明", "在 Unity 菜单中打开: Edit -> Project Settings -> Player -> Other Settings -> Scripting Define Symbols，在对应 Build Target Group 中添加 'TMP_PRESENT'，保存后 Unity 将重新编译并启用强类型 TMP 字段。", "OK");
        }
        // Addressables 编译支持一键启用/禁用（会修改 PlayerSettings）
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Addressables 编译支持", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("如果你想使用更可靠的编译期 Addressables API，需要在当前 Build Target Group 添加脚本定义符号 ADDRESSABLES_PRESENT。启用后将使用编译期实现；禁用则回退到反射实现。", MessageType.Info);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("启用编译期 Addressables 支持 (添加 ADDRESSABLES_PRESENT)"))
        {
            string title = lang == Lang.Chinese ? "启用编译期 Addressables 支持" : "Enable Addressables Compile Support";
            string msg = lang == Lang.Chinese ? "启用将修改 PlayerSettings 并触发重新编译，是否继续？" : "Enabling will modify PlayerSettings and trigger a recompile. Continue?";
            if (EditorUtility.DisplayDialog(title, msg, lang == Lang.Chinese ? "确定" : "Yes", lang == Lang.Chinese ? "取消" : "No"))
            {
                AddressablesDefineHelper.AddDefine();
                EditorUtility.DisplayDialog(lang == Lang.Chinese ? "已启用" : "Enabled", lang == Lang.Chinese ? "已添加 ADDRESSABLES_PRESENT 并触发编译。" : "Added ADDRESSABLES_PRESENT and triggered compilation.", "OK");
                var aasType = System.Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettings, Unity.Addressables.Editor");
                addressablesAvailable = aasType != null;
            }
        }
        if (GUILayout.Button("禁用编译期 Addressables 支持 (移除 ADDRESSABLES_PRESENT)"))
        {
            string title = lang == Lang.Chinese ? "禁用编译期 Addressables 支持" : "Disable Addressables Compile Support";
            string msg = lang == Lang.Chinese ? "禁用将从 PlayerSettings 中移除定义符并触发重新编译，是否继续？" : "Disabling will remove the define from PlayerSettings and trigger a recompile. Continue?";
            if (EditorUtility.DisplayDialog(title, msg, lang == Lang.Chinese ? "确定" : "Yes", lang == Lang.Chinese ? "取消" : "No"))
            {
                AddressablesDefineHelper.RemoveDefine();
                EditorUtility.DisplayDialog(lang == Lang.Chinese ? "已禁用" : "Disabled", lang == Lang.Chinese ? "已从 PlayerSettings 中移除 ADDRESSABLES_PRESENT。" : "Removed ADDRESSABLES_PRESENT from PlayerSettings.", "OK");
                var aasType = System.Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettings, Unity.Addressables.Editor");
                addressablesAvailable = aasType != null;
            }
        }
        EditorGUILayout.EndHorizontal();

        // 预览区域
        GUILayout.Label(L("preview"), EditorStyles.boldLabel);
        Rect previewRect = GUILayoutUtility.GetRect(320, 96, GUILayout.ExpandWidth(true));
        if (previewTex != null)
        {
            // 保持纵横比并居中显示
            GUI.DrawTexture(previewRect, previewTex, ScaleMode.ScaleToFit, true);
        }
        else
        {
            EditorGUI.DrawRect(previewRect, new Color(0,0,0,0.15f));
            GUI.Label(previewRect, "(预览不可用)", EditorStyles.miniLabel);
        }

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(L("save"))) SaveSettings();
        if (GUILayout.Button(L("export"))) { SaveSettings(); ExportTemplate(); }
        if (GUILayout.Button(L("import"))) { SaveSettings(); ImportTemplate(); }
        if (GUILayout.Button(L("create"))) { SaveSettings(); CreateHUD(); }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(L("bake"))) BakeBackground();
        if (GUILayout.Button(L("clearBake"))) { EditorPrefs.DeleteKey("HUD_ButtonBackgroundPath"); EditorUtility.DisplayDialog("已清除", "已从 EditorPrefs 中移除烘焙背景路径。", "OK"); GeneratePreview(); }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        // 新增：将当前设置应用到场景中所有存在的 UIButtonStyle
        if (GUILayout.Button(L("applyScene")))
         {
-            if (EditorUtility.DisplayDialog("应用设置", "此操作会修改当前场景中所有的 UIButtonStyle 组件，是否继续？", "是", "取消"))
+            if (EditorUtility.DisplayDialog(lang==Lang.Chinese?"应用设置":"Apply Settings", lang==Lang.Chinese?"此操作会修改当前场景中所有的 UIButtonStyle 组件，是否继续？":"This will modify all UIButtonStyle components in the open scene. Continue?", lang==Lang.Chinese?"是":"Yes", lang==Lang.Chinese?"取消":"Cancel"))
             {
                 ApplyToScene();
             }
         }

        EditorGUILayout.HelpBox("设置将保存到 EditorPrefs，并被 Create HUD 工具使用。烘焙将生成切片(sprite)资源并保存在 Assets/Editor/HUDGenerated。", MessageType.Info);

        // 若用户修改颜色或尺寸，则刷新预览（只在值变化时重建，以避免每帧分配纹理）
        if (HasSettingsChanged())
        {
            GeneratePreview();
            CacheCurrentSettings();
        }

        // Show recent templates dropdown and allow quick import
        OnGUI_TemplatesList();
    }

    // 检查设置是否发生变化
    bool HasSettingsChanged()
    {
        string bakedPath = EditorPrefs.GetString("HUD_ButtonBackgroundPath", "");
        return prevTopColor != topColor || prevBottomColor != bottomColor || prevCornerRadius != cornerRadius || prevBakeWidth != bakeWidth || prevBakeHeight != bakeHeight || prevBakedPath != bakedPath || prevBtnWidth != btnWidth || prevBtnHeight != btnHeight || prevFontSize != fontSize || prevLabelText != labelText || prevIconOffsetX != iconOffsetX || prevSpritePpu != spritePpu || prevIconSize != iconSize || prevLabelAlignment != labelAlignment || prevSpriteCacheLimit != spriteCacheLimit;
    }

    // 缓存当前设置
    void CacheCurrentSettings()
    {
        prevTopColor = topColor;
        prevBottomColor = bottomColor;
        prevCornerRadius = cornerRadius;
        prevBakeWidth = bakeWidth;
        prevBakeHeight = bakeHeight;
        prevBakedPath = EditorPrefs.GetString("HUD_ButtonBackgroundPath", "");
        prevBtnWidth = btnWidth;
        prevBtnHeight = btnHeight;
        prevFontSize = fontSize;
        prevLabelText = labelText;
        prevIconOffsetX = iconOffsetX;
        prevSpritePpu = spritePpu;
        prevIconSize = iconSize;
        prevLabelAlignment = labelAlignment;
        prevSpriteCacheLimit = spriteCacheLimit;
    }

    void SaveSettings()
    {
        if (font != null)
        {
            string p = AssetDatabase.GetAssetPath(font);
            if (!string.IsNullOrEmpty(p)) EditorPrefs.SetString("HUD_FontPath", p);
        }
        else EditorPrefs.DeleteKey("HUD_FontPath");

        if (buttonIcon != null)
        {
            string p = AssetDatabase.GetAssetPath(buttonIcon);
            if (!string.IsNullOrEmpty(p)) EditorPrefs.SetString("HUD_ButtonIconPath", p);
        }
        else EditorPrefs.DeleteKey("HUD_ButtonIconPath");

        string topHex = ColorUtility.ToHtmlStringRGBA(topColor);
        string bottomHex = ColorUtility.ToHtmlStringRGBA(bottomColor);
        EditorPrefs.SetString("HUD_ButtonTopColor", "#" + topHex);
        EditorPrefs.SetString("HUD_ButtonBottomColor", "#" + bottomHex);
        EditorPrefs.SetInt("HUD_ButtonCorner", cornerRadius);
        // 保存 prefab 模板参数
        EditorPrefs.SetInt("HUD_ButtonWidth", btnWidth);
        EditorPrefs.SetInt("HUD_ButtonHeight", btnHeight);
        EditorPrefs.SetInt("HUD_ButtonFontSize", fontSize);
        EditorPrefs.SetString("HUD_ButtonLabelText", labelText);
        EditorPrefs.SetInt("HUD_ButtonIconOffsetX", iconOffsetX);
        EditorPrefs.SetInt("HUD_SpritePpu", spritePpu);
        EditorPrefs.SetInt("HUD_ButtonIconSize", iconSize);
        EditorPrefs.SetInt("HUD_ButtonLabelAlignment", (int)labelAlignment);
        EditorPrefs.SetInt("HUD_SpriteCacheLimit", spriteCacheLimit);
        // Addressables 设置保存
        EditorPrefs.SetBool("HUD_UseAddressables", useAddressables);
        EditorPrefs.SetString("HUD_AddressablesGroup", addressableGroupName);
        EditorPrefs.SetString("HUD_AddressPrefix", addressPrefix);
        EditorPrefs.SetString("HUD_AddressLabels", addressLabels);
        // save settings asset path if selected
        if (addressableSettingsObj != null)
        {
            string sp = AssetDatabase.GetAssetPath(addressableSettingsObj);
            EditorPrefs.SetString("HUD_AddressablesSettingsPath", sp);
        }
        EditorPrefs.SetInt("HUD_BakeWidth", bakeWidth);
        EditorPrefs.SetInt("HUD_BakeHeight", bakeHeight);
        EditorUtility.DisplayDialog("已保存", "HUD 预设设置已保存到 EditorPrefs。", "OK");
        // 更新预览
        GeneratePreview();
        CacheCurrentSettings();
        // 将缓存限制应用到运行时缓存管理
        TD_RTS.UI.UIButtonStyle.SetCacheLimit(spriteCacheLimit);
        // persist into project settings asset as well
        if (projectSettings == null) projectSettings = HUDProjectSettings.LoadOrCreate();
        projectSettings.spriteCacheLimit = spriteCacheLimit;
        projectSettings.spritePpu = spritePpu;
        EditorUtility.SetDirty(projectSettings);
        AssetDatabase.SaveAssets();
    }

    void CreateHUD()
    {
        //调用 CreateHUDAndPrefab.CreateAll
        try
        {
            CreateHUDAndPrefab.CreateAll();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("创建 HUD 失败: " + ex);
            EditorUtility.DisplayDialog("错误", "创建 HUD 失败。请查看控制台获取详细信息。", "确定");
        }
    }

    void BakeBackground()
    {
        // 确保文件夹
        string folder = "Assets/Editor/HUDGenerated";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Editor", "HUDGenerated");
        // 生成纹理
        int w = Mathf.Clamp(bakeWidth, 32, 2048);
        int h = Mathf.Clamp(bakeHeight, 16, 1024);
        // 校验圆角不能超过尺寸的一半
        int r = Mathf.Clamp(cornerRadius, 0, Mathf.Min(w, h) / 2);
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            Color col = Color.Lerp(bottomColor, topColor, v);
            for (int x = 0; x < w; x++)
            {
                float alpha = 1f;
                float dx = 0f, dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; alpha = AlphaCorner(dx, dy, r); }
                else if (x < r && y >= h - r) { dx = r - x; dy = y - (h - r - 1); alpha = AlphaCorner(dx, dy, r); }
                else if (x >= w - r && y < r) { dx = x - (w - r - 1); dy = r - y; alpha = AlphaCorner(dx, dy, r); }
                else if (x >= w - r && y >= h - r) { dx = x - (w - r - 1); dy = y - (h - r - 1); alpha = AlphaCorner(dx, dy, r); }
                col.a = col.a * alpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        byte[] png = tex.EncodeToPNG();
        string fileName = $"button_bg_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        string path = Path.Combine(folder, fileName).Replace("\\", "/");
        try
        {
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("写入烘焙背景失败: " + ex);
            EditorUtility.DisplayDialog("错误", "写入烘焙纹理到磁盘失败。请查看控制台获取详细信息。", "确定");
            return;
        }

        // 配置导入程序
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.isReadable = true;
            // 使用设置的 PPU（像素每单位）
            ti.spritePixelsPerUnit = spritePpu;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            // 使用像素值作为九宫格边界（圆角裁剪）
            ti.spriteBorder = new Vector4(r, r, r, r);
            AssetDatabase.WriteImportSettingsIfDirty(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        // 保存到编辑器偏好设置
        EditorPrefs.SetString("HUD_ButtonBackgroundPath", path);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("烘焙完成", $"烘焙背景已保存到 {path}", "确定");

        // 更新预览
        GeneratePreview();
        CacheCurrentSettings();
    }

    // 平滑的圆角 alpha 计算（抗锯齿）
    float AlphaCorner(float dx, float dy, int r)
    {
        float dist = Mathf.Sqrt(dx * dx + dy * dy);
        if (dist >= r) return 0f;
        // 距离越接近 r，越透明；使用平滑过渡
        float t = Mathf.Clamp01(1f - (dist / r));
        // 使用平滑插值提高视觉效果
        return Mathf.SmoothStep(0f, 1f, t);
    }

    // 生成窗口预览纹理；如果存在已烘焙资源则优先显示该资源
    void GeneratePreview()
    {
        // 先尝试加载已烘焙的背景图（如果有并且路径有效）
        string bakedPath = EditorPrefs.GetString("HUD_ButtonBackgroundPath", "");
        if (!string.IsNullOrEmpty(bakedPath))
        {
            Texture2D baked = AssetDatabase.LoadAssetAtPath<Texture2D>(bakedPath);
            if (baked != null)
            {
                if (previewTex != null) { DestroyImmediate(previewTex); previewTex = null; }
                // 直接使用烘焙纹理的实例（非拷贝）以减少内存分配
                previewTex = baked;
                Repaint();
                return;
            }
        }

        // 否则基于当前设置生成预览纹理（内存中临时纹理）
        if (previewTex != null) { DestroyImmediate(previewTex); previewTex = null; }
        int w = Mathf.Clamp(bakeWidth, 64, 1024);
        int h = Mathf.Clamp(bakeHeight, 24, 512);
        // 确保最小尺寸
        w = Mathf.Max(8, w);
        h = Mathf.Max(8, h);
        previewTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        int r = Mathf.Clamp(cornerRadius, 0, Mathf.Min(w, h) / 2);
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            Color col = Color.Lerp(bottomColor, topColor, v);
            for (int x = 0; x < w; x++)
            {
                float alpha = 1f;
                float dx = 0f, dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; alpha = AlphaCorner(dx, dy, r); }
                else if (x < r && y >= h - r) { dx = r - x; dy = y - (h - r - 1); alpha = AlphaCorner(dx, dy, r); }
                else if (x >= w - r && y < r) { dx = x - (w - r - 1); dy = r - y; alpha = AlphaCorner(dx, dy, r); }
                else if (x >= w - r && y >= h - r) { dx = x - (w - r - 1); dy = y - (h - r - 1); alpha = AlphaCorner(dx, dy, r); }
                col.a = col.a * alpha;
                previewTex.SetPixel(x, y, col);
            }
        }
        previewTex.Apply();
        Repaint();
    }

    // 应用当前设置到场景中所有存在的 UIButtonStyle 组件
    void ApplyToScene()
    {
        var all = UnityEngine.Object.FindObjectsOfType<TD_RTS.UI.UIButtonStyle>();
        int count = 0;
        foreach (var s in all)
        {
            UnityEditor.Undo.RecordObject(s, "Apply HUD Prefab Settings");
            s.topColor = topColor;
            s.bottomColor = bottomColor;
            s.cornerRadius = cornerRadius;
            s.texWidth = bakeWidth;
            s.texHeight = bakeHeight;
            // 同步模板参数到组件（字体大小/label 字符串/图标偏移作为示例）
            var txt = s.label;
            if (txt != null) { txt.text = labelText; txt.fontSize = fontSize; }
            // 若存在 TMP 字段则也写入（通过 tmpLabel object 或强类型）
            // 图标偏移需 UI 具体实现，这里尝试移动 iconImage 的 RectTransform
            if (s.iconImage != null)
            {
                var rt = s.iconImage.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(iconOffsetX, rt.anchoredPosition.y);
                // 设置图标大小
                rt.sizeDelta = new Vector2(iconSize, iconSize);
            }
            // 设置 label 对齐
            if (s.label != null) s.label.alignment = labelAlignment;
            if (buttonIcon != null) s.icon = buttonIcon;
            s.ApplyStyle();
            UnityEditor.EditorUtility.SetDirty(s);
            count++;
        }
        if (count > 0)
        {
            UnityEditor.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("已应用", $"已将设置应用到场景中 {count} 个 UIButtonStyle 组件。", "确定");
        }
        else
        {
            EditorUtility.DisplayDialog("无组件", "在当前场景中未找到 UIButtonStyle 组件。", "确定");
        }
    }

    // 导出当前模板为 JSON（保存到 Assets/Editor/HUDGenerated）
    void ExportTemplate()
    {
        string folder = GetTemplatesFolder();
        var data = new TemplateData()
        {
            fontPath = font != null ? AssetDatabase.GetAssetPath(font) : null,
            buttonIconPath = buttonIcon != null ? AssetDatabase.GetAssetPath(buttonIcon) : null,
            topColor = ColorUtility.ToHtmlStringRGBA(topColor),
            bottomColor = ColorUtility.ToHtmlStringRGBA(bottomColor),
            cornerRadius = cornerRadius,
            bakeWidth = bakeWidth,
            bakeHeight = bakeHeight,
            btnWidth = btnWidth,
            btnHeight = btnHeight,
            fontSize = fontSize,
            labelText = labelText,
            iconOffsetX = iconOffsetX,
            iconSize = iconSize,
            labelAlignment = (int)labelAlignment,
            spritePpu = spritePpu,
            spriteCacheLimit = spriteCacheLimit
        };
        string json = JsonUtility.ToJson(data, true);
        string fileName = $"hud_template_{System.DateTime.Now:yyyyMMdd_HHmmss}.json";
        string path = System.IO.Path.Combine(folder, fileName).Replace("\\", "/");
        try
        {
            System.IO.File.WriteAllText(path, json);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            EditorUtility.DisplayDialog("导出完成", $"模板已导出到 {path}", "确定");
        }
        catch (System.Exception ex)
        {
            Debug.LogError("导出模板失败: " + ex);
            EditorUtility.DisplayDialog("错误", "导出模板失败。请查看控制台获取详细信息。", "确定");
        }
    }

    // Show recent templates dropdown and allow quick import
    void OnGUI_TemplatesList()
    {
        string folder = GetTemplatesFolder();
        var guids = AssetDatabase.FindAssets("hud_template_", new string[] { folder });
        var list = new System.Collections.Generic.List<string>();
        foreach (var g in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (p.EndsWith(".json")) list.Add(p);
        }
        if (list.Count > 0)
        {
            int sel = EditorGUILayout.Popup(L("recentTemplates"), 0, list.ToArray());
            if (GUILayout.Button(L("importSelected")))
            {
                ImportTemplatePath(list[sel]);
            }
        }
    }

    void ImportTemplatePath(string path)
    {
        try
        {
            string json = System.IO.File.ReadAllText(path);
            var data = JsonUtility.FromJson<TemplateData>(json);
            if (data != null)
            {
                if (!string.IsNullOrEmpty(data.fontPath)) font = AssetDatabase.LoadAssetAtPath<Font>(data.fontPath);
                else font = null;
                if (!string.IsNullOrEmpty(data.buttonIconPath)) buttonIcon = AssetDatabase.LoadAssetAtPath<Sprite>(data.buttonIconPath);
                else buttonIcon = null;
                ColorUtility.TryParseHtmlString("#" + data.topColor.TrimStart('#'), out topColor);
                ColorUtility.TryParseHtmlString("#" + data.bottomColor.TrimStart('#'), out bottomColor);
                cornerRadius = data.cornerRadius;
                bakeWidth = data.bakeWidth;
                bakeHeight = data.bakeHeight;
                btnWidth = data.btnWidth;
                btnHeight = data.btnHeight;
                fontSize = data.fontSize;
                labelText = data.labelText;
                iconOffsetX = data.iconOffsetX;
                iconSize = data.iconSize;
                labelAlignment = (TextAnchor)data.labelAlignment;
                spritePpu = data.spritePpu;
                spriteCacheLimit = data.spriteCacheLimit;
                TD_RTS.UI.UIButtonStyle.SetCacheLimit(spriteCacheLimit);
                SaveSettings();
                GeneratePreview();
                EditorUtility.DisplayDialog("导入完成", "模板已导入并应用。", "确定");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("导入模板失败: " + ex);
            EditorUtility.DisplayDialog("错误", "导入模板失败。请查看控制台获取详细信息。", "确定");
        }
    }

    // templates directory helper
    string GetTemplatesFolder()
    {
        string folder = "Assets/Editor/HUDTemplates";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Editor", "HUDTemplates");
            AssetDatabase.Refresh();
        }
        return folder;
    }

    void TryLoadAddressableGroups()
    {
        // 通过反射读取 Addressables 的 group 列表
        try
        {
            var settingsType = System.Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettings, Unity.Addressables.Editor");
            if (settingsType == null) return;
            var defaultObjectType = System.Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettingsDefaultObject, Unity.Addressables.Editor");
            if (defaultObjectType == null) return;
            var settingsProp = defaultObjectType.GetProperty("Settings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            var settings = settingsProp.GetValue(null, null);
            if (settings == null) return;
            var groupsProp = settingsType.GetProperty("groups", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            var groups = groupsProp.GetValue(settings, null) as System.Collections.IEnumerable;
            var list = new System.Collections.Generic.List<string>();
            var objList = new System.Collections.Generic.List<UnityEngine.Object>();
            foreach (var g in groups)
            {
                var nameProp = g.GetType().GetProperty("Name") ?? g.GetType().GetProperty("name");
                string gname = nameProp != null ? (string)nameProp.GetValue(g, null) : g.ToString();
                list.Add(gname);
                // 尝试把组对象添加为可显示的引用（作为子对象引用）
                objList.Add((UnityEngine.Object)g);
            }
            addressableGroupOptions = list.ToArray();
            addressableGroupObjects = objList.ToArray();
            // set index from name
            addressableGroupIndex = 0;
            for (int i = 0; i < addressableGroupOptions.Length; i++) if (addressableGroupOptions[i] == addressableGroupName) { addressableGroupIndex = i; break; }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("加载 Addressables 分组失败: " + ex.Message);
            addressableGroupOptions = new string[0];
        }
    }

    void ImportTemplate()
    {
        string path = EditorUtility.OpenFilePanel("导入 HUD 模板 JSON", "Assets/Editor/HUDGenerated", "json");
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            string json = System.IO.File.ReadAllText(path);
            var data = JsonUtility.FromJson<TemplateData>(json);
            if (data != null)
            {
                if (!string.IsNullOrEmpty(data.fontPath)) font = AssetDatabase.LoadAssetAtPath<Font>(data.fontPath);
                else font = null;
                if (!string.IsNullOrEmpty(data.buttonIconPath)) buttonIcon = AssetDatabase.LoadAssetAtPath<Sprite>(data.buttonIconPath);
                else buttonIcon = null;
                ColorUtility.TryParseHtmlString("#" + data.topColor.TrimStart('#'), out topColor);
                ColorUtility.TryParseHtmlString("#" + data.bottomColor.TrimStart('#'), out bottomColor);
                cornerRadius = data.cornerRadius;
                bakeWidth = data.bakeWidth;
                bakeHeight = data.bakeHeight;
                btnWidth = data.btnWidth;
                btnHeight = data.btnHeight;
                fontSize = data.fontSize;
                labelText = data.labelText;
                iconOffsetX = data.iconOffsetX;
                iconSize = data.iconSize;
                labelAlignment = (TextAnchor)data.labelAlignment;
                spritePpu = data.spritePpu;
                spriteCacheLimit = data.spriteCacheLimit;
                // apply cache limit
                TD_RTS.UI.UIButtonStyle.SetCacheLimit(spriteCacheLimit);
                SaveSettings();
                GeneratePreview();
                EditorUtility.DisplayDialog("导入完成", "模板已导入并应用。", "确定");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("导入模板失败: " + ex);
            EditorUtility.DisplayDialog("错误", "导入模板失败。请查看控制台获取详细信息。", "确定");
        }
    }

    [System.Serializable]
    class TemplateData
    {
        public string fontPath;
        public string buttonIconPath;
        public string topColor;
        public string bottomColor;
        public int cornerRadius;
        public int bakeWidth;
        public int bakeHeight;
        public int btnWidth;
        public int btnHeight;
        public int fontSize;
        public string labelText;
        public int iconOffsetX;
        public int iconSize;
        public int labelAlignment;
        public int spritePpu;
        public int spriteCacheLimit;
    }
}
#endif

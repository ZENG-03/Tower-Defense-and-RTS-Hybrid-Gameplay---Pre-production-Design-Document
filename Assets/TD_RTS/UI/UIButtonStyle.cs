using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
#if TMP_PRESENT
using TMPro;
#endif

namespace TD_RTS.UI
{
    /// <summary>
    /// UIButtonStyle 的实现：
    /// - 可以在编辑器或运行时将样式应用到指定的 Image (background)、iconImage、Text(label) 或 TMP（通过反射）
    /// - 优先使用已有的烘焙九宫格 Sprite（优先），否则根据 topColor/bottomColor 与 cornerRadius 动态生成渐变贴图并创建 Sprite
    /// - 在编辑器里会在 OnValidate 时自动应用样式，方便调试
    /// - 支持运行时生成贴图结果缓存，避免重复生成相同贴图
    /// </summary>
    [AddComponentMenu("TD_RTS/UI/UIButtonStyle")]
    public class UIButtonStyle : MonoBehaviour
    {
        [Header("Style Data")]
        public Color topColor = Color.white;          // 按钮顶部颜色
        public Color bottomColor = Color.gray;        // 按钮底部颜色
        public int cornerRadius = 8;                  // 圆角（像素）
        public int texWidth = 256;                    // 生成纹理宽度（像素）
        public int texHeight = 96;                    // 生成纹理高度（像素）

        [Header("References")]
        public Image background;                      // 背景 Image（优先使用其已有 sprite）
        public Image iconImage;                       // 图标 Image（可为 null）
        public Text label;                            // Unity UI Text（可为 null）
#if TMP_PRESENT
        public TextMeshProUGUI tmpLabel;              // TextMeshPro 直接强类型支持（需要定义 TMP_PRESENT）
#else
        public UnityEngine.Object tmpLabel;           // TextMeshProUGUI 引用（作为 UnityEngine.Object 以避免直接依赖 TMP 包）
#endif

        [Header("Optional Resources")]
        public Sprite icon;                           // 备用图标资源（用于赋值到 iconImage）

        // 内部缓存：最后一次生成的运行时 Sprite（避免重复泄漏）
        Sprite runtimeGeneratedSprite;
        // 静态缓存：避免不同组件重复生成相同贴图
        static Dictionary<string, Sprite> s_spriteCache = new Dictionary<string, Sprite>();
        // LRU 管理：维护键次序，最近使用放前面
        static LinkedList<string> s_lru = new LinkedList<string>();
        static int s_cacheLimit = 32; // 默认缓存上限

        // 设置缓存上限（编辑器可调用）
        public static void SetCacheLimit(int limit)
        {
            s_cacheLimit = Mathf.Max(1, limit);
            // 如果当前缓存超出限制，逐一移除最旧
            while (s_spriteCache.Count > s_cacheLimit)
            {
                var last = s_lru.Last;
                if (last == null) break;
                string key = last.Value;
                s_lru.RemoveLast();
                if (s_spriteCache.TryGetValue(key, out Sprite sp))
                {
                    if (sp != null)
                    {
#if UNITY_EDITOR
                        UnityEngine.Object.DestroyImmediate(sp.texture);
                        UnityEngine.Object.DestroyImmediate(sp);
#else
                        UnityEngine.Object.Destroy(sp.texture);
                        UnityEngine.Object.Destroy(sp);
#endif
                    }
                    s_spriteCache.Remove(key);
                }
            }
        }

        /// <summary>
        /// 将当前样式应用到引用的 UI 元素上。
        /// 可在编辑器（通过 HUD 工具）或运行时被调用。
        /// </summary>
        public void ApplyStyle()
        {
            // 应用图标
            if (iconImage != null)
            {
                if (icon != null)
                {
                    iconImage.sprite = icon;
                    iconImage.enabled = true;
                }
                else if (iconImage.sprite == null)
                {
                    iconImage.enabled = false; // 没有图标则隐藏
                }
            }

            // 应用文本（优先 TMP，如果存在）
            if (tmpLabel != null)
            {
                ApplyToTMP(tmpLabel, label != null ? label.text : "Button", Color.white);
            }
            else if (label != null)
            {
                label.color = Color.white;
            }

            // 应用背景：
            if (background != null)
            {
                // 如果背景已有 Sprite 并且被设置为 Sliced，优先保留原状，仅调整 tint
                if (background.sprite != null && background.type == Image.Type.Sliced)
                {
                    background.color = Color.white;
                }
                else
                {
                    EnsureRuntimeSprite();
                    if (runtimeGeneratedSprite != null)
                    {
                        background.sprite = runtimeGeneratedSprite;
                        background.type = Image.Type.Sliced;
                        background.color = Color.white;
                    }
                    else
                    {
                        background.sprite = null;
                        background.color = topColor;
                        background.type = Image.Type.Simple;
                    }
                }
            }
        }

        // 在编辑器调整值时自动应用（仅在编辑器模式生效）
        void OnValidate()
        {
#if UNITY_EDITOR
            if (!UnityEditor.EditorApplication.isPlayingOrWillChangePlayMode)
            {
                ApplyStyle();
            }
#endif
        }

        void OnDestroy()
        {
            CleanupRuntimeSprite();
        }

        void OnDisable()
        {
            // 保留缓存，但清理组件生成的 runtimeGeneratedSprite 实例（如果不在缓存中）
            if (runtimeGeneratedSprite != null && !IsSpriteInCache(runtimeGeneratedSprite))
            {
#if UNITY_EDITOR
                DestroyImmediate(runtimeGeneratedSprite.texture);
                DestroyImmediate(runtimeGeneratedSprite);
#else
                Destroy(runtimeGeneratedSprite.texture);
                Destroy(runtimeGeneratedSprite);
#endif
                runtimeGeneratedSprite = null;
            }
        }

        void CleanupRuntimeSprite()
        {
            if (runtimeGeneratedSprite != null && !IsSpriteInCache(runtimeGeneratedSprite))
            {
#if UNITY_EDITOR
                DestroyImmediate(runtimeGeneratedSprite.texture);
                DestroyImmediate(runtimeGeneratedSprite);
#else
                Destroy(runtimeGeneratedSprite.texture);
                Destroy(runtimeGeneratedSprite);
#endif
                runtimeGeneratedSprite = null;
            }
        }

        bool IsSpriteInCache(Sprite s)
        {
            if (s == null) return false;
            foreach (var kv in s_spriteCache)
            {
                if (kv.Value == s) return true;
            }
            return false;
        }

        // 确保生成并缓存 runtimeGeneratedSprite
        void EnsureRuntimeSprite()
        {
            // 如果已有则直接返回
            if (runtimeGeneratedSprite != null) return;

            int w = Mathf.Clamp(texWidth, 8, 2048);
            int h = Mathf.Clamp(texHeight, 8, 2048);
            int r = Mathf.Clamp(cornerRadius, 0, Mathf.Min(w, h) / 2);

            string key = GenerateCacheKey(topColor, bottomColor, w, h, r);
            if (s_spriteCache.TryGetValue(key, out Sprite cached))
            {
                // 更新 LRU：将 key 提到最前面
                var node = s_lru.Find(key);
                if (node != null) s_lru.Remove(node);
                s_lru.AddFirst(key);
                runtimeGeneratedSprite = cached;
                return;
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = gameObject.name + "_btn_gen";
            tex.wrapMode = TextureWrapMode.Clamp;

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

            Vector4 border = new Vector4(r, r, r, r);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = gameObject.name + "_btn_sprite";

            runtimeGeneratedSprite = s;
            // 缓存并维护 LRU
            s_spriteCache[key] = s;
            s_lru.AddFirst(key);
            // 若超出上限，移除最后一个
            if (s_spriteCache.Count > s_cacheLimit)
            {
                var last = s_lru.Last;
                if (last != null)
                {
                    string oldKey = last.Value;
                    s_lru.RemoveLast();
                    if (s_spriteCache.TryGetValue(oldKey, out Sprite oldSp))
                    {
#if UNITY_EDITOR
                        UnityEngine.Object.DestroyImmediate(oldSp.texture);
                        UnityEngine.Object.DestroyImmediate(oldSp);
#else
                        UnityEngine.Object.Destroy(oldSp.texture);
                        UnityEngine.Object.Destroy(oldSp);
#endif
                    }
                    s_spriteCache.Remove(oldKey);
                }
            }
        }

        string GenerateCacheKey(Color a, Color b, int w, int h, int r)
        {
            return a.r + "," + a.g + "," + a.b + "," + a.a + "|" + b.r + "," + b.g + "," + b.b + "," + b.a + "|" + w + "x" + h + "|r" + r;
        }

        // 平滑的圆角 alpha 计算（抗锯齿）
        float AlphaCorner(float dx, float dy, int r)
        {
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dist >= r) return 0f;
            float t = Mathf.Clamp01(1f - (dist / r));
            return Mathf.SmoothStep(0f, 1f, t);
        }

        // 通过反射向 TMP_Text（TextMeshProUGUI）写入文本与颜色
        void ApplyToTMP(UnityEngine.Object tmpObj, string text, Color color)
        {
            if (tmpObj == null) return;
#if TMP_PRESENT
            // 强类型设置（TextMeshProUGUI）
            var tmp = tmpObj as TMPro.TextMeshProUGUI;
            if (tmp != null)
            {
                tmp.text = text;
                tmp.color = color;
                return;
            }
#endif
            // 退回到反射以兼容未定义 TMP_PRESENT 的场景
            var type = tmpObj.GetType();
            // 尝试找到 text 属性或字段
            var propText = type.GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
            if (propText != null && propText.CanWrite)
            {
                propText.SetValue(tmpObj, text, null);
            }
            else
            {
                var field = type.GetField("m_text", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null) field.SetValue(tmpObj, text);
            }

            // 设置颜色 属性名为 color
            var propColor = type.GetProperty("color", BindingFlags.Instance | BindingFlags.Public);
            if (propColor != null && propColor.CanWrite)
            {
                propColor.SetValue(tmpObj, color, null);
            }
        }

        // 编辑器下：把运行时生成的贴图保存为资源（PNG -> 导入为 Sprite），并把 background 指向该资源
        public string SaveGeneratedSpriteToAsset(string relativeFolder = "Assets/Editor/HUDGenerated", string fileName = null, int ppu = 100)
        {
#if UNITY_EDITOR
            EnsureRuntimeSprite();
            if (runtimeGeneratedSprite == null) return null;
            if (string.IsNullOrEmpty(fileName)) fileName = gameObject.name + "_btn_saved.png";
            if (!UnityEditor.AssetDatabase.IsValidFolder(relativeFolder))
            {
                UnityEditor.AssetDatabase.CreateFolder("Assets/Editor", "HUDGenerated");
            }
            string path = System.IO.Path.Combine(relativeFolder, fileName).Replace("\\", "/");
            try
            {
                byte[] png = runtimeGeneratedSprite.texture.EncodeToPNG();
                System.IO.File.WriteAllBytes(path, png);
                UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
                UnityEditor.TextureImporter ti = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
                if (ti != null)
                {
                    ti.textureType = UnityEditor.TextureImporterType.Sprite;
                    ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.isReadable = true;
                    ti.spriteBorder = new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius);
+                    // 如果传入的 ppu 非正数，则尝试从项目级设置或 EditorPrefs 获取默认 PPU
+                    int finalPpu = ppu;
+                    if (finalPpu <= 0)
+                    {
+                        // 优先使用项目设置的 HUDProjectSettings
+                        var proj = HUDProjectSettings.LoadOrCreate();
+                        if (proj != null && proj.spritePpu > 0) finalPpu = proj.spritePpu;
+                        else finalPpu = UnityEditor.EditorPrefs.GetInt("HUD_SpritePpu", 100);
+                    }
+                    ti.spritePixelsPerUnit = finalPpu;
                     UnityEditor.AssetDatabase.WriteImportSettingsIfDirty(path);
                     UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
                }
                Sprite sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                {
                    // 添加一个默认标签，便于通过 AssetDatabase 查找或后续处理
                    UnityEditor.AssetDatabase.SetLabels(sp, new string[] { "HUD_ButtonBackground" });
                    background.sprite = sp;
                    background.type = Image.Type.Sliced;

                    // 尝试将导入的 Sprite 加入 Addressables（如果项目中包含 Addressables 编辑器 API）
                    try
                    {
                        var aasDefaultType = System.Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettingsDefaultObject, Unity.Addressables.Editor");
                        if (aasDefaultType != null)
                        {
                            var settingsProp = aasDefaultType.GetProperty("Settings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
                            var settings = settingsProp.GetValue(null, null);
                            if (settings != null)
                            {
                                var settingsType = settings.GetType();
                                // 获取默认组
                                var defaultGroupProp = settingsType.GetProperty("DefaultGroup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                                object defaultGroup = null;
                                if (defaultGroupProp != null) defaultGroup = defaultGroupProp.GetValue(settings, null);

                                // 获取 GUID
                                string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
                                // 尝试调用 CreateOrMoveEntry(guid, group)
                                var createMethod = settingsType.GetMethod("CreateOrMoveEntry", new System.Type[] { typeof(string), defaultGroup != null ? defaultGroup.GetType() : typeof(object) });
                                if (createMethod != null)
                                {
                                    var entry = createMethod.Invoke(settings, new object[] { guid, defaultGroup });
                                    if (entry != null)
                                    {
                                        // 尝试设置 address 为文件名
                                        var entryType = entry.GetType();
                                        var addressProp = entryType.GetProperty("address");
                                        if (addressProp != null)
                                        {
                                            string addr = System.IO.Path.GetFileNameWithoutExtension(path);
                                            addressProp.SetValue(entry, addr, null);
                                        }
                                        // 标记 settings dirty
                                        var setDirtyMethod = settingsType.GetMethod("SetDirty", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                                        if (setDirtyMethod != null) setDirtyMethod.Invoke(settings, null);
                                        UnityEngine.Debug.Log("Added sprite to Addressables: " + path);
                                    }
                                }
                            }
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning("Addressables integration skipped or failed: " + ex.Message);
                    }

                    return path;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError("SaveGeneratedSpriteToAsset failed: " + ex);
            }
#endif
            return null;
        }

        // 编辑器接口：清除静态缓存（销毁缓存中的纹理与 Sprite）
        public static void ClearSpriteCache()
        {
#if UNITY_EDITOR
            foreach (var kv in s_spriteCache)
            {
                Sprite sp = kv.Value;
                if (sp != null)
                {
                    if (sp.texture != null) UnityEngine.Object.DestroyImmediate(sp.texture);
                    UnityEngine.Object.DestroyImmediate(sp);
                }
            }
#else
            // 运行时请不要调用此方法或自行管理资源
            foreach (var kv in s_spriteCache)
            {
                Sprite sp = kv.Value;
                if (sp != null)
                {
                    if (sp.texture != null) UnityEngine.Object.Destroy(sp.texture);
                    UnityEngine.Object.Destroy(sp);
                }
            }
#endif
            s_spriteCache.Clear();
            s_lru.Clear();
        }
    }
}

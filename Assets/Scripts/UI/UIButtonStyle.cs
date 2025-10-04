using UnityEngine;
using UnityEngine.UI;

namespace TD_RTS.UI
{
    [RequireComponent(typeof(Image))]
    /// <summary>
    /// 简单的按钮样式生成器：生成圆角渐变背景并可附加图标
    /// - 在运行或编辑器模式下均可使用 ApplyStyle() 生成或应用背景
    /// - 可选：使用预先烘焙的 backgroundSprite（Sprite）代替运行时生成
    /// - 此脚本提供生成纹理的最小实现，并在编辑器模式下提供 Bake 保存为资源（通过 ContextMenu）
    /// </summary>
    public class UIButtonStyle : MonoBehaviour
    {
        [Header("Gradient")]
        public Color topColor = new Color(0.26f, 0.26f, 0.26f, 1f);
        public Color bottomColor = new Color(0.18f, 0.18f, 0.18f, 1f);
        [Range(4,64)] public int texWidth = 128;
        [Range(4,64)] public int texHeight = 48;
        [Header("Corner radius (px)")]
        public int cornerRadius = 8;

        [Header("Optional icon")]
        public Sprite icon;
        public Vector2 iconSize = new Vector2(20,20);
        public Vector2 iconOffset = new Vector2(-56, 0);

        public Sprite backgroundSprite; // optional: use pre-baked background sprite asset instead of generating one

        Image img;
        RectTransform rt;
        GameObject iconGO;

        void Awake()
        {
            img = GetComponent<Image>();
            rt = GetComponent<RectTransform>();
            ApplyStyle();
        }

        void OnValidate()
        {
            // apply in editor when values change
            if (!Application.isPlaying) { ApplyStyle(); }
        }

        public void ApplyStyle()
        {
            if (img == null) img = GetComponent<Image>();
            if (img == null) return;

            if (backgroundSprite != null)
            {
                img.sprite = backgroundSprite;
                img.type = Image.Type.Sliced;
                // ensure sprite border was set when created
                return;
            }

            // generate rounded gradient texture
            Texture2D tex = GenerateRoundedGradient(texWidth, texHeight, cornerRadius, topColor, bottomColor);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            spr.border = new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius);
            img.sprite = spr;
            img.type = Image.Type.Sliced;
            // Note: slicing will not work perfectly without 9-slice metadata, but Image.Type.Sliced with center rect uses sprite.border; set border approximated
            spr.border = new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius);

            // icon
            if (icon != null)
            {
                if (iconGO == null)
                {
                    iconGO = new GameObject("Icon");
                    iconGO.transform.SetParent(transform, false);
                    var irt = iconGO.AddComponent<RectTransform>(); irt.sizeDelta = iconSize;
                    var ii = iconGO.AddComponent<Image>(); ii.raycastTarget = false;
                }
                var iiComp = iconGO.GetComponent<Image>(); iiComp.sprite = icon;
                var irt2 = iconGO.GetComponent<RectTransform>(); irt2.sizeDelta = iconSize; irt2.anchoredPosition = iconOffset;
            }
            else
            {
                if (iconGO != null) { DestroyImmediate(iconGO); iconGO = null; }
            }
        }

        Texture2D GenerateRoundedGradient(int w, int h, int r, Color top, Color bottom)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color col = Color.Lerp(bottom, top, v);
                for (int x = 0; x < w; x++)
                {
                    // rounded corners alpha
                    float alpha = 1f;
                    // distance to nearest corner if within r
                    float dx = 0f, dy = 0f;
                    if (x < r && y < r) { dx = r - x; dy = r - y; alpha = AlphaForCorner(dx, dy, r); }
                    else if (x < r && y >= h - r) { dx = r - x; dy = y - (h - r - 1); alpha = AlphaForCorner(dx, dy, r); }
                    else if (x >= w - r && y < r) { dx = x - (w - r - 1); dy = r - y; alpha = AlphaForCorner(dx, dy, r); }
                    else if (x >= w - r && y >= h - r) { dx = x - (w - r - 1); dy = y - (h - r - 1); alpha = AlphaForCorner(dx, dy, r); }
                    col.a = col.a * alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            return tex;
        }

        float AlphaForCorner(float dx, float dy, int r)
        {
            // if outside circle radius, alpha 0, else 1; simple hard mask
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            return dist > r ? 0f : 1f;
        }

#if UNITY_EDITOR
        // 编辑器辅助：把当前配置烘焙为 PNG 并保存为 Sprite 资源，同时尝试设置 sprite 的 border 用于 Sliced 模式
        [ContextMenu("Bake Background (Editor)")]
        public void BakeAndSaveBackground()
        {
            string folder = "Assets/Editor/HUDGenerated";
            if (!UnityEditor.AssetDatabase.IsValidFolder(folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Editor", "HUDGenerated");
            int w = Mathf.Clamp(texWidth, 32, 2048);
            int h = Mathf.Clamp(texHeight, 16, 1024);
            Texture2D tex = GenerateRoundedGradient(w, h, Mathf.Clamp(cornerRadius, 0, Mathf.Min(w, h)/2), topColor, bottomColor);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            string fileName = $"button_bg_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
            string path = System.IO.Path.Combine(folder, fileName).Replace("\\", "/");
            System.IO.File.WriteAllBytes(path, png);
            UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
            // configure importer
            var ti = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
            if (ti != null)
            {
                ti.textureType = UnityEditor.TextureImporterType.Sprite;
                ti.spriteImportMode = UnityEditor.SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.isReadable = true;
                ti.spritePixelsPerUnit = 100;
                ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
                ti.spriteBorder = new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius);
                UnityEditor.AssetDatabase.WriteImportSettingsIfDirty(path);
                UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
            }
            // assign to backgroundSprite and re-apply
            var sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) { backgroundSprite = sp; ApplyStyle(); UnityEditor.EditorUtility.SetDirty(this); }
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEditor.AssetDatabase.Refresh();
            UnityEditor.EditorUtility.DisplayDialog("Baked", $"Baked background saved to {path}", "OK");
        }
#endif
    }
}

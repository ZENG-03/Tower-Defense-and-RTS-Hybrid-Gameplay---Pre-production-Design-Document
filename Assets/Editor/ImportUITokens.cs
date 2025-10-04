// 文件: Assets/Editor/ImportUITokens.cs
// 说明: 编辑器工具，用于将仓库根目录下的 ui_tokens.json 导入到 Unity 的 UIStylesSO.asset 中
// 更新: 添加中文注释、异常保护、缺失字段警告

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public class ImportUITokens : EditorWindow
{
    [MenuItem("Tools/Import UI Tokens")]
    public static void Import()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string tokensPath = Path.Combine(repoRoot, "ui_tokens.json");

        if (!File.Exists(tokensPath))
        {
            Debug.LogError($"ui_tokens.json not found at {tokensPath}");
            return;
        }

        string json = null;
        try
        {
            json = File.ReadAllText(tokensPath);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to read ui_tokens.json: " + e.Message);
            return;
        }

        SimpleTokenRoot jobj = null;
        try
        {
            jobj = JsonUtility.FromJson<SimpleTokenRoot>(json);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to parse ui_tokens.json via JsonUtility: " + e.Message);
            return;
        }

        if (jobj == null)
        {
            Debug.LogError("Parsed ui_tokens.json is null or not in expected format.");
            return;
        }

        // Create resources folder if not exists
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string assetPath = "Assets/Resources/UIStylesSO.asset";
        UIStylesSO asset = AssetDatabase.LoadAssetAtPath<UIStylesSO>(assetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<UIStylesSO>();
            AssetDatabase.CreateAsset(asset, assetPath);
        }

        // Map tokens if present (使用 TryParse 并对缺失字段给出提示)
        if (jobj.colors != null)
        {
            Color tmp;
            if (!string.IsNullOrEmpty(jobj.colors.primary) && ColorUtility.TryParseHtmlString(jobj.colors.primary, out tmp)) asset.Primary = tmp; else Debug.LogWarning("ui_tokens.json: colors.primary missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.secondary) && ColorUtility.TryParseHtmlString(jobj.colors.secondary, out tmp)) asset.Secondary = tmp; else Debug.LogWarning("ui_tokens.json: colors.secondary missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.warning) && ColorUtility.TryParseHtmlString(jobj.colors.warning, out tmp)) asset.Warning = tmp; else Debug.LogWarning("ui_tokens.json: colors.warning missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.danger) && ColorUtility.TryParseHtmlString(jobj.colors.danger, out tmp)) asset.Danger = tmp; else Debug.LogWarning("ui_tokens.json: colors.danger missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.success) && ColorUtility.TryParseHtmlString(jobj.colors.success, out tmp)) asset.Success = tmp; else Debug.LogWarning("ui_tokens.json: colors.success missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.neutral900) && ColorUtility.TryParseHtmlString(jobj.colors.neutral900, out tmp)) asset.Neutral900 = tmp; else Debug.LogWarning("ui_tokens.json: colors.neutral900 missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.neutral700) && ColorUtility.TryParseHtmlString(jobj.colors.neutral700, out tmp)) asset.Neutral700 = tmp; else Debug.LogWarning("ui_tokens.json: colors.neutral700 missing or invalid");
            if (!string.IsNullOrEmpty(jobj.colors.neutral300) && ColorUtility.TryParseHtmlString(jobj.colors.neutral300, out tmp)) asset.Neutral300 = tmp; else Debug.LogWarning("ui_tokens.json: colors.neutral300 missing or invalid");
        }
        else
        {
            Debug.LogWarning("ui_tokens.json: 'colors' section missing");
        }

        if (jobj.fonts != null)
        {
            if (!string.IsNullOrEmpty(jobj.fonts.family)) asset.FontFamily = jobj.fonts.family; else Debug.LogWarning("ui_tokens.json: fonts.family missing");
            if (jobj.fonts.sizes != null)
            {
                asset.H1 = jobj.fonts.sizes.h1 > 0 ? jobj.fonts.sizes.h1 : asset.H1;
                asset.H2 = jobj.fonts.sizes.h2 > 0 ? jobj.fonts.sizes.h2 : asset.H2;
                asset.H3 = jobj.fonts.sizes.h3 > 0 ? jobj.fonts.sizes.h3 : asset.H3;
                asset.Body = jobj.fonts.sizes.body > 0 ? jobj.fonts.sizes.body : asset.Body;
            }
            else Debug.LogWarning("ui_tokens.json: fonts.sizes missing");
        }
        else
        {
            Debug.LogWarning("ui_tokens.json: 'fonts' section missing");
        }

        if (jobj.spacing != null)
        {
            asset.Gutter = jobj.spacing.gutter > 0 ? jobj.spacing.gutter : asset.Gutter;
            asset.CardPaddingMobile = jobj.spacing.cardPaddingMobile > 0 ? jobj.spacing.cardPaddingMobile : asset.CardPaddingMobile;
            asset.CardPaddingPC = jobj.spacing.cardPaddingPC > 0 ? jobj.spacing.cardPaddingPC : asset.CardPaddingPC;
        }
        else
        {
            Debug.LogWarning("ui_tokens.json: 'spacing' section missing");
        }

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("UI tokens imported to UIStylesSO.asset");
    }

    // Simple classes for JsonUtility parsing
    [System.Serializable]
    private class SimpleTokenRoot
    {
        public TokenColors colors;
        public TokenFonts fonts;
        public TokenSpacing spacing;
    }
    [System.Serializable]
    private class TokenColors
    {
        public string primary;
        public string secondary;
        public string warning;
        public string danger;
        public string success;
        public string neutral900;
        public string neutral700;
        public string neutral300;
    }
    [System.Serializable]
    private class TokenFonts
    {
        public string family;
        public TokenFontSizes sizes;
    }
    [System.Serializable]
    private class TokenFontSizes
    {
        public int h1;
        public int h2;
        public int h3;
        public int body;
    }
    [System.Serializable]
    private class TokenSpacing
    {
        public int gutter;
        public int cardPaddingMobile;
        public int cardPaddingPC;
    }
}
#endif

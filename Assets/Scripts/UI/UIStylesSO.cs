using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// UI 样式配置 ScriptableObject
// 用途：将 ui_tokens.json 的颜色/字体/间距映射为 Unity 可编辑资源，供运行时或编辑器工具读取。
[CreateAssetMenu(fileName = "UIStyles", menuName = "Game/UI Styles", order = 1)]
public class UIStylesSO : ScriptableObject
{
    [Header("Colors")]
    [Tooltip("主色，用于品牌色/主要按钮背景")]
    public Color Primary = new Color(47f/255f,128f/255f,237f/255f);
    [Tooltip("次要色，用于强调或次级按钮")]
    public Color Secondary = new Color(242f/255f,201f/255f,76f/255f);
    [Tooltip("警告色")]
    public Color Warning = new Color(242f/255f,153f/255f,74f/255f);
    [Tooltip("危险色")]
    public Color Danger = new Color(235f/255f,87f/255f,87f/255f);
    [Tooltip("成功色")]
    public Color Success = new Color(39f/255f,174f/255f,96f/255f);

    [Header("Neutral")]
    [Tooltip("底色 900")]
    public Color Neutral900 = new Color(11f/255f,26f/255f,43f/255f);
    [Tooltip("中性色 700")]
    public Color Neutral700 = new Color(58f/255f,74f/255f,90f/255f);
    [Tooltip("中性色 300")]
    public Color Neutral300 = new Color(230f/255f,238f/255f,248f/255f);

    [Header("Typography")]
    [Tooltip("首选字体名称；仅用于记录，实际应用需加载对应 Font 资源")]
    public string FontFamily = "Source Han Sans";
    [Tooltip("H1 字号（像素/pt）")]
    public int H1 = 28;
    [Tooltip("H2 字号（像素/pt）")]
    public int H2 = 22;
    [Tooltip("H3 字号（像素/pt）")]
    public int H3 = 18;
    [Tooltip("正文字号（像素/pt）")]
    public int Body = 14;

    [Header("Spacing")]
    [Tooltip("全局间距基准（Gutter）")]
    public int Gutter = 8;
    [Tooltip("卡片内边距 - 移动端")]
    public int CardPaddingMobile = 16;
    [Tooltip("卡片内边距 - PC")]
    public int CardPaddingPC = 24;
}

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TD_RTS.UI.UIButtonStyle))]
public class UIButtonStyleEditor : Editor
{
    SerializedProperty topColorProp;
    SerializedProperty bottomColorProp;
    SerializedProperty cornerProp;
    SerializedProperty texWProp;
    SerializedProperty texHProp;
    SerializedProperty backgroundProp;
    SerializedProperty iconImageProp;
    SerializedProperty labelProp;
    SerializedProperty tmpLabelProp;
    SerializedProperty iconProp;

    void OnEnable()
    {
        // 绑定序列化属性，便于在自定义 Inspector 中显示与编辑
        topColorProp = serializedObject.FindProperty("topColor");
        bottomColorProp = serializedObject.FindProperty("bottomColor");
        cornerProp = serializedObject.FindProperty("cornerRadius");
        texWProp = serializedObject.FindProperty("texWidth");
        texHProp = serializedObject.FindProperty("texHeight");
        backgroundProp = serializedObject.FindProperty("background");
        iconImageProp = serializedObject.FindProperty("iconImage");
        labelProp = serializedObject.FindProperty("label");
        tmpLabelProp = serializedObject.FindProperty("tmpLabel");
        iconProp = serializedObject.FindProperty("icon");
    }

    public override void OnInspectorGUI()
    {
        // 更新序列化对象以显示最新值
        serializedObject.Update();

        // 样式数据字段（中文标签由属性名说明）
        EditorGUILayout.PropertyField(topColorProp);
        EditorGUILayout.PropertyField(bottomColorProp);
        EditorGUILayout.PropertyField(cornerProp);
        EditorGUILayout.PropertyField(texWProp);
        EditorGUILayout.PropertyField(texHProp);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
        // 绑定的 UI 引用（background/image/label）
        EditorGUILayout.PropertyField(backgroundProp);
        EditorGUILayout.PropertyField(iconImageProp);
        EditorGUILayout.PropertyField(labelProp);
        // 如果项目中安装了 TextMeshPro，可把 TextMeshProUGUI 拖到这里
        EditorGUILayout.PropertyField(tmpLabelProp, new GUIContent("TMP Label (if present)"));
        EditorGUILayout.PropertyField(iconProp, new GUIContent("Icon (Sprite)"));

        // 应用并保存修改
        serializedObject.ApplyModifiedProperties();

        TD_RTS.UI.UIButtonStyle t = (TD_RTS.UI.UIButtonStyle)target;

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply Style"))
        {
            // 在编辑器中立即应用样式，方便预览
            t.ApplyStyle();
            EditorUtility.SetDirty(t);
        }
        if (GUILayout.Button("Save Generated Sprite"))
        {
            // 使用 HUD 设置中的 PPU（像素每单位）作为导入值
            int ppu = EditorPrefs.GetInt("HUD_SpritePpu", 100);
            string path = t.SaveGeneratedSpriteToAsset("Assets/Editor/HUDGenerated", null, ppu);
            if (!string.IsNullOrEmpty(path)) EditorUtility.DisplayDialog("Saved", $"Saved sprite to {path}", "OK");
            else EditorUtility.DisplayDialog("Failed", "Failed to save sprite. Check console.", "OK");
            EditorUtility.SetDirty(t);
        }
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Clear Sprite Cache"))
        {
            // 清空静态缓存，释放编辑器内存
            TD_RTS.UI.UIButtonStyle.ClearSpriteCache();
            EditorUtility.DisplayDialog("Cleared", "Static sprite cache cleared.", "OK");
        }

        // 帮助信息（中文提示）
        EditorGUILayout.HelpBox("如果项目使用 TextMeshPro，请把 TextMeshProUGUI 拖到 TMP Label 字段；Inspector 将优先使用 TMP。", MessageType.Info);
    }
}
#endif

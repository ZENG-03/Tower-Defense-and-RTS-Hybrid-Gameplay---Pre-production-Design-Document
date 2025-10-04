#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// 自定义 Inspector，用于编辑嵌套类型 TD_RTS.Core.AIDebugHUDCanvas.LineChartGraphic
[CustomEditor(typeof(TD_RTS.Core.AIDebugHUDCanvas.LineChartGraphic), true)]
public class LineChartGraphicEditor : Editor
{
    SerializedProperty samplesProp;
    SerializedProperty thicknessProp;
    SerializedProperty lineColorProp;

    void OnEnable()
    {
        samplesProp = serializedObject.FindProperty("samplesPerSegment");
        thicknessProp = serializedObject.FindProperty("lineThickness");
        lineColorProp = serializedObject.FindProperty("lineColor");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("LineChartGraphic (增强预览)", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(lineColorProp, new GUIContent("Line Color"));
        EditorGUILayout.PropertyField(thicknessProp, new GUIContent("Line Thickness"));
        EditorGUILayout.PropertyField(samplesProp, new GUIContent("Samples Per Segment"));
        EditorGUILayout.HelpBox("Samples Per Segment 控制 Catmull-Rom 采样密度：数值越高曲线越平滑，但绘制/导出成本越高。", MessageType.Info);

        if (GUILayout.Button("刷新图表 (SetVerticesDirty)"))
        {
            var t = target as TD_RTS.Core.AIDebugHUDCanvas.LineChartGraphic;
            if (t != null) t.SetVerticesDirty();
        }

        serializedObject.ApplyModifiedProperties();

        // 绘制默认 inspector 的剩余部分（如果有其他可序列化字段）
        DrawDefaultInspector();
    }
}
#endif

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AIStrategyDirector))]
public class AIStrategyDirectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8);
        if (GUILayout.Button("Validate Strategy"))
        {
            var director = target as AIStrategyDirector;
            if (director == null)
            {
                Debug.LogWarning("AIStrategyDirectorEditor: target is null");
                return;
            }
            // 占位符验证逻辑 - 实际验证应检查主管的配置
            Debug.Log($"[AIStrategyDirectorEditor] Placeholder: validated {director.name}");
        }
    }
}

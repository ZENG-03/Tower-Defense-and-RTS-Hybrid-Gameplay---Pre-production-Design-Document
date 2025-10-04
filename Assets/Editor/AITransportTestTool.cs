using UnityEditor;
using UnityEngine;

public class AITransportTestTool : EditorWindow
{
    [MenuItem("Tools/AI/Transport Test Tool")]
    public static void ShowWindow()
    {
        GetWindow<AITransportTestTool>("AI Transport Test");
    }

    private void OnGUI()
    {
        GUILayout.Label("AI Transport Test Tool (Placeholder)", EditorStyles.boldLabel);
        if (GUILayout.Button("Run Simple Transport Smoke Test"))
        {
            Debug.Log("[AITransportTestTool] Running placeholder transport test...");
            // 实际实现会生成测试代理并验证传输行为
        }
    }
}

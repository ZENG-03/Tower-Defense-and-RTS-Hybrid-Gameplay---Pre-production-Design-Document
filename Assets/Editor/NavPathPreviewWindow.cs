// 文件: Assets/Editor/NavPathPreviewWindow.cs
// 说明: Editor 窗口，用于在 Scene 视图中预览 NavMesh 路径并可将 origin/target 发送到 UnifiedAttackSystem 以辅助调试。
// 注意: 该工具仅在 Unity 编辑器中使用，会在 Scene 视图绘制调试线条，不会在构建的运行时中生效。

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.AI;

public class NavPathPreviewWindow : EditorWindow
{
    public Transform origin;
    public Transform target;
    public bool autoUpdate = false;
    public bool showInScene = true;

    private NavMeshPath previewPath;
    private string lastStatus = "No path computed";
    private float lastLength = 0f;

    [MenuItem("Tools/NavMesh/Path Preview Window")]
    public static void ShowWindow()
    {
        var wnd = GetWindow<NavPathPreviewWindow>("Nav Path Preview");
        wnd.minSize = new Vector2(340, 140);
    }

    void OnEnable()
    {
        previewPath = new NavMeshPath();
        SceneView.duringSceneGui += OnSceneGUI;
        EditorApplication.update += EditorUpdate;
        // 注：在编辑器中订阅 SceneView 与 Editor 更新，用于绘制与自动刷新；OnDisable 中须取消订阅以避免内存/回调泄露。
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        EditorApplication.update -= EditorUpdate;
        // 注：注销所有回调，保证编辑器关闭或脚本重新编译时不残留引用。
    }

    void EditorUpdate()
    {
        // 注：定期检查 autoUpdate 标志并在需要时计算路径，避免每帧都执行计算以节省开销。
        if (autoUpdate && origin != null && target != null)
        {
            ComputePath();
            SceneView.RepaintAll();
        }
    }

    void OnGUI()
    {
        GUILayout.Label("NavMesh Path Preview", EditorStyles.boldLabel);

        origin = (Transform)EditorGUILayout.ObjectField("Origin", origin, typeof(Transform), true);
        target = (Transform)EditorGUILayout.ObjectField("Target", target, typeof(Transform), true);
        autoUpdate = EditorGUILayout.Toggle("Auto Update", autoUpdate);
        showInScene = EditorGUILayout.Toggle("Show In Scene", showInScene);

        EditorGUILayout.Space();

        if (GUILayout.Button("Compute Path"))
        {
            ComputePath();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Send to UnifiedAttackSystem"))
            {
                ApplyToUnifiedAttackSystem();
            }
            if (GUILayout.Button("Clear UnifiedAttackSystem"))
            {
                ClearUnifiedAttackSystem();
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Status:", lastStatus);
        EditorGUILayout.LabelField("Length:", lastLength.ToString("F2"));

        if (previewPath != null && previewPath.corners != null && previewPath.corners.Length > 0)
        {
            EditorGUILayout.LabelField("Corners:", previewPath.corners.Length.ToString());
        }
    }

    void ComputePath()
    {
        if (origin == null || target == null)
        {
            lastStatus = "Origin or Target not set";
            lastLength = 0f;
            previewPath = new NavMeshPath();
            return;
        }

        previewPath = new NavMeshPath();
        // 使用 NavMesh.CalculatePath 在编辑器中计算路径（注意：Editor 中调用会同步执行，复杂场景可能卡顿）
        bool calc = NavMesh.CalculatePath(origin.position, target.position, NavMesh.AllAreas, previewPath);
        if (!calc)
        {
            lastStatus = "CalculatePath returned false";
            lastLength = 0f;
            return;
        }
        lastStatus = previewPath.status.ToString();
        if (previewPath.status == NavMeshPathStatus.PathComplete)
        {
            float len = 0f;
            Vector3 prev = origin.position;
            for (int i = 0; i < previewPath.corners.Length; i++)
            {
                // 累计路径长度以便在 UI 中显示，可用于调试路径代价
                len += Vector3.Distance(prev, previewPath.corners[i]);
                prev = previewPath.corners[i];
            }
            lastLength = len;
        }
        else
        {
            // 如果路径不完整，将长度标为正无穷以便区分
            lastLength = float.PositiveInfinity;
        }
    }

    void OnSceneGUI(SceneView sv)
    {
        if (!showInScene) return;
        if (previewPath == null || previewPath.corners == null || previewPath.corners.Length == 0) return;
        Handles.color = Color.yellow;
        Vector3 prev = origin != null ? origin.position : Vector3.zero;
        for (int i = 0; i < previewPath.corners.Length; i++)
        {
            Handles.DrawLine(prev, previewPath.corners[i]);
            // 使用小球显示拐点，便于在 Scene 视图定位关键节点
            Handles.SphereHandleCap(0, previewPath.corners[i], Quaternion.identity, 0.08f, EventType.Repaint);
            prev = previewPath.corners[i];
        }

        // show labels for status and length
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(10, 10, 300, 60));
        GUILayout.Label($"NavMesh status: {lastStatus}");
        GUILayout.Label($"Length: { (float.IsPositiveInfinity(lastLength) ? "N/A" : lastLength.ToString("F2")) }");
        GUILayout.EndArea();
        Handles.EndGUI();
    }

    void ApplyToUnifiedAttackSystem()
    {
        var uas = FindObjectOfType<Game.Combat.UnifiedAttackSystem>();
        if (uas == null)
        {
            Debug.LogWarning("No UnifiedAttackSystem instance found in scene.");
            return;
        }
        // 将调试配置直接写入 UAS，用于在该系统中显示/计算示例路径
        uas.debugShowNavPath = true;
        uas.debugPathOrigin = origin;
        uas.debugPathTarget = target;
        Debug.Log("Applied preview origin/target to UnifiedAttackSystem and enabled debugShowNavPath.");
    }

    void ClearUnifiedAttackSystem()
    {
        var uas = FindObjectOfType<Game.Combat.UnifiedAttackSystem>();
        if (uas == null)
        {
            Debug.LogWarning("No UnifiedAttackSystem instance found in scene.");
            return;
        }
        // 清理 UAS 中的调试字段，恢复默认行为
        uas.debugShowNavPath = false;
        uas.debugPathOrigin = null;
        uas.debugPathTarget = null;
        Debug.Log("Cleared UnifiedAttackSystem debug path fields.");
    }
}
#endif

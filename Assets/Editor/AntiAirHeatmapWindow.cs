// 新增文件: Assets/Editor/AntiAirHeatmapWindow.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using TD_RTS.AI;
using System.Collections.Generic;

public class AntiAirHeatmapWindow : EditorWindow
{
    private int mapWidth = 24; // 默认采样宽度（tiles），稍微扩大一些以便更好观察热力分布
    private int mapHeight = 24; // 默认采样高度
    private Vector2Int origin = Vector2Int.zero;
    private int sampleRadius = 8; // 计算半径（tiles），默认略大以包容防空覆盖
    private float alpha = 0.5f; // 默认透明度
    private bool show = false;
    private List<HeatCell> cells = new List<HeatCell>();

    [MenuItem("Tools/AntiAir Heatmap Window")]
    public static void ShowWindow()
    {
        var w = GetWindow<AntiAirHeatmapWindow>("AntiAir Heatmap");
        w.minSize = new Vector2(300, 200);
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnGUI()
    {
        GUILayout.Label("AntiAir 热力图参数", EditorStyles.boldLabel);
        mapWidth = EditorGUILayout.IntField("采样宽 (tiles)", mapWidth);
        mapHeight = EditorGUILayout.IntField("采样高 (tiles)", mapHeight);
        origin = EditorGUILayout.Vector2IntField("起始格 (tile)", origin);
        sampleRadius = EditorGUILayout.IntField("计算半径 (tiles)", sampleRadius);
        alpha = EditorGUILayout.Slider("透明度", alpha, 0f, 1f);

        if (GUILayout.Button("生成热力图"))
        {
            GenerateHeatmap();
            show = true;
            SceneView.RepaintAll();
        }

        if (GUILayout.Button("清除热力图"))
        {
            cells.Clear();
            show = false;
            SceneView.RepaintAll();
        }

        EditorGUILayout.HelpBox("本工具将在 Scene 视图显示基于场景中 Unit antiAirPower 的热力图。如果场景缺少 MapGrid，会临时创建一个用于采样。", MessageType.Info);
    }

    private void GenerateHeatmap()
    {
        cells.Clear();
        // Use existing MapGrid in scene if any, else temporary
        MapGrid grid = null;
        var mcs = FindObjectOfType<MapCaptureSystem>();
        if (mcs != null && mcs.mapGrid != null) grid = mcs.mapGrid;
        if (grid == null)
        {
            grid = new MapGrid(Mathf.Max(mapWidth + origin.x, mapHeight + origin.y));
        }

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                Vector2Int tile = new Vector2Int(origin.x + x, origin.y + y);
                float risk = AntiAirEvaluator.CalculateAntiAirRisk(grid, tile, sampleRadius, null);
                Vector3 world = new Vector3(tile.x * GetGridCellSize(), 0f, tile.y * GetGridCellSize());
                cells.Add(new HeatCell { tile = tile, worldPos = world, value = risk });
            }
        }
    }

    private float GetGridCellSize()
    {
        try
        {
            if (CombatDetectionSystem.Instance != null && CombatDetectionSystem.Instance.combatConfig != null)
                return CombatDetectionSystem.Instance.combatConfig.gridCellSize;
            if (CombatDetectionSystem.Instance != null)
                return CombatDetectionSystem.Instance.gridCellSize;
        }
        catch { }
        return 1f;
    }

    private void OnSceneGUI(SceneView sv)
    {
        if (!show || cells == null || cells.Count == 0) return;

        Handles.zTest = UnityEngine.Rendering.CompareFunction.LessEqual;

        foreach (var c in cells)
        {
            Color col = Color.Lerp(Color.green, Color.red, c.value);
            col.a = alpha;
            Vector3 p = c.worldPos + Vector3.up * 0.01f;
            float s = GetGridCellSize();
            Vector3[] verts = new Vector3[] { p + new Vector3(-s/2,0,-s/2), p + new Vector3(s/2,0,-s/2), p + new Vector3(s/2,0,s/2), p + new Vector3(-s/2,0,s/2) };
            Handles.DrawSolidRectangleWithOutline(verts, col, new Color(0,0,0,0.1f));
        }
    }

    private class HeatCell
    {
        public Vector2Int tile;
        public Vector3 worldPos;
        public float value;
    }
}
#endif

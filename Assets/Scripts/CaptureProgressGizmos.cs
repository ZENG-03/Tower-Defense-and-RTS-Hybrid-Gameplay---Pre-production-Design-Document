// 新增文件: Assets/Scripts/CaptureProgressGizmos.cs
// 说明: 在 Scene 视图中以 Gizmos 绘制 MapCaptureSystem 的占领进度条，便于设计师实时预览

using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class CaptureProgressGizmos : MonoBehaviour
{
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.5f);
    public Color progressColor = new Color(0f, 0.7f, 1f, 0.8f);
    public float barHeight = 0.2f;
    public float barWidth = 1.0f;

    private MapCaptureSystem captureSystem;
    private MapGrid mapGrid;

    void OnEnable()
    {
        captureSystem = FindObjectOfType<MapCaptureSystem>();
        if (captureSystem != null)
            mapGrid = captureSystem.mapGrid;
    }

    void Update()
    {
        // keep references fresh in editor
        if (captureSystem == null) captureSystem = FindObjectOfType<MapCaptureSystem>();
        if (captureSystem != null && mapGrid == null) mapGrid = captureSystem.mapGrid;
    }

    void OnDrawGizmos()
    {
        if (captureSystem == null) return;

        var positions = captureSystem.GetActiveCapturePositions();
        if (positions == null || positions.Count == 0) return;

        float cellSize = 1f;
        if (mapGrid != null)
        {
            // try to obtain grid cell size from CombatDetectionSystem or config
            var cds = FindObjectOfType<CombatDetectionSystem>();
            if (cds != null)
                cellSize = cds.gridCellSize;
        }

        foreach (var pos in positions)
        {
            float p = captureSystem.GetCaptureProgress(pos);
            if (p < 0f) continue;

            Vector3 world = new Vector3(pos.x * cellSize, 0f, pos.y * cellSize);
            Vector3 barCenter = world + Vector3.up * (barHeight + 0.01f);
            float w = barWidth * 0.9f;
            float h = barHeight * 0.5f;

            // 绘制进度条背景
            Vector3 worldPos = new Vector3(pos.x + 0.5f, 0.1f, pos.y + 0.5f);
            Gizmos.color = backgroundColor;
            Gizmos.DrawCube(barCenter, new Vector3(w, h, 0.05f));

            // progress
            Vector3 progCenter = barCenter + new Vector3((p - 0.5f) * w, 0f, 0f);
            Gizmos.color = progressColor;
            Gizmos.DrawCube(progCenter, new Vector3(w * p, h, 0.06f));

            // label
            #if UNITY_EDITOR
            UnityEditor.Handles.color = Color.white;
            UnityEditor.Handles.Label(world + Vector3.up * (barHeight + 0.15f), string.Format("{0:P0}", p));
            #endif
        }
    }
}


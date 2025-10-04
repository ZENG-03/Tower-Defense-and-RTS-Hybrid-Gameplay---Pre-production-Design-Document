// 新增文件: Assets/Scripts/CaptureUIManager.cs
// 说明: 运行时 UI 面板，显示当前占领进度与正在执行的运输（燃料）信息
// 更新: 添加中文注释、显示燃料数值/百分比，支持取消单个运输按钮，增强空引用保护

using System.Collections.Generic;
using UnityEngine;

public class CaptureUIManager : MonoBehaviour
{
    // 引用（可在编辑器中指定或自动查找）
    public MapCaptureSystem mapCaptureSystem;
    public FleetTransportSystem fleetTransportSystem;

    public bool showUI = true;
    public Vector2 scroll = Vector2.zero;

    // UI 样式（可在运行时修改）
    public GUIStyle boxStyle;
    public GUIStyle labelStyle;

    void Start()
    {
        if (mapCaptureSystem == null) mapCaptureSystem = FindObjectOfType<MapCaptureSystem>();
        if (fleetTransportSystem == null) fleetTransportSystem = FindObjectOfType<FleetTransportSystem>();

        // basic styles
        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.padding = new RectOffset(8,8,8,8);
        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.richText = true;
    }

    void OnGUI()
    {
        if (!showUI) return;

        GUILayout.BeginArea(new Rect(10, 10, 360, Screen.height - 20), boxStyle);
        scroll = GUILayout.BeginScrollView(scroll);

        GUILayout.Label("占领进度", EditorLabelStyle());
        if (mapCaptureSystem != null)
        {
            // 使用新的任务快照 API，避免解析字符串
            List<MapCaptureSystem.CaptureTaskInfo> tasks = null;
            try { tasks = mapCaptureSystem.GetActiveCaptureTasks(); } catch { GUILayout.Label("获取占领任务失败", labelStyle); }

            if (tasks != null && tasks.Count > 0)
            {
                foreach (var t in tasks)
                {
                    DrawCaptureTask(t);
                }
            }
            else
            {
                GUILayout.Label("暂无进行中的占领任务", labelStyle);
            }
        }
        else
        {
            GUILayout.Label("MapCaptureSystem 未找到", labelStyle);
        }

        GUILayout.Space(10);
        GUILayout.Label("空运机群 (Fuel)", EditorLabelStyle());
        if (fleetTransportSystem != null)
        {
            // 遍历时拷贝只读集合，避免运行时被修改导致异常
            var transports = fleetTransportSystem.ActiveTransports;
            if (transports != null && transports.Count > 0)
            {
                // 使用索引遍历以支持在回调中移除
                for (int i = 0; i < transports.Count; i++)
                {
                    var t = transports[i];
                    if (t == null) continue;
                    DrawTransportEntry(t);
                }
            }
            else
            {
                GUILayout.Label("无在飞运输", labelStyle);
            }
        }
        else
        {
            GUILayout.Label("FleetTransportSystem 未找到", labelStyle);
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private GUIStyle EditorLabelStyle()
    {
        var s = new GUIStyle(GUI.skin.label);
        s.fontStyle = FontStyle.Bold;
        return s;
    }

    private void DrawProgressBar(string title, float value)
    {
        GUILayout.Label(title, labelStyle);
        Rect rect = GUILayoutUtility.GetRect(320, 18);
        EditorDrawRect(new Rect(rect.x, rect.y, rect.width, rect.height), Color.black * 0.6f);
        EditorDrawRect(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(value), rect.height - 2), Color.Lerp(Color.red, Color.green, value));
        GUILayout.Space(6);
    }

    // 使用 MapCaptureSystem 的任务信息绘制占领任务条目
    private void DrawCaptureTask(MapCaptureSystem.CaptureTaskInfo task)
    {
        GUILayout.BeginHorizontal();
        try
        {
            string title = string.Format("点 ({0},{1}) - Owner: {2}", task.position.x, task.position.y, string.IsNullOrEmpty(task.owner) ? "Neutral" : task.owner);
            GUILayout.Label(title, labelStyle);
            // 显示剩余时间（秒）并提供取消按钮
            GUILayout.Label(string.Format("剩余: {0:F1}s", task.remainingTime), labelStyle);
            if (GUILayout.Button("取消占领", GUILayout.Width(80)))
            {
                try { mapCaptureSystem.CancelCapture(task.position); } catch (System.Exception e) { Debug.LogWarning("取消占领失败: " + e.Message); }
            }
        }
        catch (System.Exception e)
        {
            GUILayout.Label("显示占领任务失败: " + e.Message, labelStyle);
        }
        finally
        {
            GUILayout.EndHorizontal();
        }

        float pct = 0f;
        try { pct = task.totalTime <= 0 ? 0f : (1f - (task.remainingTime / task.totalTime)); } catch { pct = 0f; }
        Rect rect = GUILayoutUtility.GetRect(320, 12);
        EditorDrawRect(new Rect(rect.x, rect.y, rect.width, rect.height), Color.black * 0.6f);
        EditorDrawRect(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(pct), rect.height - 2), Color.Lerp(Color.red, Color.green, pct));
        GUILayout.Space(6);
    }

    // 为每个 transport 绘制条目：标题、燃料数值/百分比、进度条、取消按钮
    private void DrawTransportEntry(Unit t)
    {
        GUILayout.BeginHorizontal();
        try
        {
            float fuelPct = t.maxFuel <= 0 ? 0f : (t.fuel / t.maxFuel);
            string title = string.Format("{0} ({1})  Fuel: {2}/{3} ({4:P0})", t.unitId, t.teamId, Mathf.RoundToInt(t.fuel), Mathf.RoundToInt(t.maxFuel), fuelPct);
            GUILayout.Label(title, labelStyle);

            // 取消按钮（允许玩家在 UI 中取消单个运输）
            if (GUILayout.Button("取消", GUILayout.Width(60)))
            {
                if (fleetTransportSystem != null)
                {
                    // 调用 FleetTransportSystem 的取消方法
                    fleetTransportSystem.CancelTransport(t);
                }
            }
        }
        catch (System.Exception e)
        {
            GUILayout.Label("运输信息不可用: " + e.Message, labelStyle);
        }
        finally
        {
            GUILayout.EndHorizontal();
        }

        // 绘制燃料进度条
        float pct = 0f;
        try { pct = t.maxFuel <= 0 ? 0f : (t.fuel / t.maxFuel); } catch { pct = 0f; }
        Rect rect = GUILayoutUtility.GetRect(320, 12);
        EditorDrawRect(new Rect(rect.x, rect.y, rect.width, rect.height), Color.black * 0.6f);
        EditorDrawRect(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(pct), rect.height - 2), Color.Lerp(Color.red, Color.green, pct));
        GUILayout.Space(8);
    }

    private void EditorDrawRect(Rect rect, Color col)
    {
        Color prev = GUI.color;
        GUI.color = col;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = prev;
    }
}

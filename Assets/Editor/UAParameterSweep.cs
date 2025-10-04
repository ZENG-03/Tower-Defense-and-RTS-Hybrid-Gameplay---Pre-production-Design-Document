// 文件: Assets/Editor/UAParameterSweep.cs
// 说明: Editor 窗口工具，用于批量运行参数组合的性能采集（通过进入 Play 模式并读取 UASTelemetry 输出）。
// 用法: 在 Unity Editor 菜单 Tools/UA/Parameter Sweep 打开窗口。仅在编辑器环境中使用。
// 注意: 该脚本会在编辑器中进入/退出 Play 模式；请在保存场景并理解重载程序集（assembly reload）行为后运行。

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;

// Editor window to run parameter sweeps by entering Play Mode, waiting for UASTelemetry output file, and collecting results to CSV
public class UAParameterSweep : EditorWindow
{
    [MenuItem("Tools/UA/Parameter Sweep")]
    public static void ShowWindow() => GetWindow<UAParameterSweep>("UA Parameter Sweep");

    // Sweep configuration
    // outputDir: 存放每次运行生成的 telemetry 文件与汇总 CSV 的目录
    public string outputDir = "Logs/uas_sweep";
    // telemetrySamples: 每次运行期望收集的样本数量，程序会等待文件中至少有这么多行数据再结束该次运行
    public int telemetrySamples = 10;
    // telemetryInterval: UASTelemetry 的采样间隔（秒），仅用于在运行前设置 telemetry 组件
    public float telemetryInterval = 1f; // seconds

    // parameter lists (editable)
    // 以逗号分隔的参数列表，StartSweep 会将这些列表笛卡尔积组合成测试用例
    public string navCandidateCheckLimits = "4,6,8";
    public string pathChecksPerFrames = "1,3,6";
    public string gridSizes = "1.0,2.0,4.0";
    public string ttls = "0.5,1.0";

    // internal
    // combos: 存放解析后的参数组合列表 (navCandidate, pathChecks, gridSize, ttl)
    private List<(int navCandidate, int pathChecks, float gridSize, float ttl)> combos;
    private int comboIndex = 0; // 当前运行的组合索引
    private bool isRunning = false; // 是否正在进行 sweep
    private string currentOutputFile = ""; // 当前运行中 telemetry 输出文件路径
    private List<string> csvLines = new List<string>(); // 汇总的 CSV 行
    private string summaryCsvPath = ""; // 最终汇总 CSV 路径

    void OnGUI()
    {
        GUILayout.Label("UA Parameter Sweep", EditorStyles.boldLabel);
        outputDir = EditorGUILayout.TextField("Output Directory", outputDir);
        telemetrySamples = EditorGUILayout.IntField("Telemetry samples per run", telemetrySamples);
        telemetryInterval = EditorGUILayout.FloatField("Telemetry sample interval", telemetryInterval);

        EditorGUILayout.Space();
        GUILayout.Label("Parameter lists (comma-separated)");
        navCandidateCheckLimits = EditorGUILayout.TextField("navCandidateCheckLimits", navCandidateCheckLimits);
        pathChecksPerFrames = EditorGUILayout.TextField("pathChecksPerFrames", pathChecksPerFrames);
        gridSizes = EditorGUILayout.TextField("gridSizes", gridSizes);
        ttls = EditorGUILayout.TextField("pathCacheTTLs", ttls);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Sweep will iterate all combinations, start Play mode for each run, wait for telemetry output file to contain the requested samples, then stop and record averages.", MessageType.Info);

        GUI.enabled = !isRunning;
        if (GUILayout.Button("Start Sweep"))
        {
            StartSweep();
        }
        GUI.enabled = isRunning;
        if (GUILayout.Button("Abort Sweep"))
        {
            AbortSweep();
        }
        GUI.enabled = true;

        if (isRunning)
        {
            GUILayout.Label($"Running combo {comboIndex+1}/{(combos!=null?combos.Count:0)}");
            GUILayout.Label($"Current output file: {currentOutputFile}");
        }
    }

    void StartSweep()
    {
        if (isRunning) return;
        // parse lists -> 将用户在窗口输入的逗号分隔字符串解析为数值列表
        var navs = ParseInts(navCandidateCheckLimits);
        var paths = ParseInts(pathChecksPerFrames);
        var grids = ParseFloats(gridSizes);
        var ttlList = ParseFloats(ttls);

        // 生成笛卡尔积组合
        combos = new List<(int,int,float,float)>();
        foreach (var n in navs)
            foreach (var p in paths)
                foreach (var g in grids)
                    foreach (var t in ttlList)
                        combos.Add((n,p,g,t));

        // 校验：至少要有一个组合
        if (combos.Count == 0)
        {
            EditorUtility.DisplayDialog("UA Sweep","No parameter combinations parsed. Please enter lists.","OK");
            return;
        }

        // 确保输出目录存在
        if (!Directory.Exists(outputDir)) Directory.CreateDirectory(outputDir);
        summaryCsvPath = Path.Combine(outputDir, "summary.csv");

        // 初始化 CSV 头（字段顺序必须与 ParseTelemetryLines 的返回值对应）
        csvLines.Clear();
        csvLines.Add("navCandidateCheckLimit,pathChecksPerFrame,pathCacheGridSize,pathCacheTTL,avgNavCalcMs,avgAcquireMs,avgNavChecks,pathCacheCount");

        comboIndex = 0;
        isRunning = true;
        // 订阅 Editor 的 update 回调，在主循环检查 PlayMode/文件
        EditorApplication.update += SweepUpdate;
        // 启动第一组运行
        StartNextRun();
    }

    void AbortSweep()
    {
        // 取消运行并移除回调
        isRunning = false;
        EditorApplication.update -= SweepUpdate;
        EditorUtility.DisplayDialog("UA Sweep","Sweep aborted.","OK");
    }

    void StartNextRun()
    {
        // 检查是否已完成所有组合
        if (comboIndex >= combos.Count)
        {
            FinishSweep();
            return;
        }

        var combo = combos[comboIndex];
        // configure scene UnifiedAttackSystem and UASTelemetry in edit mode before entering Play
        // 这里修改场景中 UnifiedAttackSystem 的参数，以便在 Play 模式下运行时使用新的测试设置
        var uas = FindObjectOfType<Game.Combat.UnifiedAttackSystem>();
        if (uas == null)
        {
            EditorUtility.DisplayDialog("UA Sweep","No UnifiedAttackSystem found in scene. Please add one to the scene.","OK");
            AbortSweep();
            return;
        }
        // 直接写入字段以避免复杂的 API 调用，测试场景需包含该组件
        uas.navCandidateCheckLimit = combo.navCandidate;
        uas.pathChecksPerFrame = combo.pathChecks;
        uas.pathCacheGridSize = combo.gridSize;
        uas.pathCacheTTL = combo.ttl;

        // 找到或创建 UASTelemetry 组件并设置输出配置
        var telemetry = FindObjectOfType<UASTelemetry>();
        if (telemetry == null)
        {
            // create a GameObject and add telemetry
            var go = new GameObject("UASTelemetryTemp");
            telemetry = go.AddComponent<UASTelemetry>();
        }
        // 将采样间隔与样本数写入 telemetry 组件，保证 Play 时以该配置运行
        telemetry.intervalSeconds = telemetryInterval;
        telemetry.sampleCount = telemetrySamples;

        // 输出文件名包含参数以便后续追溯
        currentOutputFile = Path.Combine(outputDir, string.Format("uas_run_{0}_{1}_{2}_{3}.jsonl", combo.navCandidate, combo.pathChecks, combo.gridSize.ToString("F1"), combo.ttl.ToString("F1")));
        telemetry.outputFilePath = currentOutputFile;

        // 保存场景以确保编辑器对组件字段的修改能在进入 Play 模式时生效
        // 注意：EditorSceneManager.SaveOpenScenes 会触发场景保存相关事件，请确保在非重要编辑状态下运行
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveOpenScenes();

        // 进入 Play 模式（异步），Unity 会重载程序集并执行 Play 时的逻辑
        EditorApplication.isPlaying = true;
    }

    void SweepUpdate()
    {
        if (!isRunning) return;
        // If we are in Play mode, wait for telemetry file to appear and have enough lines
        if (EditorApplication.isPlaying)
        {
            // still in play mode, check file
            if (!string.IsNullOrEmpty(currentOutputFile) && File.Exists(currentOutputFile))
            {
                try
                {
                    var lines = File.ReadAllLines(currentOutputFile);
                    // 当文件行数达到指定 samples 时表示 telemetry 已采集到足够多的数据
                    if (lines.Length >= telemetrySamples)
                    {
                        // parse and compute averages
                        var metrics = ParseTelemetryLines(lines);
                        // append CSV line，根据 ParseTelemetryLines 返回的顺序格式化输出
                        var combo = combos[comboIndex];
                        var csv = string.Join(",", new string[] {
                            combo.navCandidate.ToString(), combo.pathChecks.ToString(), combo.gridSize.ToString("F2"), combo.ttl.ToString("F2"),
                            metrics.avgNavCalcMs.ToString("F3"), metrics.avgAcquireMs.ToString("F3"), metrics.avgNavChecks.ToString("F3"), metrics.avgCacheCount.ToString()
                        });
                        csvLines.Add(csv);

                        // stop Play mode (this will reload assemblies, but file persists)
                        // 这里结束 Play 模式以回到编辑器中继续下一个组合运行
                        EditorApplication.isPlaying = false;
                    }
                }
                catch (Exception ex)
                {
                    // 读取文件或解析可能失败，记录警告并允许重试
                    Debug.LogWarning("UA Sweep: reading telemetry file failed: " + ex.Message);
                }
            }
        }
        else
        {
            // not in play mode - that means previous run finished; advance to next run
            if (EditorApplication.isPlayingOrWillChangePlayMode) return; // avoid race
            // increment and start next
            comboIndex++;
            if (comboIndex < combos.Count)
            {
                StartNextRun();
            }
            else
            {
                FinishSweep();
            }
        }
    }

    void FinishSweep()
    {
        isRunning = false;
        EditorApplication.update -= SweepUpdate;
        // write CSV summary
        try
        {
            File.WriteAllLines(summaryCsvPath, csvLines);
            EditorUtility.DisplayDialog("UA Sweep","Finished. Summary written to: " + summaryCsvPath,"OK");
            Debug.Log("UA Sweep summary at: " + summaryCsvPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("UA Sweep: failed to write summary: " + ex.Message);
        }
    }

    // 将 telemetry 的多行 JSONL 解析并计算平均值，返回顺序为 (avgNavCalcMs, avgAcquireMs, avgNavChecks, avgCacheCount)
    (float avgNavCalcMs, float avgAcquireMs, float avgNavChecks, int avgCacheCount) ParseTelemetryLines(string[] lines)
    {
        float sumNav = 0f, sumAcquire = 0f, sumChecks = 0f; int sumCache = 0; int count = 0;
        foreach (var l in lines)
        {
            try
            {
                var obj = JsonUtility.FromJson<TelemetryEntry>(l);
                sumNav += obj.navCalcMsLastFrame;
                sumAcquire += obj.acquireTargetMsLastFrame;
                sumChecks += obj.navPathChecksLastFrame;
                sumCache += obj.pathCacheCount;
                count++;
            }
            catch { }
        }
        // 避免除以 0（当所有行都解析失败时），用 1 作为分母保证返回 0 而不是抛异常
        if (count == 0) count = 1; // avoid div by zero
        return (sumNav / count, sumAcquire / count, sumChecks / count, (int)Math.Round((double)sumCache / count));
    }

    // 将逗号分隔的字符串解析为正整数列表，忽略非正值
    List<int> ParseInts(string text)
    {
        return text.Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries).Select(s => { int v=0; int.TryParse(s.Trim(), out v); return v; }).Where(x=>x>0).ToList();
    }
    // 将逗号分隔的字符串解析为正浮点数列表，忽略非正值
    List<float> ParseFloats(string text)
    {
        return text.Split(new[]{','}, StringSplitOptions.RemoveEmptyEntries).Select(s => { float v=0f; float.TryParse(s.Trim(), out v); return v; }).Where(x=>x>0f).ToList();
    }

    [Serializable]
    private class TelemetryEntry
    {
        public string time; // 时间戳字符串（由 telemetry 输出）
        public int navPathChecksLastFrame; // nav path checks count
        public float navCalcMsLastFrame; // 导航计算耗时（ms）
        public float acquireTargetMsLastFrame; // 目标获取耗时（ms）
        public int pathCacheCount; // 路径缓存大小
    }
}
#endif

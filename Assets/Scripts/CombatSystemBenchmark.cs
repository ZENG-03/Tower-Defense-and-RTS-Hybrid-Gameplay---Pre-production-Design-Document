using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// 战斗系统性能基准测试工具
/// </summary>
public class CombatSystemBenchmark : MonoBehaviour
{
    [Header("测试配置")]
    public int testUnitCount = 100;           // 测试单位数量
    public float testDuration = 30f;          // 测试持续时间（秒）
    public bool autoStartTest = false;        // 自动开始测试
    public GameObject unitPrefab;             // 单位预制体
    public Vector2 spawnArea = new Vector2(50f, 50f); // 生成区域

    [Header("性能阈值")]
    public float targetFPS = 60f;             // 目标帧率
    public float maxAcceptableGC = 50f;       // 最大可接受GC（MB）
    public float maxDetectionTime = 0.005f;   // 最大检测时间（秒）

    [Header("测试结果")]
    public bool testRunning = false;
    public float currentFPS = 0f;
    public float averageFPS = 0f;
    public float minFPS = float.MaxValue;
    public float totalGCMemory = 0f;
    public float averageDetectionTime = 0f;
    public int totalDetections = 0;

    private List<GameObject> spawnedUnits = new List<GameObject>();
    private float testStartTime;
    private float fpsSum = 0f;
    private int fpsCount = 0;
    private float lastGCCheck = 0f;
    private StringBuilder logBuilder = new StringBuilder();

    void Start()
    {
        if (autoStartTest)
        {
            StartCoroutine(RunBenchmarkTest());
        }
    }

    void Update()
    {
        if (testRunning)
        {
            UpdatePerformanceMetrics();
        }
    }

    [ContextMenu("Start Benchmark Test")]
    public void StartBenchmarkTest()
    {
        if (!testRunning)
        {
            StartCoroutine(RunBenchmarkTest());
        }
    }

    [ContextMenu("Stop Test")]
    public void StopTest()
    {
        if (testRunning)
        {
            StopCoroutine(RunBenchmarkTest());
            FinalizeBenchmark();
        }
    }

    private IEnumerator RunBenchmarkTest()
    {
        Debug.Log($"Starting benchmark test with {testUnitCount} units for {testDuration} seconds...");

        testRunning = true;
        testStartTime = Time.time;
        ResetMetrics();

        // 生成测试单位
        yield return StartCoroutine(SpawnTestUnits());

        // 等待系统稳定
        yield return new WaitForSeconds(2f);

        // 开始性能监控
        float endTime = Time.time + testDuration;
        while (Time.time < endTime)
        {
            yield return new WaitForSeconds(0.1f); // 每0.1秒更新一次
        }

        // 完成测试
        FinalizeBenchmark();
    }

    private IEnumerator SpawnTestUnits()
    {
        Debug.Log($"Spawning {testUnitCount} test units...");

        for (int i = 0; i < testUnitCount; i++)
        {
            Vector3 spawnPos = new Vector3(
                Random.Range(-spawnArea.x * 0.5f, spawnArea.x * 0.5f),
                0f,
                Random.Range(-spawnArea.y * 0.5f, spawnArea.y * 0.5f)
            );

            GameObject unit = CreateTestUnit(spawnPos, i);
            spawnedUnits.Add(unit);

            // 每10个单位后等一帧，避免卡顿
            if (i % 10 == 0)
            {
                yield return null;
            }
        }

        Debug.Log($"Successfully spawned {spawnedUnits.Count} units.");
    }

    private GameObject CreateTestUnit(Vector3 position, int index)
    {
        GameObject unit;

        if (unitPrefab != null)
        {
            unit = Instantiate(unitPrefab, position, Quaternion.identity);
        }
        else
        {
            // 创建默认测试单位
            unit = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            unit.transform.position = position;
            unit.name = $"TestUnit_{index}";
        }

        // 确保有必要的组件
        var unitComponent = unit.GetComponent<Unit>();
        if (unitComponent == null)
        {
            unitComponent = unit.AddComponent<Unit>();
            unitComponent.unitId = $"test_unit_{index}";
            unitComponent.teamId = index % 2 == 0 ? "Team1" : "Team2"; // 分成两队
            unitComponent.attackRange = Random.Range(2f, 5f);
            unitComponent.autoAttack = true;
        }

        var healthComponent = unit.GetComponent<HealthComponent>();
        if (healthComponent == null)
        {
            healthComponent = unit.AddComponent<HealthComponent>();
            healthComponent.maxHealth = Random.Range(80f, 120f);
        }

        // 添加随机移动
        unit.AddComponent<RandomMovement>();

        return unit;
    }

    private void UpdatePerformanceMetrics()
    {
        // 更新FPS
        currentFPS = 1.0f / Time.unscaledDeltaTime;
        fpsSum += currentFPS;
        fpsCount++;
        averageFPS = fpsSum / fpsCount;

        if (currentFPS < minFPS)
        {
            minFPS = currentFPS;
        }

        // 更新GC内存（每秒检查一次）
        if (Time.time - lastGCCheck >= 1f)
        {
            totalGCMemory = System.GC.GetTotalMemory(false) / (1024f * 1024f); // 转换为MB
            lastGCCheck = Time.time;
        }

        // 更新检测系统性能
        if (CombatDetectionSystem.Instance != null)
        {
            averageDetectionTime = CombatDetectionSystem.Instance.averageDetectionTime;
            totalDetections = CombatDetectionSystem.Instance.detectionThisFrame;
        }
    }

    private void ResetMetrics()
    {
        currentFPS = 0f;
        averageFPS = 0f;
        minFPS = float.MaxValue;
        totalGCMemory = 0f;
        averageDetectionTime = 0f;
        totalDetections = 0;
        fpsSum = 0f;
        fpsCount = 0;
        lastGCCheck = Time.time;
        logBuilder.Clear();
    }

    private void FinalizeBenchmark()
    {
        testRunning = false;
        float testDurationActual = Time.time - testStartTime;

        // 生成测试报告
        GeneratePerformanceReport(testDurationActual);

        // 清理测试单位
        CleanupTestUnits();

        Debug.Log("Benchmark test completed. Check the performance report.");
    }

    private void GeneratePerformanceReport(float actualDuration)
    {
        logBuilder.AppendLine("=== COMBAT SYSTEM PERFORMANCE REPORT ===");
        logBuilder.AppendLine($"Test Duration: {actualDuration:F2} seconds");
        logBuilder.AppendLine($"Unit Count: {testUnitCount}");
        logBuilder.AppendLine();

        // FPS分析
        logBuilder.AppendLine("=== FRAME RATE ANALYSIS ===");
        logBuilder.AppendLine($"Average FPS: {averageFPS:F2}");
        logBuilder.AppendLine($"Minimum FPS: {minFPS:F2}");
        logBuilder.AppendLine($"Current FPS: {currentFPS:F2}");
        logBuilder.AppendLine($"Target FPS: {targetFPS:F2}");

        bool fpsPass = averageFPS >= targetFPS * 0.9f; // 允许10%的误差
        logBuilder.AppendLine($"FPS Test: {(fpsPass ? "PASS" : "FAIL")}");
        logBuilder.AppendLine();

        // 内存分析
        logBuilder.AppendLine("=== MEMORY ANALYSIS ===");
        logBuilder.AppendLine($"Total GC Memory: {totalGCMemory:F2} MB");
        logBuilder.AppendLine($"Max Acceptable GC: {maxAcceptableGC:F2} MB");

        bool memoryPass = totalGCMemory <= maxAcceptableGC;
        logBuilder.AppendLine($"Memory Test: {(memoryPass ? "PASS" : "FAIL")}");
        logBuilder.AppendLine();

        // 检测系统分析
        logBuilder.AppendLine("=== DETECTION SYSTEM ANALYSIS ===");
        logBuilder.AppendLine($"Average Detection Time: {averageDetectionTime:F6} seconds");
        logBuilder.AppendLine($"Max Acceptable Time: {maxDetectionTime:F6} seconds");
        logBuilder.AppendLine($"Detections This Frame: {totalDetections}");

        bool detectionPass = averageDetectionTime <= maxDetectionTime;
        logBuilder.AppendLine($"Detection Test: {(detectionPass ? "PASS" : "FAIL")}");
        logBuilder.AppendLine();

        // 整体评估
        bool overallPass = fpsPass && memoryPass && detectionPass;
        logBuilder.AppendLine("=== OVERALL ASSESSMENT ===");
        logBuilder.AppendLine($"Overall Result: {(overallPass ? "PASS" : "FAIL")}");

        if (!overallPass)
        {
            logBuilder.AppendLine();
            logBuilder.AppendLine("=== RECOMMENDATIONS ===");

            if (!fpsPass)
            {
                logBuilder.AppendLine("- Consider reducing maxDetectionPerFrame");
                logBuilder.AppendLine("- Increase detectionUpdateInterval");
                logBuilder.AppendLine("- Enable smart caching if disabled");
            }

            if (!memoryPass)
            {
                logBuilder.AppendLine("- Check for memory leaks in unit creation/destruction");
                logBuilder.AppendLine("- Increase object pool sizes");
                logBuilder.AppendLine("- Consider using OverlapSphereNonAlloc more extensively");
            }

            if (!detectionPass)
            {
                logBuilder.AppendLine("- Reduce detection accuracy for distant units");
                logBuilder.AppendLine("- Implement spatial partitioning");
                logBuilder.AppendLine("- Use fewer rays for line-of-sight checks");
            }
        }

        string report = logBuilder.ToString();
        Debug.Log(report);

        // 保存报告到文件
        SaveReportToFile(report);
    }

    private void SaveReportToFile(string report)
    {
        string fileName = $"combat_benchmark_report_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt";
        string filePath = System.IO.Path.Combine(Application.persistentDataPath, fileName);

        try
        {
            System.IO.File.WriteAllText(filePath, report);
            Debug.Log($"Performance report saved to: {filePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save report: {e.Message}");
        }
    }

    private void CleanupTestUnits()
    {
        foreach (var unit in spawnedUnits)
        {
            if (unit != null)
            {
                DestroyImmediate(unit);
            }
        }
        spawnedUnits.Clear();

        // 强制垃圾回收
        System.GC.Collect();
    }

    void OnGUI()
    {
        if (!testRunning) return;

        // 在屏幕上显示实时性能信息
        GUI.Box(new Rect(10, 10, 300, 150), "Performance Monitor");

        GUI.Label(new Rect(20, 30, 280, 20), $"FPS: {currentFPS:F1} (Avg: {averageFPS:F1})");
        GUI.Label(new Rect(20, 50, 280, 20), $"Min FPS: {minFPS:F1}");
        GUI.Label(new Rect(20, 70, 280, 20), $"GC Memory: {totalGCMemory:F1} MB");
        GUI.Label(new Rect(20, 90, 280, 20), $"Detection Time: {averageDetectionTime:F4}s");
        GUI.Label(new Rect(20, 110, 280, 20), $"Units: {spawnedUnits.Count}");
        GUI.Label(new Rect(20, 130, 280, 20), $"Time: {(Time.time - testStartTime):F1}s / {testDuration:F1}s");
    }

    void OnDrawGizmosSelected()
    {
        // 绘制生成区域
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(spawnArea.x, 1f, spawnArea.y));
    }
}

/// <summary>
/// 简单的随机移动组件，用于性能测试
/// </summary>
public class RandomMovement : MonoBehaviour
{
    private Vector3 targetPosition;
    private float moveSpeed = 2f;
    private float changeTargetTime = 5f;
    private float lastTargetChange = 0f;

    void Start()
    {
        SetRandomTarget();
    }

    void Update()
    {
        // 移动到目标位置
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

        // 定期更换目标
        if (Time.time - lastTargetChange > changeTargetTime)
        {
            SetRandomTarget();
        }
    }

    private void SetRandomTarget()
    {
        targetPosition = transform.position + new Vector3(
            Random.Range(-10f, 10f),
            0f,
            Random.Range(-10f, 10f)
        );

        lastTargetChange = Time.time;
        changeTargetTime = Random.Range(3f, 8f);
    }
}

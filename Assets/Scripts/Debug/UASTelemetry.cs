using UnityEngine;
using System.Collections;
using System.IO;

public class UASTelemetry : MonoBehaviour
{
    public Game.Combat.UnifiedAttackSystem uas;
    public float intervalSeconds = 1f;
    public int sampleCount = 10;

    // 可选的输出文件，用于机器可读的度量（每次采样写入一行 JSON）
    public string outputFilePath = "";

    void Start()
    {
        if (uas == null)
        {
            uas = FindObjectOfType<Game.Combat.UnifiedAttackSystem>();
        }
        if (uas == null)
        {
            Debug.LogWarning("UASTelemetry: No UnifiedAttackSystem found in scene.");
            enabled = false;
            return;
        }

        // 如果提供了输出文件路径，则尝试清空文件
        if (!string.IsNullOrEmpty(outputFilePath))
        {
            try
            {
                var dir = Path.GetDirectoryName(outputFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(outputFilePath, "");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("UASTelemetry: unable to clear output file: " + ex.Message);
            }
        }

        StartCoroutine(LogLoop());
    }

    IEnumerator LogLoop()
    {
        int i = 0;
        while (i < sampleCount)
        {
            LogOnce();
            i++;
            yield return new WaitForSeconds(intervalSeconds);
        }
    }

    void LogOnce()
    {
        if (uas == null) return;
        string line = $"[UASTelemetry] frameMetrics: navPathChecksLastFrame={uas.navPathCalculationsLastFrame}, navCalcMsLastFrame={uas.navCalcTimeMsLastFrame:F2}ms, acquireTargetMsLastFrame={uas.acquireTargetTimeMsLastFrame:F2}ms, pathCacheCount={GetCacheCount()}";
        Debug.Log(line);

        if (!string.IsNullOrEmpty(outputFilePath))
        {
            try
            {
                var obj = new
                {
                    time = System.DateTime.UtcNow.ToString("o"),
                    navPathChecksLastFrame = uas.navPathCalculationsLastFrame,
                    navCalcMsLastFrame = uas.navCalcTimeMsLastFrame,
                    acquireTargetMsLastFrame = uas.acquireTargetTimeMsLastFrame,
                    pathCacheCount = GetCacheCount()
                };
                string json = JsonUtility.ToJson(obj);
                File.AppendAllText(outputFilePath, json + System.Environment.NewLine);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("UASTelemetry: failed to write to output file: " + ex.Message);
            }
        }
    }

    int GetCacheCount()
    {
        // 通过反射尝试访问私有字段 pathCache；若不可访问则返回 -1 作为回退
        var type = typeof(Game.Combat.UnifiedAttackSystem);
        var fi = type.GetField("pathCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (fi != null)
        {
            var val = fi.GetValue(uas) as System.Collections.IDictionary;
            if (val != null) return val.Count;
        }
        return -1;
    }
}

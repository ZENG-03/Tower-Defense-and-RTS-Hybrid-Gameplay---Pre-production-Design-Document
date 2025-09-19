// BuildTool.cs
// Unity Editor 脚本示例：一键构建 Android (AAB)、Windows，以及 Addressables 构建触发。
// 放入 Assets/Editor/ 或 BuildScripts/ 下并在 Unity Editor 中运行。

using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets; // Addressables API
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildTool
{
    // 可配置项
    private static string outputRoot = "Builds";

    [MenuItem("Build/Build All (Android AAB + Windows)")]
    public static void BuildAll()
    {
        // 增量版本号（可根据 CI 环境变量覆盖）
        var version = Environment.GetEnvironmentVariable("BUILD_VERSION") ?? PlayerSettings.bundleVersion;
        var buildNumber = Environment.GetEnvironmentVariable("BUILD_NUMBER");
        if (!string.IsNullOrEmpty(buildNumber))
        {
            PlayerSettings.Android.bundleVersionCode = int.Parse(buildNumber);
            PlayerSettings.iOS.buildNumber = buildNumber;
        }
        PlayerSettings.bundleVersion = version;

        // 先构建 Addressables
        BuildAddressables();

        // 构建 Android AAB
        BuildAndroidAAB(version);

        // 构建 Windows
        BuildWindows(version);

        Debug.Log("BuildTool: All builds finished.");
    }

    public static void BuildAddressables()
    {
        Debug.Log("BuildTool: Starting Addressables Build...");
        AddressableAssetSettings.BuildPlayerContent();
        Debug.Log("BuildTool: Addressables Build completed.");
    }

    public static void BuildAndroidAAB(string version)
    {
        Debug.Log("BuildTool: Building Android AAB...");

        // 输出目录
        var targetDir = Path.Combine(outputRoot, "Android");
        Directory.CreateDirectory(targetDir);

        // 构建选项
        var buildOptions = BuildOptions.None;

        // 构建场景
        var scenes = GetEnabledScenes();

        // 文件名
        var outputPath = Path.Combine(targetDir, $"Game_{version}.aab");

        // 设置 Android 专用设置（如 keystore 可通过 CI 环境变量配置）
        // PlayerSettings.Android.keystoreName = ...;

        var report = BuildPipeline.BuildPlayer(scenes, outputPath, BuildTarget.Android, buildOptions);
        LogReport(report);
    }

    public static void BuildWindows(string version)
    {
        Debug.Log("BuildTool: Building Windows exe...");
        var targetDir = Path.Combine(outputRoot, "Windows");
        Directory.CreateDirectory(targetDir);
        var scenes = GetEnabledScenes();
        var outputPath = Path.Combine(targetDir, $"Game_{version}.exe");
        var report = BuildPipeline.BuildPlayer(scenes, outputPath, BuildTarget.StandaloneWindows64, BuildOptions.None);
        LogReport(report);
    }

    public static void BuildAndroid()
    {
        // CI 无法传递参数给 -executeMethod，因此读取 PlayerSettings.bundleVersion 来决定版本号
        var version = PlayerSettings.bundleVersion;
        BuildAndroidAAB(version);
    }

    public static void BuildWindows()
    {
        var version = PlayerSettings.bundleVersion;
        BuildWindows(version);
    }

    private static string[] GetEnabledScenes()
    {
        var scenes = EditorBuildSettings.scenes;
        var list = new System.Collections.Generic.List<string>();
        foreach (var s in scenes)
        {
            if (s.enabled) list.Add(s.path);
        }
        return list.ToArray();
    }

    private static void LogReport(BuildReport report)
    {
        if (report == null)
        {
            Debug.LogError("BuildTool: BuildReport is null");
            return;
        }
        var summary = report.summary;
        Debug.Log($"BuildTool: Result = {summary.result}, OutputPath = {summary.outputPath}, TotalSize = {summary.totalSize}");
        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("BuildTool: Build failed. See Editor log.");
        }
    }
}

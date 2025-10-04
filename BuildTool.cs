// 文件: BuildTool.cs
// 说明: Unity Editor 构建脚本，用于在编辑器中执行一键构建（Android AAB、Windows 可执行等）并触发 Addressables 构建。
// 注意: 仅在 Editor 环境中使用；CI 环境可通过环境变量（BUILD_VERSION / BUILD_NUMBER）控制版本号与构建号。

using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets; // 说明: Addressables（资源定位与远程化构建系统）
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildTool
{
    // 可配置项
    private static string outputRoot = "Builds";

    [MenuItem("构建/全部 (Android AAB + Windows)")]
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

        Debug.Log("BuildTool：所有构建完成。");
    }

    public static void BuildAddressables()
    {
        Debug.Log("BuildTool：开始构建 Addressables...");
        AddressableAssetSettings.BuildPlayerContent();
        Debug.Log("BuildTool：Addressables 构建完成。");
    }

    public static void BuildAndroidAAB(string version)
    {
        Debug.Log("BuildTool：构建 Android AAB...");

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
        // 示例：PlayerSettings.Android.keystoreName = ...; // 在 CI 中可从环境变量或密钥库路径注入

        var report = BuildPipeline.BuildPlayer(scenes, outputPath, BuildTarget.Android, buildOptions);
        LogReport(report);
    }

    public static void BuildWindows(string version)
    {
        Debug.Log("BuildTool：构建 Windows 可执行文件...");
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
            Debug.LogError("BuildTool：BuildReport 为 null");
            return;
        }
        var summary = report.summary;
        Debug.Log($"BuildTool：结果 = {summary.result}, 输出路径 = {summary.outputPath}, 总大小 = {summary.totalSize}");
        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("BuildTool：构建失败，请查看编辑器日志。");
        }
    }
}

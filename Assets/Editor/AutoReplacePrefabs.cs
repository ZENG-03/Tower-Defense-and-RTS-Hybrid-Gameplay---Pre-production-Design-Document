using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 自动替换脚本：将指定目录（默认 Assets/FinalModels）下的模型
// 按文件名匹配替换到目标 prefab 目录（默认 Assets/ProceduralPrefabs）。
// 替换前会把原 prefab 备份到目标目录下的 backup_时间戳 文件夹，保留 .prefab 和 .meta。
public static class AutoReplacePrefabs
{
    private const string SourceFolder = "Assets/FinalModels"; // 可改为你导入模型的目录
    private const string TargetFolder = "Assets/ProceduralPrefabs"; // 占位 prefab 目录

    [MenuItem("Tools/Procedural/Auto Replace Prefabs from FinalModels")]
    public static void AutoReplace()
    {
        if (!AssetDatabase.IsValidFolder(SourceFolder))
        {
            EditorUtility.DisplayDialog("Auto Replace Prefabs", $"源目录不存在：{SourceFolder}\n请先把模型导入到该目录或修改脚本中 SourceFolder 路径。", "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder(TargetFolder))
        {
            EditorUtility.DisplayDialog("Auto Replace Prefabs", $"目标目录不存在：{TargetFolder}\n请确保占位 prefab 在该目录下。", "OK");
            return;
        }

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string backupFolder = Path.Combine(TargetFolder, "backup_" + timestamp);
        Directory.CreateDirectory(AbsolutePath(backupFolder));

        // 搜索模型（可识别 FBX/GLB/OBJ，使用 AssetDatabase 的类型过滤）
        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { SourceFolder });
        if (modelGuids == null || modelGuids.Length == 0)
        {
            EditorUtility.DisplayDialog("Auto Replace Prefabs", $"在 {SourceFolder} 未找到模型资源。", "OK");
            return;
        }

        int replaced = 0;
        int skipped = 0;

        foreach (var guid in modelGuids)
        {
            string modelPath = AssetDatabase.GUIDToAssetPath(guid);
            string baseName = Path.GetFileNameWithoutExtension(modelPath);

            // 查找目标 prefab（优先精确匹配 <TargetFolder>/<baseName>.prefab）
            string candidatePrefabPath = Path.Combine(TargetFolder, baseName + ".prefab").Replace("\\", "/");
            string prefabPath = null;

            if (File.Exists(AbsolutePath(candidatePrefabPath)))
            {
                prefabPath = candidatePrefabPath;
            }
            else
            {
                // 尝试在目标文件夹内查找包含 baseName 的 prefab
                string[] found = AssetDatabase.FindAssets(baseName + " t:Prefab", new[] { TargetFolder });
                if (found != null && found.Length > 0)
                {
                    prefabPath = AssetDatabase.GUIDToAssetPath(found[0]);
                }
            }

            if (prefabPath == null)
            {
                Debug.LogWarning($"未找到匹配的 prefab 用于模型 {modelPath}（基名：{baseName}），已跳过。请确认命名规则或手动替换。");
                skipped++;
                continue;
            }

            try
            {
                // 备份 prefab 文件及 meta
                string absPrefabPath = AbsolutePath(prefabPath);
                string absMetaPath = absPrefabPath + ".meta";
                string backupPrefabPath = Path.Combine(AbsolutePath(backupFolder), Path.GetFileName(absPrefabPath));
                string backupMetaPath = backupPrefabPath + ".meta";
                File.Copy(absPrefabPath, backupPrefabPath, overwrite: true);
                if (File.Exists(absMetaPath)) File.Copy(absMetaPath, backupMetaPath, overwrite: true);

                // 加载模型与 prefab 内容进行替换
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (modelAsset == null)
                {
                    Debug.LogWarning($"无法加载模型资源：{modelPath}，已跳过。");
                    skipped++;
                    continue;
                }

                GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                if (prefabRoot == null)
                {
                    Debug.LogWarning($"无法打开 prefab：{prefabPath}，已跳过。\n");
                    skipped++;
                    continue;
                }

                // 清除 prefab 根下的所有子对象（保留根对象本身和它上的组件）
                for (int i = prefabRoot.transform.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(prefabRoot.transform.GetChild(i).gameObject, true);
                }

                // 将模型实例化为 prefab 的子对象，重置变换
                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                modelInstance.transform.SetParent(prefabRoot.transform, false);
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                // 保存并释放
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                PrefabUtility.UnloadPrefabContents(prefabRoot);

                Debug.Log($"已替换：{prefabPath} <= {modelPath}（备份位于 {backupFolder}）");
                replaced++;
            }
            catch (Exception ex)
            {
                Debug.LogError($"替换过程中发生错误：{ex.Message}\n{ex.StackTrace}");
                skipped++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Auto Replace Prefabs 完成", $"完成：替换 {replaced} 个，跳过 {skipped} 个。备份存放在：{backupFolder}", "OK");
    }

    private static string AbsolutePath(string relativeUnityPath)
    {
        // Unity 相对路径（Assets/...）转绝对磁盘路径
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string path = relativeUnityPath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (path.StartsWith("Assets" + Path.DirectorySeparatorChar) || path == "Assets")
        {
            return Path.Combine(projectRoot, path);
        }
        return Path.Combine(projectRoot, path);
    }
}


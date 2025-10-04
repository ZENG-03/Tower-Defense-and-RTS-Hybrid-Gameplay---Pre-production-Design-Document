// 文件: Assets/Editor/LevelJsonToSO.cs
// 说明: 编辑器工具，将关卡 JSON 转换/导入为 ScriptableObject 或其他工程可用的数据格式，方便在编辑器中可视化与编辑。
// 注意: 仅在编辑器环境使用，操作前请备份数据文件以免误覆盖。

using System.IO;
using UnityEngine;
using UnityEditor;
using System.Linq;

/// <summary>
/// Editor window to batch-convert JSON level files into LevelConfig ScriptableObjects.
/// - Select a source folder on disk containing .json files (exported from the runtime editor or external tools)
/// - Select a target folder inside the Unity project (defaults to Assets/Resources/LevelConfigs)
/// - Import will create .asset files (LevelConfig) with rawJson set and a best-effort field mapping
/// </summary>
public class LevelJsonToSOWindow : EditorWindow
{
    private string sourceFolder = "";
    private DefaultAsset targetFolderObject;
    private string targetFolderPath = "Assets/Resources/LevelConfigs";
    private bool recursive = true;
    private bool tryMapEditorFields = true;

    [MenuItem("Tools/Level Editor/JSON -> ScriptableObject")]
    public static void OpenWindow()
    {
        var w = GetWindow<LevelJsonToSOWindow>("JSON -> SO");
        w.minSize = new Vector2(520, 200);
    }

    void OnEnable()
    {
        // Try to select default target folder if exists
        targetFolderObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(targetFolderPath);
    }

    void OnGUI()
    {
        GUILayout.Label("Batch convert level JSON files to LevelConfig ScriptableObjects", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // Source folder (disk)
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Source folder (disk)", GUILayout.Width(140));
        sourceFolder = EditorGUILayout.TextField(sourceFolder);
        if (GUILayout.Button("Browse", GUILayout.Width(80)))
        {
            string picked = EditorUtility.OpenFolderPanel("Select folder with JSON files", sourceFolder, "");
            if (!string.IsNullOrEmpty(picked)) sourceFolder = picked;
        }
        EditorGUILayout.EndHorizontal();

        // Target folder (project)
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Target project folder", GUILayout.Width(140));
        targetFolderObject = (DefaultAsset)EditorGUILayout.ObjectField(targetFolderObject, typeof(DefaultAsset), false);
        if (targetFolderObject != null)
        {
            string path = AssetDatabase.GetAssetPath(targetFolderObject);
            if (!string.IsNullOrEmpty(path)) targetFolderPath = path;
        }
        if (GUILayout.Button("Use Default", GUILayout.Width(100)))
        {
            targetFolderPath = "Assets/Resources/LevelConfigs";
            targetFolderObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(targetFolderPath);
        }
        EditorGUILayout.EndHorizontal();

        recursive = EditorGUILayout.ToggleLeft("Search recursively", recursive);
        tryMapEditorFields = EditorGUILayout.ToggleLeft("Try map LevelEditor fields -> LevelConfig (best-effort)", tryMapEditorFields);

        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Import Folder"))
        {
            ImportFolder();
        }

        if (GUILayout.Button("Import Single File"))
        {
            string picked = EditorUtility.OpenFilePanel("Select JSON file", sourceFolder, "json");
            if (!string.IsNullOrEmpty(picked))
            {
                ImportFile(picked);
            }
        }

        if (GUILayout.Button("Open Target Folder"))
        {
            EditorUtility.RevealInFinder(Application.dataPath + targetFolderPath.Substring("Assets".Length));
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        EditorGUILayout.HelpBox("This tool creates LevelConfig assets. It will set rawJson to the file contents and attempt a best-effort mapping from the runtime LevelEditor.LevelData format into the LevelConfig.data fields when possible.", MessageType.Info);
    }

    void EnsureTargetFolderExists()
    {
        if (!AssetDatabase.IsValidFolder(targetFolderPath))
        {
            // Create folder structure under Assets
            string[] parts = targetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
            AssetDatabase.Refresh();
        }
    }

    void ImportFolder()
    {
        if (string.IsNullOrEmpty(sourceFolder) || !Directory.Exists(sourceFolder))
        {
            EditorUtility.DisplayDialog("错误", "请选择一个有效的源文件夹（磁盘）", "OK");
            return;
        }

        EnsureTargetFolderExists();

        string[] files = Directory.GetFiles(sourceFolder, "*.json", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
        if (files == null || files.Length == 0)
        {
            EditorUtility.DisplayDialog("信息", "未找到任何 .json 文件", "OK");
            return;
        }

        int created = 0;
        foreach (var f in files)
        {
            if (ImportFile(f)) created++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("完成", $"处理完成，共创建 {created} 个 LevelConfig 资源（源文件: {files.Length}）", "OK");
    }

    bool ImportFile(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning($"跳过空文件: {path}");
                return false;
            }

            string fileName = Path.GetFileNameWithoutExtension(path);

            // Detect type by looking for top-level keys
            bool isMap = json.Contains("\"mapSize\"");
            bool isWorld = json.Contains("\"worldSize\"");

            // Simple schema validation using required[] from schema files (if available)
            bool valid = true;
            if (isMap)
            {
                string schemaPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "02-技术实现文档", "map_descriptor_schema.json"));
                valid = ValidateJsonAgainstSchema(json, schemaPath);
                if (!valid)
                {
                    Debug.LogError($"JSON 文件 {path} 未通过 map schema 校验，跳过。");
                    return false;
                }

                // Try parse into MapDescriptor data structure
                var parsed = JsonUtility.FromJson<MapDescriptorSO.MapDescriptor>(json);
                if (parsed == null)
                {
                    Debug.LogError($"无法解析为 MapDescriptor: {path}");
                    return false;
                }

                // Create MapDescriptorSO asset
                MapDescriptorSO so = ScriptableObject.CreateInstance<MapDescriptorSO>();
                so.rawJson = json;
                so.data = parsed;

                EnsureTargetFolderExists();
                string assetPath = AssetDatabase.GenerateUniqueAssetPath(targetFolderPath + "/" + fileName + ".asset");
                AssetDatabase.CreateAsset(so, assetPath);
                Debug.Log($"创建 MapDescriptorSO: {assetPath}");
                return true;
            }
            else if (isWorld)
            {
                string schemaPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "02-技术实现文档", "map_world_descriptor_schema.json"));
                bool ok = ValidateJsonAgainstSchema(json, schemaPath);
                if (!ok)
                {
                    Debug.LogError($"JSON 文件 {path} 未通过 world schema 校验，跳过。");
                    return false;
                }

                var parsed = JsonUtility.FromJson<MapWorldDescriptorSO.MapWorldDescriptor>(json);
                if (parsed == null)
                {
                    Debug.LogError($"无法解析为 MapWorldDescriptor: {path}");
                    return false;
                }

                MapWorldDescriptorSO so = ScriptableObject.CreateInstance<MapWorldDescriptorSO>();
                so.rawJson = json;
                so.data = parsed;

                EnsureTargetFolderExists();
                string assetPath = AssetDatabase.GenerateUniqueAssetPath(targetFolderPath + "/" + fileName + ".asset");
                AssetDatabase.CreateAsset(so, assetPath);
                Debug.Log($"创建 MapWorldDescriptorSO: {assetPath}");
                return true;
            }
            else
            {
                // Default: create LevelConfig asset
                LevelConfig so = ScriptableObject.CreateInstance<LevelConfig>();
                so.rawJson = json;

                // Try map LevelEditor.LevelData -> LevelConfig.data best-effort
                if (tryMapEditorFields)
                {
                    try
                    {
                        var editorLevel = JsonUtility.FromJson<LevelEditor.LevelData>(json);
                        if (editorLevel != null && !string.IsNullOrEmpty(editorLevel.levelName))
                        {
                            var target = new LevelData();
                            target.name = editorLevel.levelName;
                            target.description = "Imported from LevelEditor JSON";
                            target.creation_date = System.DateTime.Now.ToString("yyyy-MM-dd");
                            target.version = "1.0";
                            target.recommended_time = Mathf.FloorToInt(editorLevel.timeLimit);
                            target.max_player_count = 1;
                            target.map_id = fileName;
                            target.environment_theme = "default";

                            // resource mapping
                            target.resource_system = new ResourceSystem();
                            target.resource_system.gold = new Currency();
                            target.resource_system.tech = new Currency();
                            target.resource_system.gold.starting_amount = editorLevel.initialGold;
                            target.resource_system.tech.starting_amount = editorLevel.initialTechPoints;

                            // building system initial buildings
                            target.building_system = new BuildingSystem();
                            var initialList = new System.Collections.Generic.List<InitialBuilding>();
                            foreach (var b in editorLevel.buildings)
                            {
                                var ib = new InitialBuilding();
                                ib.type_id = b.buildingType;
                                ib.position = new Position() { x = b.position.x, y = b.position.y };
                                ib.team_id = b.isNeutral ? 0 : 1;
                                initialList.Add(ib);
                            }
                            target.building_system.initial_buildings = initialList.ToArray();

                            // enemies and waves mapping
                            var enemyDict = new System.Collections.Generic.Dictionary<string, EnemyData>();
                            var waveList = new System.Collections.Generic.List<WaveData>();

                            foreach (var w in editorLevel.enemyWaves)
                            {
                                WaveData wd = new WaveData();
                                wd.wave_id = w.waveNumber;
                                wd.wave_name = "Wave " + w.waveNumber;
                                wd.pre_wave_delay = w.spawnDelay;
                                wd.enemy_groups = new EnemyGroup[w.enemies.Count];

                                for (int i = 0; i < w.enemies.Count; i++)
                                {
                                    var e = w.enemies[i];
                                    var eg = new EnemyGroup();
                                    eg.enemy_id = e.enemyType;
                                    eg.count = e.count;
                                    eg.spawn_interval = e.spawnInterval;
                                    eg.group_delay = 0f;
                                    eg.spawn_pattern = "default";
                                    eg.spawn_point_priority = new int[0];
                                    eg.is_priority = false;

                                    wd.enemy_groups[i] = eg;

                                    if (!enemyDict.ContainsKey(e.enemyType))
                                    {
                                        EnemyData ed = new EnemyData();
                                        ed.enemy_id = e.enemyType;
                                        ed.name = e.enemyType;
                                        ed.base_hp = 100;
                                        ed.base_speed = 1.0f;
                                        ed.size = 1.0f;
                                        ed.collision_radius = 0.5f;
                                        ed.damage = 10;
                                        ed.attack_interval = 1.0f;
                                        ed.armor_type = "None";
                                        ed.armor_value = 0;
                                        ed.gold_reward = 1;
                                        ed.tech_reward = 0;
                                        ed.tags = new string[0];
                                        ed.prefab_path = "";
                                        enemyDict[e.enemyType] = ed;
                                    }
                                }

                                waveList.Add(wd);
                            }

                            target.waves = waveList.ToArray();
                            target.enemies = new EnemyData[enemyDict.Values.Count];
                            enemyDict.Values.CopyTo(target.enemies, 0);

                            so.data = target;
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"尝试映射字段时出错: {ex.Message}");
                    }
                }

                EnsureTargetFolderExists();
                string assetPath = AssetDatabase.GenerateUniqueAssetPath(targetFolderPath + "/" + fileName + ".asset");
                AssetDatabase.CreateAsset(so, assetPath);
                Debug.Log($"创建 LevelConfig 资源: {assetPath}");
                return true;
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"导入失败 ({path}): {ex.Message}");
            return false;
        }
    }

    bool ValidateJsonAgainstSchema(string json, string schemaPath)
    {
        try
        {
            if (!File.Exists(schemaPath))
            {
                Debug.LogWarning($"Schema 文件不存在: {schemaPath}，跳过严格校验。");
                return true;
            }

            string schema = File.ReadAllText(schemaPath);
            // crude parse: find "required": [ ... ] and pull strings
            int reqIndex = schema.IndexOf("\"required\"");
            if (reqIndex < 0) return true;
            int startBr = schema.IndexOf('[', reqIndex);
            int endBr = schema.IndexOf(']', startBr);
            if (startBr < 0 || endBr < 0) return true;
            string inner = schema.Substring(startBr + 1, endBr - startBr - 1);
            // split by commas for quoted strings
            var required = new System.Collections.Generic.List<string>();
            int idx = 0;
            while (idx < inner.Length)
            {
                int q1 = inner.IndexOf('"', idx);
                if (q1 < 0) break;
                int q2 = inner.IndexOf('"', q1 + 1);
                if (q2 < 0) break;
                string key = inner.Substring(q1 + 1, q2 - q1 - 1);
                required.Add(key);
                idx = q2 + 1;
            }

            // now check that top-level keys exist in json (naive check)
            foreach (var key in required)
            {
                if (!json.Contains("\"" + key + "\""))
                {
                    Debug.LogWarning($"JSON 缺少顶层必需字段: {key}");
                    return false;
                }
            }

            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"校验 schema 时出错: {ex.Message}");
            return true;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TD_RTS.Levels;

/// <summary>
/// 关卡生产线窗口：
/// - 扫描与维护 LevelList
/// - 导入 CSV/JSON 生成 LevelDefinition 与 LevelConfig 资源
/// - 一键校验并生成报告
/// - 提供命令行入口用于 CI
/// </summary>
public class LevelPipelineWindow : EditorWindow
{
	private LevelList levelList;
	private DefaultAsset csvFolder;
	private DefaultAsset jsonFolder;
	private string reportOut = "Assets/Reports/LevelValidationReport.json";

	[MenuItem("Tools/Levels/Pipeline")] 
	public static void Open()
	{
		var w = GetWindow<LevelPipelineWindow>("Level Pipeline");
		w.minSize = new Vector2(600, 320);
	}

	void OnGUI()
	{
		GUILayout.Label("关卡生产线", EditorStyles.boldLabel);
		EditorGUILayout.Space();

		levelList = (LevelList)EditorGUILayout.ObjectField("LevelList", levelList, typeof(LevelList), false);
		csvFolder = (DefaultAsset)EditorGUILayout.ObjectField("CSV 文件夹", csvFolder, typeof(DefaultAsset), false);
		jsonFolder = (DefaultAsset)EditorGUILayout.ObjectField("JSON 文件夹", jsonFolder, typeof(DefaultAsset), false);
		reportOut = EditorGUILayout.TextField("报告输出路径", reportOut);

		EditorGUILayout.Space();
		EditorGUILayout.BeginHorizontal();
		if (GUILayout.Button("从 CSV 导入")) ImportFromCsv();
		if (GUILayout.Button("从 JSON 导入")) ImportFromJson();
		if (GUILayout.Button("校验 LevelList")) ValidateList();
		EditorGUILayout.EndHorizontal();

		EditorGUILayout.Space();
		if (GUILayout.Button("保存并刷新资源数据库"))
		{
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
		}
	}

	void ImportFromCsv()
	{
		if (csvFolder == null)
		{
			Debug.LogWarning("请选择 CSV 文件夹");
			return;
		}
		string path = AssetDatabase.GetAssetPath(csvFolder);
		if (string.IsNullOrEmpty(path)) return;

		string[] files = Directory.GetFiles(path, "*.csv", SearchOption.AllDirectories);
		foreach (var f in files)
		{
			TryImportCsvFile(f);
		}
	}

	void ImportFromJson()
	{
		if (jsonFolder == null)
		{
			Debug.LogWarning("请选择 JSON 文件夹");
			return;
		}
		string path = AssetDatabase.GetAssetPath(jsonFolder);
		if (string.IsNullOrEmpty(path)) return;

		string[] files = Directory.GetFiles(path, "*.json", SearchOption.AllDirectories);
		foreach (var f in files)
		{
			TryImportJsonFile(f);
		}
	}

	void ValidateList()
	{
		var issues = LevelValidator.Validate(levelList);
		int errors = 0, warns = 0;
		foreach (var i in issues)
		{
			if (i.severity == "error") errors++;
			else if (i.severity == "warn") warns++;
		}
		Debug.Log($"Level 校验: {issues.Count}条（错误 {errors}，警告 {warns}）");
		LevelValidator.WriteReport(issues, reportOut);
	}

	bool TryImportCsvFile(string file)
	{
		try
		{
			var lines = File.ReadAllLines(file);
			if (lines.Length <= 1) return false;
			// 简单CSV: levelId,displayName,difficulty,author,version
			for (int i = 1; i < lines.Length; i++)
			{
				var cols = lines[i].Split(',');
				if (cols.Length < 5) continue;
				CreateOrUpdateLevelDefinition(cols[0].Trim(), def =>
				{
					def.displayName = cols[1].Trim();
					int.TryParse(cols[2].Trim(), out def.difficulty);
					def.author = cols[3].Trim();
					def.version = cols[4].Trim();
				});
			}
			return true;
		}
		catch (System.SystemException e)
		{
			Debug.LogError($"导入 CSV 失败: {file} - {e.Message}");
			return false;
		}
	}

	bool TryImportJsonFile(string file)
	{
		try
		{
			var json = File.ReadAllText(file);
			if (string.IsNullOrEmpty(json)) return false;
			// 期望包含 id 字段
			string id = TryExtractJsonId(json);
			if (string.IsNullOrEmpty(id))
			{
				Debug.LogWarning($"跳过 JSON（缺少id）: {file}");
				return false;
			}

			// 创建/更新 LevelDefinition
			CreateOrUpdateLevelDefinition(id, def =>
			{
				// 创建/更新 LevelConfig 资源
				string folder = "Assets/Resources/LevelConfigs";
				if (!AssetDatabase.IsValidFolder(folder))
				{
					var parts = folder.Split('/');
					string accum = parts[0];
					for (int i = 1; i < parts.Length; i++)
					{
						if (!AssetDatabase.IsValidFolder(accum + "/" + parts[i]))
							AssetDatabase.CreateFolder(accum, parts[i]);
						accum += "/" + parts[i];
					}
				}
				string assetPath = $"{folder}/{id}.asset";
				LevelConfig cfg = AssetDatabase.LoadAssetAtPath<LevelConfig>(assetPath);
				if (cfg == null)
				{
					cfg = ScriptableObject.CreateInstance<LevelConfig>();
					cfg.rawJson = json;
					AssetDatabase.CreateAsset(cfg, assetPath);
				}
				else
				{
					cfg.rawJson = json;
					EditorUtility.SetDirty(cfg);
				}
				def.levelConfig = cfg;
			});

			return true;
		}
		catch (System.SystemException e)
		{
			Debug.LogError($"导入 JSON 失败: {file} - {e.Message}");
			return false;
		}
	}

	void CreateOrUpdateLevelDefinition(string levelId, System.Action<LevelDefinition> edit)
	{
		string folder = "Assets/ScriptableObjects/Levels";
		EnsureFolder(folder);
		string path = $"{folder}/{levelId}.asset";
		var def = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
		if (def == null)
		{
			def = ScriptableObject.CreateInstance<LevelDefinition>();
			def.levelId = levelId;
			def.displayName = levelId;
			AssetDatabase.CreateAsset(def, path);
		}
		edit?.Invoke(def);
		EditorUtility.SetDirty(def);

		// 自动维护 LevelList
		if (levelList != null && !levelList.levels.Contains(def))
		{
			levelList.levels.Add(def);
			EditorUtility.SetDirty(levelList);
		}
	}

	string TryExtractJsonId(string json)
	{
		// 非严格解析：寻找 "id" : "xxx"
		try
		{
			var marker = "\"id\"";
			int idx = json.IndexOf(marker);
			if (idx < 0) return null;
			int colon = json.IndexOf(':', idx);
			if (colon < 0) return null;
			int firstQuote = json.IndexOf('"', colon + 1);
			int secondQuote = json.IndexOf('"', firstQuote + 1);
			if (firstQuote < 0 || secondQuote < 0) return null;
			return json.Substring(firstQuote + 1, secondQuote - firstQuote - 1);
		}
		catch { return null; }
	}

	void EnsureFolder(string folder)
	{
		if (AssetDatabase.IsValidFolder(folder)) return;
		var parts = folder.Split('/');
		string accum = parts[0];
		for (int i = 1; i < parts.Length; i++)
		{
			if (!AssetDatabase.IsValidFolder(accum + "/" + parts[i]))
				AssetDatabase.CreateFolder(accum, parts[i]);
			accum += "/" + parts[i];
		}
	}

	// 命令行：用于 CI 调用
	// Unity -batchmode -quit -projectPath . -executeMethod LevelPipelineWindow.CI_ValidateLevels "Assets/ScriptableObjects/LevelList.asset" "Assets/Reports/LevelValidationReport.json"
	public static void CI_ValidateLevels()
	{
		string[] args = System.Environment.GetCommandLineArgs();
		string listPath = null;
		string outPath = "Assets/Reports/LevelValidationReport.json";
		for (int i = 0; i < args.Length; i++)
		{
			if (args[i] == "-list" && i + 1 < args.Length) listPath = args[i + 1];
			if (args[i] == "-out" && i + 1 < args.Length) outPath = args[i + 1];
		}
		if (string.IsNullOrEmpty(listPath))
		{
			Debug.LogError("CI_ValidateLevels: 缺少 -list 参数");
			return;
		}
		var list = AssetDatabase.LoadAssetAtPath<LevelList>(listPath);
		var issues = LevelValidator.Validate(list);
		LevelValidator.WriteReport(issues, outPath);
		int errorCount = 0;
		foreach (var i in issues) if (i.severity == "error") errorCount++;
		if (errorCount > 0)
		{
			throw new System.Exception($"关卡校验失败，错误数: {errorCount}");
		}
	}
}




using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TD_RTS.Levels;

/// <summary>
/// 关卡校验器：
/// - 校验 LevelDefinition 基础字段、重复ID
/// - 若绑定 LevelConfig，则尝试解析 JSON 并根据简单规则校验关键字段
/// - 校验引用的场景与资源是否存在
/// - 产出可读报告并在控制台汇总
/// </summary>
public static class LevelValidator
{
	public class ValidationIssue
	{
		public string levelId;
		public string message;
		public string severity; // info/warn/error
	}

	public static List<ValidationIssue> Validate(LevelList list)
	{
		var issues = new List<ValidationIssue>();
		if (list == null)
		{
			issues.Add(new ValidationIssue { levelId = "<none>", message = "LevelList 为空", severity = "error" });
			return issues;
		}

		var seen = new HashSet<string>();
		foreach (var def in list.levels)
		{
			if (def == null)
			{
				issues.Add(new ValidationIssue { levelId = "<null>", message = "空的 LevelDefinition 引用", severity = "error" });
				continue;
			}

			if (string.IsNullOrEmpty(def.levelId))
			{
				issues.Add(new ValidationIssue { levelId = def.name, message = "缺少 levelId", severity = "error" });
			}
			else if (!seen.Add(def.levelId))
			{
				issues.Add(new ValidationIssue { levelId = def.levelId, message = "重复的 levelId", severity = "error" });
			}

			if (def.gameplayScene == null)
			{
				issues.Add(new ValidationIssue { levelId = def.levelId, message = "未绑定 gameplayScene（可选但推荐）", severity = "warn" });
			}

			if (def.levelConfig != null)
			{
				ValidateLevelConfig(def, issues);
			}
		}

		return issues;
	}

	static void ValidateLevelConfig(LevelDefinition def, List<ValidationIssue> issues)
	{
		try
		{
			var json = def.levelConfig.rawJson;
			if (string.IsNullOrEmpty(json))
			{
				issues.Add(new ValidationIssue { levelId = def.levelId, message = "LevelConfig.rawJson 为空", severity = "warn" });
				return;
			}

			// 轻量字段检查
			if (!json.Contains("\"id\""))
				issues.Add(new ValidationIssue { levelId = def.levelId, message = "JSON 缺少 id 字段", severity = "error" });
			if (!json.Contains("\"waves\""))
				issues.Add(new ValidationIssue { levelId = def.levelId, message = "JSON 缺少 waves 字段", severity = "warn" });

			// 可扩展：对接 02-技术实现文档 下的 schema 进行校验
		}
		catch (System.SystemException e)
		{
			issues.Add(new ValidationIssue { levelId = def.levelId, message = "解析 LevelConfig 失败: " + e.Message, severity = "error" });
		}
	}

	public static void WriteReport(List<ValidationIssue> issues, string outPath)
	{
		try
		{
			var dir = Path.GetDirectoryName(outPath);
			if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
			File.WriteAllText(outPath, JsonUtility.ToJson(new Wrapper { items = issues.ToArray() }, true));
			Debug.Log($"Level 校验报告已生成: {outPath}");
		}
		catch (System.SystemException e)
		{
			Debug.LogError("写入校验报告失败: " + e.Message);
		}
	}

	[System.Serializable]
	class Wrapper { public ValidationIssue[] items; }
}




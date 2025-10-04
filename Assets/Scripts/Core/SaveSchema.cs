using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core
{
	/// <summary>
	/// 存档版本信息与统一Schema。
	/// - version: 语义化版本号（主.次.修订）
	/// - playerState/levelProgress/inventory/settings: 统一主体
	/// - meta: 预留扩展
	/// </summary>
	[Serializable]
	public class SaveSchema
	{
		public string version = "1.0.0";
		public PlayerState playerState = new PlayerState();
		public LevelProgress levelProgress = new LevelProgress();
		public InventoryData inventory = new InventoryData();
		public SettingsData settings = new SettingsData();
		public Dictionary<string, string> meta = new Dictionary<string, string>();
	}

	[Serializable]
	public class PlayerState
	{
		public string playerId = "local";
		public string playerName = "Player";
		public int playerLevel = 1;
		public int totalExperience = 0;
	}

	[Serializable]
	public class LevelProgress
	{
		public List<string> completedLevelIds = new List<string>();
		public string lastPlayedLevelId = "";
		public int totalPlaySeconds = 0;
	}

	[Serializable]
	public class InventoryData
	{
		public Dictionary<string, int> currencies = new Dictionary<string, int>();
		public Dictionary<string, int> items = new Dictionary<string, int>();
	}

	[Serializable]
	public class SettingsData
	{
		[Range(0f, 1f)] public float masterVolume = 1.0f;
		[Range(0f, 1f)] public float musicVolume = 0.8f;
		[Range(0f, 1f)] public float sfxVolume = 0.8f;
		public bool enableTutorial = true;
		public string language = "zh-CN";
	}

	/// <summary>
	/// 存档迁移接口：从旧版本升级到目标版本；如失败返回 false。
	/// </summary>
	public interface ISaveMigrator
	{
		string FromVersion { get; }
		string ToVersion { get; }
		bool TryMigrate(ref SaveSchema data);
	}

	/// <summary>
	/// 存档校验器：检查关键字段与边界。
	/// </summary>
	public static class SaveValidator
	{
		public static bool Validate(SaveSchema data, out string message)
		{
			if (data == null) { message = "SaveSchema 为空"; return false; }
			if (string.IsNullOrEmpty(data.version)) { message = "缺少版本号"; return false; }
			if (data.playerState == null) { message = "缺少 playerState"; return false; }
			if (data.settings == null) { message = "缺少 settings"; return false; }
			if (data.inventory == null) { message = "缺少 inventory"; return false; }
			// 例：音量范围
			if (data.settings.masterVolume < 0f || data.settings.masterVolume > 1f) { message = "masterVolume 越界"; return false; }
			message = "OK";
			return true;
		}
	}
}



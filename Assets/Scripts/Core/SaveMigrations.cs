using UnityEngine;

namespace Core
{
	/// <summary>
	/// 示例迁移器：1.0.0 -> 1.1.0（加入 currencies 初始键与语言字段规范化）
	/// </summary>
	public class SaveMigration_100_to_110 : ISaveMigrator
	{
		public string FromVersion => "1.0.0";
		public string ToVersion => "1.1.0";

		public bool TryMigrate(ref SaveSchema data)
		{
			if (data == null) return false;
			if (data.inventory == null) data.inventory = new InventoryData();
			if (!data.inventory.currencies.ContainsKey("gold")) data.inventory.currencies["gold"] = 0;
			if (!data.inventory.currencies.ContainsKey("tech")) data.inventory.currencies["tech"] = 0;
			if (data.settings == null) data.settings = new SettingsData();
			if (string.IsNullOrEmpty(data.settings.language)) data.settings.language = "zh-CN";
			data.version = ToVersion;
			return true;
		}
	}
}



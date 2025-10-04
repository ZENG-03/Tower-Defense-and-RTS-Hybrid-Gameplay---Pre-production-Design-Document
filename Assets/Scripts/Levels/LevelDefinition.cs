using System;
using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Levels
{
	/// <summary>
	/// 单关卡定义资产。用于在工程中统一引用、构建关卡列表与运行期加载。
	/// </summary>
	[CreateAssetMenu(fileName = "LevelDefinition", menuName = "Game/Levels/Level Definition", order = 10)]
	public class LevelDefinition : ScriptableObject
	{
		[Header("基础信息")]
		public string levelId = "level_001";
		public string displayName = "新关卡";
		[Tooltip("0=简单, 1=普通, 2=困难, 3=地狱")]
		[Range(0, 3)]
		public int difficulty = 0;
		public string author = "designer";
		public string version = "1.0.0";
		public string description;

		[Header("资源引用")]
		[Tooltip("可选：若已经存在 LevelConfig（JSON + 映射），在此关联以便校验与加载")]
		public LevelConfig levelConfig;
		[Tooltip("可选：关卡场景引用（用于一键加载/校验）")]
		public UnityEngine.Object gameplayScene;

		[Header("运行参数（可覆盖）")]
		public int recommendedTimeSeconds = 600;
		public int performanceBudget = 10000;
		public Vector2Int mapSizeOverride = Vector2Int.zero;

		[Header("标签与分组")]
		public List<string> tags = new List<string>();
	}
}




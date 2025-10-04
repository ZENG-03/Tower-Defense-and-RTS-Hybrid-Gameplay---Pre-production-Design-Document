using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Levels
{
	/// <summary>
	/// 关卡列表资产：用于编辑器批量校验、运行期导航与构建时生成索引。
	/// </summary>
	[CreateAssetMenu(fileName = "LevelList", menuName = "Game/Levels/Level List", order = 11)]
	public class LevelList : ScriptableObject
	{
		public List<LevelDefinition> levels = new List<LevelDefinition>();
	}
}




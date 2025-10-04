using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 玩家数据类
    /// 存储玩家的游戏进度、设置等信息
    /// </summary>
    [System.Serializable]
    public class PlayerData
    {
        [Header("基础信息")]
        public string playerName = "Player";
        public int playerLevel = 1;
        public int totalExperience = 0;
        
        [Header("游戏进度")]
        public int completedLevels = 0;
        public int totalPlayTime = 0; // 总游戏时间（秒）
        public List<string> unlockedUnits = new List<string>();
        public List<string> unlockedBuildings = new List<string>();
        
        [Header("统计数据")]
        public int totalWins = 0;
        public int totalLosses = 0;
        public int totalUnitsBuilt = 0;
        public int totalBuildingsBuilt = 0;
        public int totalEnemiesDefeated = 0;
        
        [Header("设置")]
        public float masterVolume = 1.0f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.8f;
        public bool enableTutorial = true;
        public string language = "Chinese";
        
        [Header("键位设置")]
        public Dictionary<string, KeyCode> keyBindings = new Dictionary<string, KeyCode>();
        
        /// <summary>
        /// 初始化默认数据
        /// </summary>
        public void InitializeDefault()
        {
            playerName = "Player";
            playerLevel = 1;
            totalExperience = 0;
            
            completedLevels = 0;
            totalPlayTime = 0;
            
            // 初始化解锁的单位（默认解锁基础单位）
            unlockedUnits.Clear();
            unlockedUnits.Add("Scout");
            unlockedUnits.Add("Engineer");
            
            // 初始化解锁的建筑（默认解锁基础建筑）
            unlockedBuildings.Clear();
            unlockedBuildings.Add("Barracks");
            unlockedBuildings.Add("Factory");
            
            // 初始化统计数据
            totalWins = 0;
            totalLosses = 0;
            totalUnitsBuilt = 0;
            totalBuildingsBuilt = 0;
            totalEnemiesDefeated = 0;
            
            // 初始化设置
            masterVolume = 1.0f;
            musicVolume = 0.8f;
            sfxVolume = 0.8f;
            enableTutorial = true;
            language = "Chinese";
            
            // 初始化键位设置
            InitializeDefaultKeyBindings();
            
            Debug.Log("PlayerData: 已初始化默认数据");
        }
        
        /// <summary>
        /// 初始化默认键位设置
        /// </summary>
        void InitializeDefaultKeyBindings()
        {
            keyBindings.Clear();
            keyBindings["SelectAll"] = KeyCode.A;
            keyBindings["Deselect"] = KeyCode.Escape;
            keyBindings["Pause"] = KeyCode.Space;
            keyBindings["BuildMenu"] = KeyCode.B;
            keyBindings["UnitMenu"] = KeyCode.U;
            keyBindings["ResearchMenu"] = KeyCode.R;
            keyBindings["Minimap"] = KeyCode.M;
        }
        
        /// <summary>
        /// 添加经验值
        /// </summary>
        public void AddExperience(int amount)
        {
            totalExperience += amount;
            CheckLevelUp();
        }
        
        /// <summary>
        /// 检查升级
        /// </summary>
        void CheckLevelUp()
        {
            int requiredExp = GetRequiredExperience(playerLevel);
            if (totalExperience >= requiredExp)
            {
                playerLevel++;
                Debug.Log($"PlayerData: 玩家升级到 {playerLevel} 级！");
                
                // 升级时解锁新内容
                UnlockContentForLevel(playerLevel);
            }
        }
        
        /// <summary>
        /// 获取升级所需经验值
        /// </summary>
        int GetRequiredExperience(int level)
        {
            // 简单的经验值公式：每级需要 100 * level 的经验值
            return level * 100;
        }
        
        /// <summary>
        /// 根据等级解锁内容
        /// </summary>
        void UnlockContentForLevel(int level)
        {
            switch (level)
            {
                case 2:
                    if (!unlockedUnits.Contains("LightTank"))
                        unlockedUnits.Add("LightTank");
                    break;
                case 3:
                    if (!unlockedBuildings.Contains("Airfield"))
                        unlockedBuildings.Add("Airfield");
                    break;
                case 4:
                    if (!unlockedUnits.Contains("Tank"))
                        unlockedUnits.Add("Tank");
                    break;
                case 5:
                    if (!unlockedUnits.Contains("Fighter"))
                        unlockedUnits.Add("Fighter");
                    break;
                case 6:
                    if (!unlockedUnits.Contains("Bomber"))
                        unlockedUnits.Add("Bomber");
                    break;
                case 7:
                    if (!unlockedUnits.Contains("HeavyTank"))
                        unlockedUnits.Add("HeavyTank");
                    break;
            }
        }
        
        /// <summary>
        /// 检查是否解锁了指定单位
        /// </summary>
        public bool IsUnitUnlocked(string unitName)
        {
            return unlockedUnits.Contains(unitName);
        }
        
        /// <summary>
        /// 检查是否解锁了指定建筑
        /// </summary>
        public bool IsBuildingUnlocked(string buildingName)
        {
            return unlockedBuildings.Contains(buildingName);
        }
        
        /// <summary>
        /// 记录胜利
        /// </summary>
        public void RecordWin()
        {
            totalWins++;
            AddExperience(50); // 胜利奖励50经验
        }
        
        /// <summary>
        /// 记录失败
        /// </summary>
        public void RecordLoss()
        {
            totalLosses++;
            AddExperience(10); // 失败也有一点经验
        }
        
        /// <summary>
        /// 记录建造单位
        /// </summary>
        public void RecordUnitBuilt()
        {
            totalUnitsBuilt++;
            AddExperience(2); // 每建造一个单位获得2经验
        }
        
        /// <summary>
        /// 记录建造建筑
        /// </summary>
        public void RecordBuildingBuilt()
        {
            totalBuildingsBuilt++;
            AddExperience(5); // 每建造一个建筑获得5经验
        }
        
        /// <summary>
        /// 记录击败敌人
        /// </summary>
        public void RecordEnemyDefeated()
        {
            totalEnemiesDefeated++;
            AddExperience(1); // 每击败一个敌人获得1经验
        }
        
        /// <summary>
        /// 设置键位
        /// </summary>
        public void SetKeyBinding(string action, KeyCode key)
        {
            if (keyBindings.ContainsKey(action))
            {
                keyBindings[action] = key;
            }
            else
            {
                keyBindings.Add(action, key);
            }
        }
        
        /// <summary>
        /// 获取键位
        /// </summary>
        public KeyCode GetKeyBinding(string action)
        {
            if (keyBindings.ContainsKey(action))
            {
                return keyBindings[action];
            }
            
            // 返回默认键位
            switch (action)
            {
                case "SelectAll": return KeyCode.A;
                case "Deselect": return KeyCode.Escape;
                case "Pause": return KeyCode.Space;
                case "BuildMenu": return KeyCode.B;
                case "UnitMenu": return KeyCode.U;
                case "ResearchMenu": return KeyCode.R;
                case "Minimap": return KeyCode.M;
                default: return KeyCode.None;
            }
        }
        
        /// <summary>
        /// 获取胜率
        /// </summary>
        public float GetWinRate()
        {
            int totalGames = totalWins + totalLosses;
            if (totalGames == 0) return 0f;
            return (float)totalWins / totalGames;
        }
        
        /// <summary>
        /// 获取游戏时间（格式化字符串）
        /// </summary>
        public string GetFormattedPlayTime()
        {
            int hours = totalPlayTime / 3600;
            int minutes = (totalPlayTime % 3600) / 60;
            int seconds = totalPlayTime % 60;
            return $"{hours:00}:{minutes:00}:{seconds:00}";
        }
    }
}

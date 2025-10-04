using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

/// <summary>
/// 存档系统
/// 管理游戏的存档和读档功能，包括自动存档、手动存档、云存档等
/// </summary>
public class SaveSystem : MonoBehaviour
{
    [Header("存档系统配置")]
    public bool enableSaveSystem = true;
    public bool enableDebugMode = false;
    public float autoSaveInterval = 300f; // 自动存档间隔（秒）
    public int maxSaveSlots = 10;

    [Header("存档配置")]
    public bool enableCompression = true;
    public bool enableEncryption = false;
    public string saveFileExtension = ".sav";
    public string autoSavePrefix = "auto_";

    // 单例模式
    private static SaveSystem _instance;
    public static SaveSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SaveSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SaveSystem");
                    _instance = go.AddComponent<SaveSystem>();
                }
            }
            return _instance;
        }
    }

    // 存档数据
    private Dictionary<string, SaveData> saveSlots = new Dictionary<string, SaveData>();
    private SaveData currentGameData;
    private string currentSaveSlotId;

    // 存档统计
    private SaveStatistics saveStats = new SaveStatistics();

    // 事件系统
    public static System.Action<string> OnGameSaved;
    public static System.Action<string> OnGameLoaded;
    public static System.Action OnAutoSaveTriggered;

    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }

        InitializeSaveDirectory();
        LoadSaveSlots();
    }

    void Start()
    {
        StartCoroutine(AutoSaveLoop());
        SetupEventListeners();
    }

    /// <summary>
    /// 初始化存档目录
    /// </summary>
    void InitializeSaveDirectory()
    {
        string saveDirectory = GetSaveDirectory();
        if (!Directory.Exists(saveDirectory))
        {
            Directory.CreateDirectory(saveDirectory);
        }

        if (enableDebugMode)
        {
            Debug.Log($"存档目录初始化: {saveDirectory}");
        }
    }

    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 游戏状态变化时触发存档
        VictoryConditionSystem.OnGameEnded += OnGameStateChanged;
    }

    /// <summary>
    /// 自动存档循环
    /// </summary>
    IEnumerator AutoSaveLoop()
    {
        while (true)
        {
            if (enableSaveSystem)
            {
                yield return new WaitForSeconds(autoSaveInterval);
                TriggerAutoSave();
            }
            else
            {
                yield return null;
            }
        }
    }

    /// <summary>
    /// 触发自动存档
    /// </summary>
    void TriggerAutoSave()
    {
        if (!enableSaveSystem) return;

        string autoSaveSlot = autoSavePrefix + System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        SaveGame(autoSaveSlot, true);

        // 清理旧的自动存档
        CleanupOldAutoSaves();

        OnAutoSaveTriggered?.Invoke();

        if (enableDebugMode)
        {
            Debug.Log("自动存档已触发");
        }
    }

    /// <summary>
    /// 清理旧的自动存档
    /// </summary>
    void CleanupOldAutoSaves()
    {
        List<string> autoSaveSlots = new List<string>();

        foreach (string slotId in saveSlots.Keys)
        {
            if (slotId.StartsWith(autoSavePrefix))
            {
                autoSaveSlots.Add(slotId);
            }
        }

        // 保留最新的5个自动存档
        if (autoSaveSlots.Count > 5)
        {
            autoSaveSlots.Sort((a, b) => saveSlots[b].saveTime.CompareTo(saveSlots[a].saveTime));

            for (int i = 5; i < autoSaveSlots.Count; i++)
            {
                DeleteSaveSlot(autoSaveSlots[i]);
            }
        }
    }

    /// <summary>
    /// 保存游戏
    /// </summary>
    public bool SaveGame(string slotId, bool isAutoSave = false)
    {
        if (!enableSaveSystem)
        {
            return false;
        }

        try
        {
            // 收集游戏数据
            SaveData saveData = CollectGameData();
            saveData.slotId = slotId;
            saveData.saveTime = System.DateTime.Now;
            saveData.isAutoSave = isAutoSave;
            saveData.gameVersion = Application.version;

            // 保存到文件
            string filePath = GetSaveFilePath(slotId);
            bool success = SaveDataToFile(saveData, filePath);

            if (success)
            {
                saveSlots[slotId] = saveData;
                currentSaveSlotId = slotId;
                saveStats.totalSaves++;

                OnGameSaved?.Invoke(slotId);

                if (enableDebugMode)
                {
                    Debug.Log($"游戏已保存到槽位: {slotId}");
                }

                return true;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"保存游戏失败: {e.Message}");
        }

        return false;
    }

    /// <summary>
    /// 加载游戏
    /// </summary>
    public bool LoadGame(string slotId)
    {
        if (!enableSaveSystem || !saveSlots.ContainsKey(slotId))
        {
            return false;
        }

        try
        {
            SaveData saveData = saveSlots[slotId];

            // 应用游戏数据
            bool success = ApplyGameData(saveData);

            if (success)
            {
                currentGameData = saveData;
                currentSaveSlotId = slotId;
                saveStats.totalLoads++;

                OnGameLoaded?.Invoke(slotId);

                if (enableDebugMode)
                {
                    Debug.Log($"游戏已从槽位加载: {slotId}");
                }

                return true;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"加载游戏失败: {e.Message}");
        }

        return false;
    }

    /// <summary>
    /// 快速保存（保存到当前槽位）
    /// </summary>
    public bool QuickSave()
    {
        if (string.IsNullOrEmpty(currentSaveSlotId))
        {
            currentSaveSlotId = "quicksave";
        }

        return SaveGame(currentSaveSlotId);
    }

    /// <summary>
    /// 快速加载（从当前槽位加载）
    /// </summary>
    public bool QuickLoad()
    {
        if (string.IsNullOrEmpty(currentSaveSlotId))
        {
            return false;
        }

        return LoadGame(currentSaveSlotId);
    }

    /// <summary>
    /// 删除存档槽位
    /// </summary>
    public bool DeleteSaveSlot(string slotId)
    {
        if (!saveSlots.ContainsKey(slotId))
        {
            return false;
        }

        try
        {
            string filePath = GetSaveFilePath(slotId);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            saveSlots.Remove(slotId);

            if (currentSaveSlotId == slotId)
            {
                currentSaveSlotId = null;
            }

            if (enableDebugMode)
            {
                Debug.Log($"删除存档槽位: {slotId}");
            }

            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"删除存档槽位失败: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 收集游戏数据
    /// </summary>
    SaveData CollectGameData()
    {
        SaveData data = new SaveData();

        // 基本信息
        data.gameTime = Time.time;
        data.sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        // 玩家数据
        data.playerData = new PlayerSaveData
        {
            level = 1, // 从PlayerLevel系统获取
            experience = 0,
            currencies = new Dictionary<CurrencyType, int>()
        };

        // 货币数据
        if (CurrencySystem.Instance != null)
        {
            foreach (CurrencyType type in System.Enum.GetValues(typeof(CurrencyType)))
            {
                data.playerData.currencies[type] = CurrencySystem.Instance.GetCurrencyAmount(type);
            }
        }

        // 资源数据
        if (EconomySystem.Instance != null)
        {
            data.economyData = new EconomySaveData
            {
                resources = new Dictionary<ResourceType, int>(),
                resourceCapacities = new Dictionary<ResourceType, int>()
            };

            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                data.economyData.resources[type] = EconomySystem.Instance.GetResourceAmount(type);
                data.economyData.resourceCapacities[type] = EconomySystem.Instance.GetResourceCapacity(type);
            }
        }

        // 建筑数据
        data.buildingData = CollectBuildingData();

        // 单位数据
        data.unitData = CollectUnitData();

        // 任务进度
        if (QuestSystem.Instance != null)
        {
            data.questData = new QuestSaveData
            {
                completedQuests = new List<string>(QuestSystem.Instance.GetTutorialProgress().completedTutorials),
                activeQuests = new List<string>()
            };

            // 添加活跃任务
            foreach (var quest in QuestSystem.Instance.GetActiveQuests())
            {
                data.questData.activeQuests.Add(quest.id);
            }
        }

        // 成就数据
        if (AchievementSystem.Instance != null)
        {
            data.achievementData = new AchievementSaveData
            {
                unlockedAchievements = new List<string>(),
                achievementProgress = new Dictionary<string, float>()
            };
            // 这里需要从AchievementSystem获取实际数据
        }

        // 游戏设置
        data.settingsData = new SettingsSaveData
        {
            masterVolume = AudioListener.volume,
            musicVolume = 1f,
            sfxVolume = 1f,
            voiceVolume = 1f
        };

        return data;
    }

    /// <summary>
    /// 应用游戏数据
    /// </summary>
    bool ApplyGameData(SaveData data)
    {
        try
        {
            // 加载场景
            if (!string.IsNullOrEmpty(data.sceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(data.sceneName);
            }

            // 恢复货币
            if (data.playerData.currencies != null && CurrencySystem.Instance != null)
            {
                foreach (var kvp in data.playerData.currencies)
                {
                    CurrencySystem.Instance.RemoveCurrency(kvp.Key, CurrencySystem.Instance.GetCurrencyAmount(kvp.Key));
                    CurrencySystem.Instance.AddCurrency(kvp.Key, kvp.Value);
                }
            }

            // 恢复资源
            if (data.economyData.resources != null && EconomySystem.Instance != null)
            {
                foreach (var kvp in data.economyData.resources)
                {
                    // 先清除现有资源
                    EconomySystem.Instance.RemoveResource(kvp.Key, EconomySystem.Instance.GetResourceAmount(kvp.Key));
                    EconomySystem.Instance.AddResource(kvp.Key, kvp.Value);
                }

                // 恢复容量
                if (data.economyData.resourceCapacities != null)
                {
                    foreach (var kvp in data.economyData.resourceCapacities)
                    {
                        EconomySystem.Instance.IncreaseResourceCapacity(kvp.Key, kvp.Value - EconomySystem.Instance.GetResourceCapacity(kvp.Key));
                    }
                }
            }

            // 恢复建筑
            ApplyBuildingData(data.buildingData);

            // 恢复单位
            ApplyUnitData(data.unitData);

            // 恢复任务进度
            if (data.questData != null && QuestSystem.Instance != null)
            {
                // 这里需要实现任务恢复逻辑
            }

            // 恢复设置
            if (data.settingsData != null)
            {
                AudioListener.volume = data.settingsData.masterVolume;
            }

            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"应用游戏数据失败: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 收集建筑数据
    /// </summary>
    BuildingSaveData CollectBuildingData()
    {
        BuildingSaveData data = new BuildingSaveData
        {
            buildings = new List<BuildingInfo>()
        };

        // 查找所有建筑
        Building[] buildings = FindObjectsOfType<Building>();
        foreach (Building building in buildings)
        {
            BuildingInfo info = new BuildingInfo
            {
                id = building.GetInstanceID().ToString(),
                type = building.buildingType,
                position = building.transform.position,
                rotation = building.transform.rotation,
                level = building.level,
                health = building.currentHealth
            };
            data.buildings.Add(info);
        }

        return data;
    }

    /// <summary>
    /// 收集单位数据
    /// </summary>
    UnitSaveData CollectUnitData()
    {
        UnitSaveData data = new UnitSaveData
        {
            units = new List<UnitInfo>()
        };

        // 查找所有单位
        Unit[] units = FindObjectsOfType<Unit>();
        foreach (Unit unit in units)
        {
            UnitInfo info = new UnitInfo
            {
                id = unit.GetInstanceID().ToString(),
                type = unit.unitType,
                position = unit.transform.position,
                rotation = unit.transform.rotation,
                level = unit.level,
                health = unit.currentHealth,
                experience = unit.experience
            };
            data.units.Add(info);
        }

        return data;
    }

    /// <summary>
    /// 应用建筑数据
    /// </summary>
    void ApplyBuildingData(BuildingSaveData data)
    {
        if (data == null || data.buildings == null) return;

        // 清除现有建筑
        Building[] existingBuildings = FindObjectsOfType<Building>();
        foreach (Building building in existingBuildings)
        {
            Destroy(building.gameObject);
        }

        // 重新创建建筑
        foreach (BuildingInfo info in data.buildings)
        {
            // 这里需要实现建筑创建逻辑
            // GameObject buildingObj = Instantiate(BuildingManager.Instance.GetBuildingPrefab(info.type));
            // buildingObj.transform.position = info.position;
            // buildingObj.transform.rotation = info.rotation;
            // Building building = buildingObj.GetComponent<Building>();
            // building.level = info.level;
            // building.currentHealth = info.health;
        }
    }

    /// <summary>
    /// 应用单位数据
    /// </summary>
    void ApplyUnitData(UnitSaveData data)
    {
        if (data == null || data.units == null) return;

        // 清除现有单位
        Unit[] existingUnits = FindObjectsOfType<Unit>();
        foreach (Unit unit in existingUnits)
        {
            Destroy(unit.gameObject);
        }

        // 重新创建单位
        foreach (UnitInfo info in data.units)
        {
            // 这里需要实现单位创建逻辑
            // GameObject unitObj = Instantiate(UnitManager.Instance.GetUnitPrefab(info.type));
            // unitObj.transform.position = info.position;
            // unitObj.transform.rotation = info.rotation;
            // Unit unit = unitObj.GetComponent<Unit>();
            // unit.level = info.level;
            // unit.currentHealth = info.health;
            // unit.experience = info.experience;
        }
    }

    /// <summary>
    /// 保存数据到文件
    /// </summary>
    bool SaveDataToFile(SaveData data, string filePath)
    {
        try
        {
            string jsonData = JsonUtility.ToJson(data, true);

            if (enableCompression)
            {
                jsonData = CompressString(jsonData);
            }

            if (enableEncryption)
            {
                jsonData = EncryptString(jsonData);
            }

            File.WriteAllText(filePath, jsonData);
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"保存数据到文件失败: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 从文件加载数据
    /// </summary>
    SaveData LoadDataFromFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return null;
            }

            string jsonData = File.ReadAllText(filePath);

            if (enableEncryption)
            {
                jsonData = DecryptString(jsonData);
            }

            if (enableCompression)
            {
                jsonData = DecompressString(jsonData);
            }

            return JsonUtility.FromJson<SaveData>(jsonData);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"从文件加载数据失败: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// 加载存档槽位
    /// </summary>
    void LoadSaveSlots()
    {
        saveSlots.Clear();

        string saveDirectory = GetSaveDirectory();
        if (!Directory.Exists(saveDirectory))
        {
            return;
        }

        string[] saveFiles = Directory.GetFiles(saveDirectory, "*" + saveFileExtension);
        foreach (string filePath in saveFiles)
        {
            string slotId = Path.GetFileNameWithoutExtension(filePath);
            SaveData data = LoadDataFromFile(filePath);

            if (data != null)
            {
                saveSlots[slotId] = data;
            }
        }

        if (enableDebugMode)
        {
            Debug.Log($"加载了 {saveSlots.Count} 个存档槽位");
        }
    }

    /// <summary>
    /// 获取存档文件路径
    /// </summary>
    string GetSaveFilePath(string slotId)
    {
        return Path.Combine(GetSaveDirectory(), slotId + saveFileExtension);
    }

    /// <summary>
    /// 获取存档目录
    /// </summary>
    string GetSaveDirectory()
    {
        return Path.Combine(Application.persistentDataPath, "Saves");
    }

    /// <summary>
    /// 压缩字符串
    /// </summary>
    string CompressString(string input)
    {
        // 简化实现，实际应该使用压缩算法
        return input;
    }

    /// <summary>
    /// 解压字符串
    /// </summary>
    string DecompressString(string input)
    {
        // 简化实现
        return input;
    }

    /// <summary>
    /// 加密字符串
    /// </summary>
    string EncryptString(string input)
    {
        // 简化实现，实际应该使用加密算法
        return input;
    }

    /// <summary>
    /// 解密字符串
    /// </summary>
    string DecryptString(string input)
    {
        // 简化实现
        return input;
    }

    /// <summary>
    /// 获取存档槽位列表
    /// </summary>
    public List<SaveSlotInfo> GetSaveSlots()
    {
        List<SaveSlotInfo> slots = new List<SaveSlotInfo>();

        foreach (var kvp in saveSlots)
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                slotId = kvp.Key,
                saveTime = kvp.Value.saveTime,
                gameVersion = kvp.Value.gameVersion,
                isAutoSave = kvp.Value.isAutoSave,
                sceneName = kvp.Value.sceneName
            };
            slots.Add(info);
        }

        // 按保存时间倒序排序
        slots.Sort((a, b) => b.saveTime.CompareTo(a.saveTime));

        return slots;
    }

    /// <summary>
    /// 获取存档统计
    /// </summary>
    public SaveStatistics GetSaveStatistics()
    {
        return saveStats;
    }

    /// <summary>
    /// 检查存档槽位是否存在
    /// </summary>
    public bool SaveSlotExists(string slotId)
    {
        return saveSlots.ContainsKey(slotId);
    }

    /// <summary>
    /// 重置存档系统
    /// </summary>
    public void ResetSaveSystem()
    {
        saveSlots.Clear();
        currentGameData = null;
        currentSaveSlotId = null;
        saveStats = new SaveStatistics();

        // 删除所有存档文件
        string saveDirectory = GetSaveDirectory();
        if (Directory.Exists(saveDirectory))
        {
            string[] saveFiles = Directory.GetFiles(saveDirectory, "*" + saveFileExtension);
            foreach (string file in saveFiles)
            {
                File.Delete(file);
            }
        }

        if (enableDebugMode)
        {
            Debug.Log("存档系统重置");
        }
    }

    // 事件处理方法
    void OnGameStateChanged(GameResult result, VictoryConditionType condition)
    {
        // 游戏状态变化时自动保存
        TriggerAutoSave();
    }
}

// 数据类定义
[System.Serializable]
public class SaveData
{
    public string slotId;
    public System.DateTime saveTime;
    public bool isAutoSave;
    public string gameVersion;
    public string sceneName;
    public float gameTime;

    public PlayerSaveData playerData;
    public EconomySaveData economyData;
    public BuildingSaveData buildingData;
    public UnitSaveData unitData;
    public QuestSaveData questData;
    public AchievementSaveData achievementData;
    public SettingsSaveData settingsData;
}

[System.Serializable]
public class PlayerSaveData
{
    public int level;
    public int experience;
    public Dictionary<CurrencyType, int> currencies;
}

[System.Serializable]
public class EconomySaveData
{
    public Dictionary<ResourceType, int> resources;
    public Dictionary<ResourceType, int> resourceCapacities;
}

[System.Serializable]
public class BuildingSaveData
{
    public List<BuildingInfo> buildings;
}

[System.Serializable]
public class UnitSaveData
{
    public List<UnitInfo> units;
}

[System.Serializable]
public class QuestSaveData
{
    public List<string> completedQuests;
    public List<string> activeQuests;
}

[System.Serializable]
public class AchievementSaveData
{
    public List<string> unlockedAchievements;
    public Dictionary<string, float> achievementProgress;
}

[System.Serializable]
public class SettingsSaveData
{
    public float masterVolume;
    public float musicVolume;
    public float sfxVolume;
    public float voiceVolume;
}

[System.Serializable]
public class BuildingInfo
{
    public string id;
    public string type;
    public Vector3 position;
    public Quaternion rotation;
    public int level;
    public float health;
}

[System.Serializable]
public class UnitInfo
{
    public string id;
    public string type;
    public Vector3 position;
    public Quaternion rotation;
    public int level;
    public float health;
    public int experience;
}

[System.Serializable]
public class SaveSlotInfo
{
    public string slotId;
    public System.DateTime saveTime;
    public string gameVersion;
    public bool isAutoSave;
    public string sceneName;
}

[System.Serializable]
public class SaveStatistics
{
    public int totalSaves;
    public int totalLoads;
    public float totalSaveTime;
    public int corruptedSaves;
}
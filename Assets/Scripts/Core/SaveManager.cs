using UnityEngine;
using System.IO;

namespace Core
{
    public class SaveManager : MonoBehaviour
    {
        [Header("存档配置")]
        public SaveConfig saveConfig;
        
        private string savePath;
        private string backupPath;
        
        public static SaveManager Instance { get; private set; }
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        void Start()
        {
            InitializeSaveSystem();
        }
        
        void InitializeSaveSystem()
        {
            savePath = Path.Combine(Application.persistentDataPath, "SaveData");
            backupPath = Path.Combine(Application.persistentDataPath, "BackupData");
            
            if (!Directory.Exists(savePath))
                Directory.CreateDirectory(savePath);
            
            if (!Directory.Exists(backupPath))
                Directory.CreateDirectory(backupPath);
            
            if (saveConfig == null)
            {
                saveConfig = CreateDefaultSaveConfig();
            }
            
            Debug.Log("存档系统初始化完成");
        }

        // 原子写入：先写入临时文件，再替换目标文件
        bool AtomicWrite(string targetFilePath, string json)
        {
            try
            {
                string dir = Path.GetDirectoryName(targetFilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string tempFile = targetFilePath + ".tmp";
                File.WriteAllText(tempFile, json);
                if (File.Exists(targetFilePath))
                {
                    string backupOld = targetFilePath + ".bak";
                    File.Copy(targetFilePath, backupOld, true);
                }
                File.Copy(tempFile, targetFilePath, true);
                File.Delete(tempFile);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"原子写入失败: {e.Message}");
                return false;
            }
        }

        // 简单哈希校验（可替换为更强的哈希）
        string ComputeHash(string json)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < json.Length; i++)
                {
                    hash = hash * 31 + json[i];
                }
                return hash.ToString("X");
            }
        }

        // 带校验的写入：写 data 与 .meta（hash）
        void WriteWithChecksum(string filePath, string json)
        {
            if (AtomicWrite(filePath, json))
            {
                string meta = ComputeHash(json);
                string metaPath = filePath + ".meta";
                AtomicWrite(metaPath, meta);
            }
        }
        
        SaveConfig CreateDefaultSaveConfig()
        {
            SaveConfig config = ScriptableObject.CreateInstance<SaveConfig>();
            config.InitializeDefault();
            return config;
        }

        // 新增：保存统一 SaveSchema（版本化 + 哈希 + 备份）
        public void SaveUnified(SaveSchema data)
        {
            if (data == null)
            {
                Debug.LogError("SaveUnified: data 为空");
                return;
            }
            if (!SaveValidator.Validate(data, out var msg))
            {
                Debug.LogError("SaveUnified 校验失败: " + msg);
                return;
            }

            string json = JsonUtility.ToJson(data, true);
            string filePath = Path.Combine(savePath, "UnifiedSave.json");
            
            try
            {
                WriteWithChecksum(filePath, json);
                CreateBackup("UnifiedSave.json", json);
                Debug.Log("统一存档保存成功");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"保存统一存档失败: {e.Message}");
            }
        }

        // 新增：加载统一 SaveSchema（包含哈希校验、备份回退与增量迁移）
        public SaveSchema LoadUnified()
        {
            string filePath = Path.Combine(savePath, "UnifiedSave.json");
            
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    // 校验哈希
                    string metaPath = filePath + ".meta";
                    if (File.Exists(metaPath))
                    {
                        string meta = File.ReadAllText(metaPath);
                        if (meta != ComputeHash(json))
                        {
                            Debug.LogWarning("统一存档哈希不一致，尝试使用备份恢复");
                            var recovered = TryRecoverUnifiedFromBackup("UnifiedSave.json");
                            if (recovered != null) return recovered;
                        }
                    }
                    var data = JsonUtility.FromJson<SaveSchema>(json);
                    if (data == null)
                    {
                        Debug.LogError("解析统一存档失败");
                        return null;
                    }
                    // 迁移（如需要）
                    var migrated = TryMigrateToCurrent(ref data);
                    if (!migrated)
                    {
                        Debug.LogWarning("统一存档迁移失败，尝试回滚上一个备份");
                        var recovered = TryRecoverUnifiedFromBackup("UnifiedSave.json");
                        return recovered;
                    }
                    Debug.Log("统一存档加载成功");
                    return data;
                }
                else
                {
                    Debug.Log("统一存档文件不存在，返回null");
                    return null;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"加载统一存档失败: {e.Message}");
                return null;
            }
        }

        // 迁移到当前版本（示例：串联已注册的迁移器）
        bool TryMigrateToCurrent(ref SaveSchema data)
        {
            if (data == null) return false;
            // 当前目标版本（可来自 SaveConfig 或常量）
            string target = "1.1.0";
            if (data.version == target) return true;

            // 依次尝试匹配迁移器（此处手动注册，后续可改为反射扫描）
            var m = new SaveMigration_100_to_110();
            if (data.version == m.FromVersion)
            {
                if (!m.TryMigrate(ref data)) return false;
            }

            // 再次校验
            if (!SaveValidator.Validate(data, out var msg))
            {
                Debug.LogError("迁移后校验失败: " + msg);
                return false;
            }
            return data.version == target;
        }

        // 统一存档备份恢复
        SaveSchema TryRecoverUnifiedFromBackup(string fileName)
        {
            try
            {
                string backupFile = Path.Combine(backupPath, fileName + ".last");
                if (!File.Exists(backupFile)) return null;
                string json = File.ReadAllText(backupFile);
                var data = JsonUtility.FromJson<SaveSchema>(json);
                if (data == null) return null;
                Debug.Log("已从备份恢复统一存档");
                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogError("备份恢复失败: " + e.Message);
                return null;
            }
        }
        
        public void SavePlayerData(PlayerData playerData)
        {
            string json = JsonUtility.ToJson(playerData, true);
            string filePath = Path.Combine(savePath, "PlayerData.json");
            
            try
            {
                WriteWithChecksum(filePath, json);
                CreateBackup("PlayerData.json", json);
                Debug.Log("玩家数据保存成功");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"保存玩家数据失败: {e.Message}");
            }
        }
        
        public PlayerData LoadPlayerData()
        {
            string filePath = Path.Combine(savePath, "PlayerData.json");
            
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    // 校验哈希
                    string metaPath = filePath + ".meta";
                    if (File.Exists(metaPath))
                    {
                        string meta = File.ReadAllText(metaPath);
                        if (meta != ComputeHash(json))
                        {
                            Debug.LogWarning("玩家数据哈希不一致，尝试使用备份恢复");
                            var recovered = TryRecoverFromBackup("PlayerData.json");
                            if (recovered != null) return recovered;
                        }
                    }
                    PlayerData playerData = JsonUtility.FromJson<PlayerData>(json);
                    Debug.Log("玩家数据加载成功");
                    return playerData;
                }
                else
                {
                    Debug.Log("玩家数据文件不存在，返回null");
                    return null;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"加载玩家数据失败: {e.Message}");
                return null;
            }
        }
        
        public void SaveGameData(GameData gameData)
        {
            string json = JsonUtility.ToJson(gameData, true);
            string filePath = Path.Combine(savePath, "GameData.json");
            
            try
            {
                WriteWithChecksum(filePath, json);
                CreateBackup("GameData.json", json);
                Debug.Log("游戏数据保存成功");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"保存游戏数据失败: {e.Message}");
            }
        }
        
        public GameData LoadGameData()
        {
            string filePath = Path.Combine(savePath, "GameData.json");
            
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    string metaPath = filePath + ".meta";
                    if (File.Exists(metaPath))
                    {
                        string meta = File.ReadAllText(metaPath);
                        if (meta != ComputeHash(json))
                        {
                            Debug.LogWarning("游戏数据哈希不一致，尝试使用备份恢复");
                            var recovered = TryRecoverGameFromBackup();
                            if (recovered != null) return recovered;
                        }
                    }
                    GameData gameData = JsonUtility.FromJson<GameData>(json);
                    Debug.Log("游戏数据加载成功");
                    return gameData;
                }
                else
                {
                    Debug.Log("游戏数据文件不存在，返回null");
                    return null;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"加载游戏数据失败: {e.Message}");
                return null;
            }
        }
        
        public void SaveLevelProgress(LevelProgress levelProgress)
        {
            string json = JsonUtility.ToJson(levelProgress, true);
            string fileName = $"Level_{levelProgress.levelName}.json";
            string filePath = Path.Combine(savePath, fileName);
            
            try
            {
                WriteWithChecksum(filePath, json);
                CreateBackup(fileName, json);
                Debug.Log($"关卡进度保存成功: {levelProgress.levelName}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"保存关卡进度失败: {e.Message}");
            }
        }
        
        public LevelProgress LoadLevelProgress(string levelName)
        {
            string fileName = $"Level_{levelName}.json";
            string filePath = Path.Combine(savePath, fileName);
            
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    string metaPath = filePath + ".meta";
                    if (File.Exists(metaPath))
                    {
                        string meta = File.ReadAllText(metaPath);
                        if (meta != ComputeHash(json))
                        {
                            Debug.LogWarning("关卡进度哈希不一致，尝试使用备份恢复");
                            var recovered = TryRecoverLevelFromBackup(fileName);
                            if (recovered != null) return recovered;
                        }
                    }
                    LevelProgress levelProgress = JsonUtility.FromJson<LevelProgress>(json);
                    Debug.Log($"关卡进度加载成功: {levelName}");
                    return levelProgress;
                }
                else
                {
                    Debug.Log($"关卡进度文件不存在: {levelName}");
                    return null;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"加载关卡进度失败: {e.Message}");
                return null;
            }
        }
        
        void CreateBackup(string fileName, string json)
        {
            try
            {
                string backupFilePath = Path.Combine(backupPath, fileName);
                WriteWithChecksum(backupFilePath, json);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"创建备份失败: {e.Message}");
            }
        }

        // 恢复：玩家数据
        PlayerData TryRecoverFromBackup(string fileName)
        {
            try
            {
                string backupFilePath = Path.Combine(backupPath, fileName);
                if (!File.Exists(backupFilePath)) return null;
                string json = File.ReadAllText(backupFilePath);
                string metaPath = backupFilePath + ".meta";
                if (File.Exists(metaPath) && File.ReadAllText(metaPath) != ComputeHash(json))
                {
                    Debug.LogError("备份校验失败");
                    return null;
                }
                var data = JsonUtility.FromJson<PlayerData>(json);
                // 覆盖主存档
                string mainPath = Path.Combine(savePath, fileName);
                WriteWithChecksum(mainPath, json);
                Debug.Log("已使用备份恢复玩家数据");
                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"备份恢复失败: {e.Message}");
                return null;
            }
        }

        GameData TryRecoverGameFromBackup()
        {
            try
            {
                string fileName = "GameData.json";
                string backupFilePath = Path.Combine(backupPath, fileName);
                if (!File.Exists(backupFilePath)) return null;
                string json = File.ReadAllText(backupFilePath);
                string metaPath = backupFilePath + ".meta";
                if (File.Exists(metaPath) && File.ReadAllText(metaPath) != ComputeHash(json))
                {
                    Debug.LogError("备份校验失败");
                    return null;
                }
                var data = JsonUtility.FromJson<GameData>(json);
                string mainPath = Path.Combine(savePath, fileName);
                WriteWithChecksum(mainPath, json);
                Debug.Log("已使用备份恢复游戏数据");
                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"备份恢复失败: {e.Message}");
                return null;
            }
        }

        LevelProgress TryRecoverLevelFromBackup(string fileName)
        {
            try
            {
                string backupFilePath = Path.Combine(backupPath, fileName);
                if (!File.Exists(backupFilePath)) return null;
                string json = File.ReadAllText(backupFilePath);
                string metaPath = backupFilePath + ".meta";
                if (File.Exists(metaPath) && File.ReadAllText(metaPath) != ComputeHash(json))
                {
                    Debug.LogError("备份校验失败");
                    return null;
                }
                var data = JsonUtility.FromJson<LevelProgress>(json);
                string mainPath = Path.Combine(savePath, fileName);
                WriteWithChecksum(mainPath, json);
                Debug.Log("已使用备份恢复关卡进度");
                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"备份恢复失败: {e.Message}");
                return null;
            }
        }

        // 数据迁移示例：根据版本号迁移结构（示例接口）
        public T MigrateIfNeeded<T>(T data, int currentVersion, System.Func<T, int> getVersion, System.Action<T, int> setVersion, System.Func<T, T> migrateFunc)
        {
            int ver = getVersion(data);
            if (ver < currentVersion)
            {
                var migrated = migrateFunc(data);
                setVersion(migrated, currentVersion);
                return migrated;
            }
            return data;
        }
        
        public bool HasSaveData()
        {
            string playerDataPath = Path.Combine(savePath, "PlayerData.json");
            return File.Exists(playerDataPath);
        }
        
        public void DeleteSaveData()
        {
            try
            {
                if (Directory.Exists(savePath))
                {
                    Directory.Delete(savePath, true);
                    Directory.CreateDirectory(savePath);
                }
                
                if (Directory.Exists(backupPath))
                {
                    Directory.Delete(backupPath, true);
                    Directory.CreateDirectory(backupPath);
                }
                
                Debug.Log("存档数据删除成功");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"删除存档数据失败: {e.Message}");
            }
        }
        
        public void ExportSaveData(string exportPath)
        {
            try
            {
                if (Directory.Exists(savePath))
                {
                    CopyDirectory(savePath, exportPath);
                    Debug.Log($"存档数据导出成功: {exportPath}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"导出存档数据失败: {e.Message}");
            }
        }
        
        public void ImportSaveData(string importPath)
        {
            try
            {
                if (Directory.Exists(importPath))
                {
                    CopyDirectory(importPath, savePath);
                    Debug.Log($"存档数据导入成功: {importPath}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"导入存档数据失败: {e.Message}");
            }
        }
        
        void CopyDirectory(string sourcePath, string destinationPath)
        {
            if (!Directory.Exists(destinationPath))
                Directory.CreateDirectory(destinationPath);
            
            string[] files = Directory.GetFiles(sourcePath);
            foreach (string file in files)
            {
                string fileName = Path.GetFileName(file);
                string destFile = Path.Combine(destinationPath, fileName);
                File.Copy(file, destFile, true);
            }
            
            string[] directories = Directory.GetDirectories(sourcePath);
            foreach (string directory in directories)
            {
                string directoryName = Path.GetFileName(directory);
                string destDirectory = Path.Combine(destinationPath, directoryName);
                CopyDirectory(directory, destDirectory);
            }
        }
    }
}

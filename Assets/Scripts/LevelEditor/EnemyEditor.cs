using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace LevelEditor
{
    /// <summary>
    /// 敌人编辑器
    /// 负责敌人波次的配置和路径设置
    /// </summary>
    public class EnemyEditor : MonoBehaviour
    {
        [Header("敌人配置")]
        public int selectedEnemyType = 0;
        public Toggle[] enemyTypeToggles;
        public Text enemyTypeLabel;
        
        [Header("敌人预制体")]
        public GameObject[] enemyPrefabs;
        
        [Header("波次配置")]
        public InputField waveNumberInput;
        public InputField enemyCountInput;
        public InputField spawnDelayInput;
        public InputField spawnIntervalInput;
        public InputField enemyLevelInput;
        
        [Header("路径配置")]
        public Toggle pathModeToggle;
        public Button clearPathButton;
        public Text pathInfoLabel;
        
        [Header("预览")]
        public GameObject pathPreviewPrefab;
        
        private LevelEditorCore editorCore;
        private bool isActive = false;
        private bool isPathMode = false;
        private List<Vector2Int> pathPoints = new List<Vector2Int>();
        private List<GameObject> pathPreviewObjects = new List<GameObject>();
        
        void Start()
        {
            editorCore = GetComponent<LevelEditorCore>();
            SetupUI();
        }
        
        /// <summary>
        /// 设置UI
        /// </summary>
        void SetupUI()
        {
            if (enemyTypeToggles != null)
            {
                for (int i = 0; i < enemyTypeToggles.Length; i++)
                {
                    int index = i; // 闭包变量
                    enemyTypeToggles[i].onValueChanged.AddListener((value) => {
                        if (value) SetEnemyType(index);
                    });
                }
            }
            
            if (pathModeToggle != null)
            {
                pathModeToggle.onValueChanged.AddListener(SetPathMode);
            }
            
            if (clearPathButton != null)
            {
                clearPathButton.onClick.AddListener(ClearPath);
            }
        }
        
        /// <summary>
        /// 设置激活状态
        /// </summary>
        public void SetActive(bool active)
        {
            isActive = active;
            UpdateUI();
        }
        
        /// <summary>
        /// 更新UI显示
        /// </summary>
        void UpdateUI()
        {
            if (enemyTypeToggles != null)
            {
                for (int i = 0; i < enemyTypeToggles.Length; i++)
                {
                    enemyTypeToggles[i].isOn = (i == selectedEnemyType);
                }
            }
            
            if (enemyTypeLabel != null)
            {
                enemyTypeLabel.text = $"敌人类型: {GetEnemyTypeName(selectedEnemyType)}";
            }
            
            if (pathInfoLabel != null)
            {
                pathInfoLabel.text = $"路径点数: {pathPoints.Count}";
            }
        }
        
        /// <summary>
        /// 设置敌人类型
        /// </summary>
        public void SetEnemyType(int enemyType)
        {
            selectedEnemyType = enemyType;
            UpdateUI();
        }
        
        /// <summary>
        /// 设置路径模式
        /// </summary>
        public void SetPathMode(bool pathMode)
        {
            isPathMode = pathMode;
            if (pathMode)
            {
                Debug.Log("进入路径编辑模式");
            }
            else
            {
                Debug.Log("退出路径编辑模式");
            }
        }
        
        /// <summary>
        /// 处理瓦片点击
        /// </summary>
        public void HandleTileClick(Vector2Int tilePos)
        {
            if (!isActive) return;
            
            if (isPathMode)
            {
                HandlePathPointClick(tilePos);
            }
            else
            {
                HandleEnemySpawnClick(tilePos);
            }
        }
        
        /// <summary>
        /// 处理路径点点击
        /// </summary>
        void HandlePathPointClick(Vector2Int tilePos)
        {
            // 添加路径点
            pathPoints.Add(tilePos);
            UpdatePathPreview();
            UpdateUI();
            
            Debug.Log($"添加路径点: {tilePos}, 总点数: {pathPoints.Count}");
        }
        
        /// <summary>
        /// 处理敌人生成点点击
        /// </summary>
        void HandleEnemySpawnClick(Vector2Int tilePos)
        {
            if (pathPoints.Count < 2)
            {
                Debug.LogWarning("请先设置至少2个路径点！");
                return;
            }
            
            // 创建敌人波次数据
            EnemyWaveData waveData = new EnemyWaveData();
            waveData.waveNumber = GetWaveNumber();
            waveData.spawnDelay = GetSpawnDelay();
            waveData.spawnPosition = tilePos;
            waveData.targetPosition = pathPoints[pathPoints.Count - 1];
            
            // 创建敌人生成数据
            EnemySpawnData spawnData = new EnemySpawnData();
            spawnData.enemyType = GetEnemyTypeName(selectedEnemyType);
            spawnData.count = GetEnemyCount();
            spawnData.spawnInterval = GetSpawnInterval();
            spawnData.level = GetEnemyLevel();
            
            waveData.enemies.Add(spawnData);
            
            // 添加到关卡数据
            editorCore.currentLevel.AddEnemyWave(waveData);
            
            Debug.Log($"添加敌人波次: 波次{waveData.waveNumber}, 敌人类型{spawnData.enemyType}, 数量{spawnData.count}");
        }
        
        /// <summary>
        /// 更新路径预览
        /// </summary>
        void UpdatePathPreview()
        {
            // 清除现有预览
            foreach (var obj in pathPreviewObjects)
            {
                if (obj != null)
                    Destroy(obj);
            }
            pathPreviewObjects.Clear();
            
            // 创建新的预览
            for (int i = 0; i < pathPoints.Count; i++)
            {
                Vector2Int point = pathPoints[i];
                Vector3 worldPos = new Vector3(point.x * editorCore.tileSize, point.y * editorCore.tileSize, 0);
                
                GameObject previewObj = Instantiate(pathPreviewPrefab, worldPos, Quaternion.identity);
                pathPreviewObjects.Add(previewObj);
                
                // 设置预览对象属性
                var renderer = previewObj.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    renderer.color = i == 0 ? Color.green : (i == pathPoints.Count - 1 ? Color.red : Color.yellow);
                }
            }
        }
        
        /// <summary>
        /// 清除路径
        /// </summary>
        public void ClearPath()
        {
            pathPoints.Clear();
            UpdatePathPreview();
            UpdateUI();
            Debug.Log("路径已清除");
        }
        
        /// <summary>
        /// 获取敌人预制体
        /// </summary>
        GameObject GetEnemyPrefab(int enemyType)
        {
            if (enemyPrefabs != null && enemyType >= 0 && enemyType < enemyPrefabs.Length)
            {
                return enemyPrefabs[enemyType];
            }
            return null;
        }
        
        /// <summary>
        /// 获取敌人类型名称
        /// </summary>
        string GetEnemyTypeName(int enemyType)
        {
            switch (enemyType)
            {
                case 0: return "BasicEnemy";
                case 1: return "FastEnemy";
                case 2: return "TankEnemy";
                case 3: return "FlyingEnemy";
                case 4: return "BossEnemy";
                case 5: return "StealthEnemy";
                default: return "Unknown";
            }
        }
        
        /// <summary>
        /// 获取波次编号
        /// </summary>
        int GetWaveNumber()
        {
            if (waveNumberInput != null && int.TryParse(waveNumberInput.text, out int waveNumber))
            {
                return Mathf.Clamp(waveNumber, 1, 100);
            }
            return 1;
        }
        
        /// <summary>
        /// 获取敌人数量
        /// </summary>
        int GetEnemyCount()
        {
            if (enemyCountInput != null && int.TryParse(enemyCountInput.text, out int count))
            {
                return Mathf.Clamp(count, 1, 100);
            }
            return 1;
        }
        
        /// <summary>
        /// 获取生成延迟
        /// </summary>
        float GetSpawnDelay()
        {
            if (spawnDelayInput != null && float.TryParse(spawnDelayInput.text, out float delay))
            {
                return Mathf.Clamp(delay, 0f, 60f);
            }
            return 1f;
        }
        
        /// <summary>
        /// 获取生成间隔
        /// </summary>
        float GetSpawnInterval()
        {
            if (spawnIntervalInput != null && float.TryParse(spawnIntervalInput.text, out float interval))
            {
                return Mathf.Clamp(interval, 0.1f, 10f);
            }
            return 0.5f;
        }
        
        /// <summary>
        /// 获取敌人等级
        /// </summary>
        int GetEnemyLevel()
        {
            if (enemyLevelInput != null && int.TryParse(enemyLevelInput.text, out int level))
            {
                return Mathf.Clamp(level, 1, 10);
            }
            return 1;
        }
        
        /// <summary>
        /// 获取敌人属性信息
        /// </summary>
        public string GetEnemyInfo(int enemyType)
        {
            string info = $"敌人类型: {GetEnemyTypeName(enemyType)}\n";
            info += $"波次编号: {GetWaveNumber()}\n";
            info += $"敌人数量: {GetEnemyCount()}\n";
            info += $"生成延迟: {GetSpawnDelay()}s\n";
            info += $"生成间隔: {GetSpawnInterval()}s\n";
            info += $"敌人等级: {GetEnemyLevel()}";
            
            return info;
        }
        
        /// <summary>
        /// 设置敌人属性
        /// </summary>
        public void SetEnemyProperties(int waveNumber, int count, float spawnDelay, float spawnInterval, int level)
        {
            if (waveNumberInput != null)
                waveNumberInput.text = waveNumber.ToString();
            
            if (enemyCountInput != null)
                enemyCountInput.text = count.ToString();
            
            if (spawnDelayInput != null)
                spawnDelayInput.text = spawnDelay.ToString();
            
            if (spawnIntervalInput != null)
                spawnIntervalInput.text = spawnInterval.ToString();
            
            if (enemyLevelInput != null)
                enemyLevelInput.text = level.ToString();
        }
        
        /// <summary>
        /// 获取路径信息
        /// </summary>
        public string GetPathInfo()
        {
            if (pathPoints.Count == 0)
                return "路径未设置";
            
            string info = $"路径点数: {pathPoints.Count}\n";
            info += $"起始点: {pathPoints[0]}\n";
            info += $"终点: {pathPoints[pathPoints.Count - 1]}";
            
            return info;
        }
    }
}

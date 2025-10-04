using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// 战斗UI系统
/// 管理战斗过程中的UI显示，包括单位状态、建筑状态、战斗信息等
/// </summary>
public class BattleUI : MonoBehaviour
{
    [Header("战斗信息面板")]
    public GameObject battleInfoPanel;
    public TextMeshProUGUI battleStatusText;
    public Slider battleProgressSlider;
    public TextMeshProUGUI battleTimeText;
    
    [Header("单位状态显示")]
    public GameObject unitStatusPanel;
    public TextMeshProUGUI selectedUnitName;
    public Slider unitHealthSlider;
    public TextMeshProUGUI unitHealthText;
    public TextMeshProUGUI unitStatsText;
    public Image unitIcon;
    
    [Header("建筑状态显示")]
    public GameObject buildingStatusPanel;
    public TextMeshProUGUI selectedBuildingName;
    public Slider buildingHealthSlider;
    public TextMeshProUGUI buildingHealthText;
    public TextMeshProUGUI buildingStatsText;
    public Image buildingIcon;
    
    [Header("战斗控制")]
    public Button attackButton;
    public Button defendButton;
    public Button retreatButton;
    public Button specialAbilityButton;
    
    [Header("战斗统计")]
    public GameObject battleStatsPanel;
    public TextMeshProUGUI unitsKilledText;
    public TextMeshProUGUI buildingsDestroyedText;
    public TextMeshProUGUI damageDealtText;
    public TextMeshProUGUI damageReceivedText;
    
    [Header("战斗特效")]
    public GameObject damageNumberPrefab;
    public Transform damageNumberParent;
    public GameObject criticalHitEffect;
    public GameObject missEffect;
    
    // 单例模式
    private static BattleUI _instance;
    public static BattleUI Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<BattleUI>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("BattleUI");
                    _instance = go.AddComponent<BattleUI>();
                }
            }
            return _instance;
        }
    }
    
    // 战斗状态
    private Unit selectedUnit = null;
    private Building selectedBuilding = null;
    private BattleStatistics battleStats = new BattleStatistics();
    private float battleStartTime = 0f;
    
    // 伤害数字池
    private Queue<GameObject> damageNumberPool = new Queue<GameObject>();
    private List<GameObject> activeDamageNumbers = new List<GameObject>();
    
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
    }
    
    void Start()
    {
        InitializeBattleUI();
        SetupEventListeners();
        InitializeDamageNumberPool();
    }
    
    void Update()
    {
        UpdateBattleInfo();
        UpdateSelectedObjectStatus();
        UpdateBattleStats();
    }
    
    /// <summary>
    /// 初始化战斗UI
    /// </summary>
    void InitializeBattleUI()
    {
        // 初始化面板状态
        if (battleInfoPanel != null) battleInfoPanel.SetActive(true);
        if (unitStatusPanel != null) unitStatusPanel.SetActive(false);
        if (buildingStatusPanel != null) buildingStatusPanel.SetActive(false);
        if (battleStatsPanel != null) battleStatsPanel.SetActive(false);
        
        // 初始化按钮状态
        UpdateButtonStates();
        
        // 记录战斗开始时间
        battleStartTime = Time.time;
    }
    
    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 按钮事件
        if (attackButton != null) attackButton.onClick.AddListener(OnAttackButtonClick);
        if (defendButton != null) defendButton.onClick.AddListener(OnDefendButtonClick);
        if (retreatButton != null) retreatButton.onClick.AddListener(OnRetreatButtonClick);
        if (specialAbilityButton != null) specialAbilityButton.onClick.AddListener(OnSpecialAbilityButtonClick);
        
        // 战斗事件
        UnifiedAttackSystem.OnDamageDealt += OnDamageDealt;
        UnifiedAttackSystem.OnAttackStarted += OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted += OnAttackCompleted;
        
        // 单位事件
        // 这里需要根据实际的单位系统添加事件监听
    }
    
    /// <summary>
    /// 初始化伤害数字池
    /// </summary>
    void InitializeDamageNumberPool()
    {
        if (damageNumberPrefab == null || damageNumberParent == null) return;
        
        // 预创建伤害数字对象
        for (int i = 0; i < 20; i++)
        {
            GameObject damageNumber = Instantiate(damageNumberPrefab, damageNumberParent);
            damageNumber.SetActive(false);
            damageNumberPool.Enqueue(damageNumber);
        }
    }
    
    /// <summary>
    /// 更新战斗信息
    /// </summary>
    void UpdateBattleInfo()
    {
        // 更新战斗时间
        if (battleTimeText != null)
        {
            float battleTime = Time.time - battleStartTime;
            int minutes = Mathf.FloorToInt(battleTime / 60f);
            int seconds = Mathf.FloorToInt(battleTime % 60f);
            battleTimeText.text = $"战斗时间: {minutes:00}:{seconds:00}";
        }
        
        // 更新战斗状态
        if (battleStatusText != null)
        {
            string status = GetBattleStatus();
            battleStatusText.text = status;
        }
        
        // 更新战斗进度
        if (battleProgressSlider != null)
        {
            float progress = GetBattleProgress();
            battleProgressSlider.value = progress;
        }
    }
    
    /// <summary>
    /// 更新选中对象状态
    /// </summary>
    void UpdateSelectedObjectStatus()
    {
        if (selectedUnit != null)
        {
            UpdateUnitStatus(selectedUnit);
        }
        
        if (selectedBuilding != null)
        {
            UpdateBuildingStatus(selectedBuilding);
        }
    }
    
    /// <summary>
    /// 更新单位状态
    /// </summary>
    void UpdateUnitStatus(Unit unit)
    {
        if (unit == null) return;
        
        if (selectedUnitName != null)
        {
            selectedUnitName.text = unit.name;
        }
        
        if (unitHealthSlider != null)
        {
            unitHealthSlider.value = (float)unit.currentHealth / unit.maxHealth;
        }
        
        if (unitHealthText != null)
        {
            unitHealthText.text = $"{unit.currentHealth}/{unit.maxHealth}";
        }
        
        if (unitStatsText != null)
        {
            unitStatsText.text = $"攻击力: {unit.attackPower}\n" +
                                $"攻击范围: {unit.attackRange:F1}\n" +
                                $"攻击速度: {unit.attackSpeed:F1}\n" +
                                $"移动速度: {unit.moveSpeed:F1}";
        }
    }
    
    /// <summary>
    /// 更新建筑状态
    /// </summary>
    void UpdateBuildingStatus(Building building)
    {
        if (building == null) return;
        
        if (selectedBuildingName != null)
        {
            selectedBuildingName.text = building.name;
        }
        
        if (buildingHealthSlider != null)
        {
            buildingHealthSlider.value = (float)building.currentHealth / building.maxHealth;
        }
        
        if (buildingHealthText != null)
        {
            buildingHealthText.text = $"{building.currentHealth}/{building.maxHealth}";
        }
        
        if (buildingStatsText != null)
        {
            buildingStatsText.text = $"等级: {building.currentLevel}\n" +
                                    $"攻击力: {building.attackPower}\n" +
                                    $"攻击范围: {building.attackRange:F1}\n" +
                                    $"所有者: {building.currentOwner}";
        }
    }
    
    /// <summary>
    /// 更新战斗统计
    /// </summary>
    void UpdateBattleStats()
    {
        if (battleStatsPanel == null) return;
        
        if (unitsKilledText != null)
        {
            unitsKilledText.text = $"击杀单位: {battleStats.unitsKilled}";
        }
        
        if (buildingsDestroyedText != null)
        {
            buildingsDestroyedText.text = $"摧毁建筑: {battleStats.buildingsDestroyed}";
        }
        
        if (damageDealtText != null)
        {
            damageDealtText.text = $"造成伤害: {battleStats.totalDamageDealt:N0}";
        }
        
        if (damageReceivedText != null)
        {
            damageReceivedText.text = $"受到伤害: {battleStats.totalDamageReceived:N0}";
        }
    }
    
    /// <summary>
    /// 更新按钮状态
    /// </summary>
    void UpdateButtonStates()
    {
        bool hasSelectedUnit = selectedUnit != null;
        bool hasSelectedBuilding = selectedBuilding != null;
        
        if (attackButton != null)
        {
            attackButton.interactable = hasSelectedUnit && selectedUnit.currentHealth > 0;
        }
        
        if (defendButton != null)
        {
            defendButton.interactable = hasSelectedUnit && selectedUnit.currentHealth > 0;
        }
        
        if (retreatButton != null)
        {
            retreatButton.interactable = hasSelectedUnit && selectedUnit.currentHealth > 0;
        }
        
        if (specialAbilityButton != null)
        {
            specialAbilityButton.interactable = hasSelectedUnit && selectedUnit.currentHealth > 0;
        }
    }
    
    /// <summary>
    /// 获取战斗状态
    /// </summary>
    string GetBattleStatus()
    {
        // 这里需要根据实际的战斗状态返回相应文本
        return "战斗中";
    }
    
    /// <summary>
    /// 获取战斗进度
    /// </summary>
    float GetBattleProgress()
    {
        // 这里需要根据实际的战斗进度计算
        return 0.5f; // 临时值
    }
    
    /// <summary>
    /// 选择单位
    /// </summary>
    public void SelectUnit(Unit unit)
    {
        selectedUnit = unit;
        selectedBuilding = null;
        
        if (unitStatusPanel != null)
        {
            unitStatusPanel.SetActive(unit != null);
        }
        
        if (buildingStatusPanel != null)
        {
            buildingStatusPanel.SetActive(false);
        }
        
        UpdateButtonStates();
    }
    
    /// <summary>
    /// 选择建筑
    /// </summary>
    public void SelectBuilding(Building building)
    {
        selectedBuilding = building;
        selectedUnit = null;
        
        if (buildingStatusPanel != null)
        {
            buildingStatusPanel.SetActive(building != null);
        }
        
        if (unitStatusPanel != null)
        {
            unitStatusPanel.SetActive(false);
        }
        
        UpdateButtonStates();
    }
    
    /// <summary>
    /// 清除选择
    /// </summary>
    public void ClearSelection()
    {
        selectedUnit = null;
        selectedBuilding = null;
        
        if (unitStatusPanel != null)
        {
            unitStatusPanel.SetActive(false);
        }
        
        if (buildingStatusPanel != null)
        {
            buildingStatusPanel.SetActive(false);
        }
        
        UpdateButtonStates();
    }
    
    /// <summary>
    /// 攻击按钮点击
    /// </summary>
    void OnAttackButtonClick()
    {
        if (selectedUnit != null)
        {
            // 这里需要根据实际的单位控制系统实现攻击逻辑
            Debug.Log($"单位 {selectedUnit.name} 开始攻击");
        }
    }
    
    /// <summary>
    /// 防御按钮点击
    /// </summary>
    void OnDefendButtonClick()
    {
        if (selectedUnit != null)
        {
            // 这里需要根据实际的单位控制系统实现防御逻辑
            Debug.Log($"单位 {selectedUnit.name} 开始防御");
        }
    }
    
    /// <summary>
    /// 撤退按钮点击
    /// </summary>
    void OnRetreatButtonClick()
    {
        if (selectedUnit != null)
        {
            // 这里需要根据实际的单位控制系统实现撤退逻辑
            Debug.Log($"单位 {selectedUnit.name} 开始撤退");
        }
    }
    
    /// <summary>
    /// 特殊技能按钮点击
    /// </summary>
    void OnSpecialAbilityButtonClick()
    {
        if (selectedUnit != null)
        {
            // 这里需要根据实际的单位控制系统实现特殊技能逻辑
            Debug.Log($"单位 {selectedUnit.name} 使用特殊技能");
        }
    }
    
    /// <summary>
    /// 显示伤害数字
    /// </summary>
    public void ShowDamageNumber(Vector3 position, float damage, bool isCritical = false)
    {
        GameObject damageNumber = GetDamageNumberFromPool();
        if (damageNumber == null) return;
        
        // 设置位置
        damageNumber.transform.position = position;
        
        // 设置文本
        TextMeshProUGUI damageText = damageNumber.GetComponent<TextMeshProUGUI>();
        if (damageText != null)
        {
            damageText.text = damage.ToString("F0");
            damageText.color = isCritical ? Color.red : Color.white;
        }
        
        // 激活对象
        damageNumber.SetActive(true);
        activeDamageNumbers.Add(damageNumber);
        
        // 启动动画
        StartCoroutine(DamageNumberAnimation(damageNumber));
    }
    
    /// <summary>
    /// 从池中获取伤害数字
    /// </summary>
    GameObject GetDamageNumberFromPool()
    {
        if (damageNumberPool.Count > 0)
        {
            return damageNumberPool.Dequeue();
        }
        
        // 如果池中没有对象，创建一个新的
        if (damageNumberPrefab != null && damageNumberParent != null)
        {
            return Instantiate(damageNumberPrefab, damageNumberParent);
        }
        
        return null;
    }
    
    /// <summary>
    /// 将伤害数字返回池中
    /// </summary>
    void ReturnDamageNumberToPool(GameObject damageNumber)
    {
        if (damageNumber == null) return;
        
        damageNumber.SetActive(false);
        activeDamageNumbers.Remove(damageNumber);
        damageNumberPool.Enqueue(damageNumber);
    }
    
    /// <summary>
    /// 伤害数字动画
    /// </summary>
    System.Collections.IEnumerator DamageNumberAnimation(GameObject damageNumber)
    {
        Vector3 startPosition = damageNumber.transform.position;
        Vector3 endPosition = startPosition + Vector3.up * 2f;
        
        float duration = 1f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            
            damageNumber.transform.position = Vector3.Lerp(startPosition, endPosition, progress);
            
            // 淡出效果
            TextMeshProUGUI damageText = damageNumber.GetComponent<TextMeshProUGUI>();
            if (damageText != null)
            {
                Color color = damageText.color;
                color.a = 1f - progress;
                damageText.color = color;
            }
            
            yield return null;
        }
        
        ReturnDamageNumberToPool(damageNumber);
    }
    
    /// <summary>
    /// 显示暴击效果
    /// </summary>
    public void ShowCriticalHitEffect(Vector3 position)
    {
        if (criticalHitEffect != null)
        {
            GameObject effect = Instantiate(criticalHitEffect, position, Quaternion.identity);
            Destroy(effect, 2f);
        }
    }
    
    /// <summary>
    /// 显示未命中效果
    /// </summary>
    public void ShowMissEffect(Vector3 position)
    {
        if (missEffect != null)
        {
            GameObject effect = Instantiate(missEffect, position, Quaternion.identity);
            Destroy(effect, 1f);
        }
    }
    
    /// <summary>
    /// 伤害事件处理
    /// </summary>
    void OnDamageDealt(Unit attacker, Unit target, float damage)
    {
        // 更新战斗统计
        battleStats.totalDamageDealt += damage;
        
        // 显示伤害数字
        ShowDamageNumber(target.transform.position, damage);
        
        // 如果是暴击，显示暴击效果
        if (damage > attacker.attackPower * 1.5f)
        {
            ShowCriticalHitEffect(target.transform.position);
        }
    }
    
    /// <summary>
    /// 攻击开始事件处理
    /// </summary>
    void OnAttackStarted(AttackEvent attackEvent)
    {
        // 这里可以添加攻击开始的视觉效果
    }
    
    /// <summary>
    /// 攻击完成事件处理
    /// </summary>
    void OnAttackCompleted(AttackEvent attackEvent)
    {
        // 这里可以添加攻击完成的视觉效果
    }
    
    /// <summary>
    /// 更新战斗统计
    /// </summary>
    public void UpdateBattleStatistics(BattleStatistics stats)
    {
        battleStats = stats;
    }
    
    /// <summary>
    /// 获取当前战斗统计
    /// </summary>
    public BattleStatistics GetBattleStatistics()
    {
        return battleStats;
    }
    
    /// <summary>
    /// 重置战斗UI
    /// </summary>
    public void ResetBattleUI()
    {
        selectedUnit = null;
        selectedBuilding = null;
        battleStats = new BattleStatistics();
        battleStartTime = Time.time;
        
        // 重置面板状态
        if (unitStatusPanel != null) unitStatusPanel.SetActive(false);
        if (buildingStatusPanel != null) buildingStatusPanel.SetActive(false);
        
        // 清理伤害数字
        foreach (var damageNumber in activeDamageNumbers)
        {
            if (damageNumber != null)
            {
                ReturnDamageNumberToPool(damageNumber);
            }
        }
        activeDamageNumbers.Clear();
        
        UpdateButtonStates();
    }
    
    /// <summary>
    /// 显示/隐藏战斗统计面板
    /// </summary>
    public void ToggleBattleStatsPanel()
    {
        if (battleStatsPanel != null)
        {
            battleStatsPanel.SetActive(!battleStatsPanel.activeSelf);
        }
    }
    
    void OnDestroy()
    {
        // 移除事件监听器
        UnifiedAttackSystem.OnDamageDealt -= OnDamageDealt;
        UnifiedAttackSystem.OnAttackStarted -= OnAttackStarted;
        UnifiedAttackSystem.OnAttackCompleted -= OnAttackCompleted;
    }
}

/// <summary>
/// 战斗统计
/// </summary>
[System.Serializable]
public class BattleStatistics
{
    public int unitsKilled = 0;
    public int buildingsDestroyed = 0;
    public float totalDamageDealt = 0f;
    public float totalDamageReceived = 0f;
    public int totalAttacks = 0;
    public int totalHits = 0;
    public float accuracy = 0f;
}

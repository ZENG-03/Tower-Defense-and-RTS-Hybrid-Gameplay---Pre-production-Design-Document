using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// 货币系统
/// 管理游戏中的各种货币类型，包括软货币、硬货币、代币等
/// </summary>
public class CurrencySystem : PersistentSingleton<CurrencySystem>
{
    [Header("货币系统配置")]
    public bool enableCurrencySystem = true;
    public bool enableDebugMode = false;
    public float currencyUpdateInterval = 1f; // 货币更新间隔（秒）

    [Header("货币配置")]
    public int startingSoftCurrency = 1000;
    public int startingHardCurrency = 100;
    public int startingTokens = 50;

    [Header("货币限制")]
    public int maxSoftCurrency = 999999;
    public int maxHardCurrency = 9999;
    public int maxTokens = 999;

    // 货币数据
    private Dictionary<CurrencyType, CurrencyData> currencies = new Dictionary<CurrencyType, CurrencyData>();
    private List<CurrencyTransaction> transactionHistory = new List<CurrencyTransaction>();
    private Dictionary<CurrencyType, List<CurrencyBonus>> activeBonuses = new Dictionary<CurrencyType, List<CurrencyBonus>>();

    // 货币生成器
    private List<CurrencyGenerator> currencyGenerators = new List<CurrencyGenerator>();

    // 货币指标
    private CurrencyMetrics currencyMetrics = new CurrencyMetrics();

    protected override void OnInitialize()
    {
        base.OnInitialize();

        // 注册事件监听
        EventManager.Subscribe(GameEvents.CurrencyChanged, OnCurrencyChanged);
        EventManager.Subscribe(GameEvents.CurrencyTransactionCompleted, OnTransactionCompleted);
        EventManager.Subscribe(GameEvents.CurrencyUpdated, OnCurrencyUpdated);

        InitializeCurrencies();
        InitializeCurrencyBonuses();
        SetupEventListeners();
        StartCoroutine(CurrencyUpdateLoop());

        Debug.Log("货币系统初始化完成");
    }

    protected override void OnCleanup()
    {
        base.OnCleanup();

        // 取消事件监听
        EventManager.Unsubscribe(GameEvents.CurrencyChanged, OnCurrencyChanged);
        EventManager.Unsubscribe(GameEvents.CurrencyTransactionCompleted, OnTransactionCompleted);
        EventManager.Unsubscribe(GameEvents.CurrencyUpdated, OnCurrencyUpdated);

        StopAllCoroutines();
    }

    protected override void SaveData()
    {
        // 使用DataManager保存数据
        CurrencySaveData saveData = new CurrencySaveData
        {
            currencies = new Dictionary<CurrencyType, CurrencyData>(this.currencies),
            transactionHistory = new List<CurrencyTransaction>(this.transactionHistory),
            activeBonuses = new Dictionary<CurrencyType, List<CurrencyBonus>>(this.activeBonuses),
            currencyMetrics = this.currencyMetrics
        };

        DataManager.Instance.Save(DataKeys.Currency, saveData);
    }

    protected override void LoadData()
    {
        // 使用DataManager加载数据
        CurrencySaveData saveData = DataManager.Instance.Load<CurrencySaveData>(DataKeys.Currency);
        if (saveData != null)
        {
            currencies = new Dictionary<CurrencyType, CurrencyData>(saveData.currencies);
            transactionHistory = new List<CurrencyTransaction>(saveData.transactionHistory);
            activeBonuses = new Dictionary<CurrencyType, List<CurrencyBonus>>(saveData.activeBonuses);
            currencyMetrics = saveData.currencyMetrics;
        }
        else
        {
            // 初始化默认数据
            InitializeCurrencies();
            InitializeCurrencyBonuses();
        }
    }

    /// <summary>
    /// 初始化货币
    /// </summary>
    void InitializeCurrencies()
    {
        currencies.Clear();

        currencies[CurrencyType.SoftCurrency] = new CurrencyData(
            CurrencyType.SoftCurrency, startingSoftCurrency, maxSoftCurrency);

        currencies[CurrencyType.HardCurrency] = new CurrencyData(
            CurrencyType.HardCurrency, startingHardCurrency, maxHardCurrency);

        currencies[CurrencyType.Tokens] = new CurrencyData(
            CurrencyType.Tokens, startingTokens, maxTokens);

        currencies[CurrencyType.EventCurrency] = new CurrencyData(
            CurrencyType.EventCurrency, 0, 10000);

        currencies[CurrencyType.SeasonalCurrency] = new CurrencyData(
            CurrencyType.SeasonalCurrency, 0, 5000);

        if (enableDebugMode)
        {
            Debug.Log("货币系统初始化完成");
        }
    }

    /// <summary>
    /// 初始化货币奖励
    /// </summary>
    void InitializeCurrencyBonuses()
    {
        foreach (CurrencyType type in System.Enum.GetValues<CurrencyType>())
        {
            activeBonuses[type] = new List<CurrencyBonus>();
        }
    }

    /// <summary>
    /// 设置事件监听器
    /// </summary>
    void SetupEventListeners()
    {
        // 游戏事件
        VictoryConditionSystem.OnGameEnded += OnGameEnded;
        AchievementSystem.OnAchievementUnlocked += OnAchievementUnlocked;

        // 经济事件
        EconomySystem.OnTransactionCompleted += OnEconomyTransaction;
    }

    /// <summary>
    /// 货币更新循环
    /// </summary>
    IEnumerator CurrencyUpdateLoop()
    {
        while (true)
        {
            if (enableCurrencySystem)
            {
                UpdateCurrencyGeneration();
                UpdateCurrencyBonuses();
                UpdateCurrencyMetrics();
                EventManager.Trigger(GameEvents.CurrencyUpdated);
            }

            yield return new WaitForSeconds(currencyUpdateInterval);
        }
    }

    /// <summary>
    /// 更新货币生成
    /// </summary>
    void UpdateCurrencyGeneration()
    {
        foreach (CurrencyGenerator generator in currencyGenerators)
        {
            if (generator.isActive)
            {
                float generationAmount = generator.generationRate * currencyUpdateInterval;
                AddCurrency(generator.currencyType, Mathf.RoundToInt(generationAmount));
            }
        }
    }

    /// <summary>
    /// 更新货币奖励
    /// </summary>
    void UpdateCurrencyBonuses()
    {
        foreach (var kvp in activeBonuses)
        {
            CurrencyType currencyType = kvp.Key;
            List<CurrencyBonus> bonuses = kvp.Value;

            for (int i = bonuses.Count - 1; i >= 0; i--)
            {
                CurrencyBonus bonus = bonuses[i];
                bonus.remainingTime -= currencyUpdateInterval;

                if (bonus.remainingTime <= 0)
                {
                    bonuses.RemoveAt(i);
                    if (enableDebugMode)
                    {
                        Debug.Log($"货币奖励到期: {currencyType} {bonus.bonusType}");
                    }
                }
            }
        }
    }

    /// <summary>
    /// 更新货币指标
    /// </summary>
    void UpdateCurrencyMetrics()
    {
        currencyMetrics.totalEarned = 0;
        currencyMetrics.totalSpent = 0;

        foreach (CurrencyTransaction transaction in transactionHistory)
        {
            if (transaction.amount > 0)
            {
                currencyMetrics.totalEarned += transaction.amount;
            }
            else
            {
                currencyMetrics.totalSpent += Mathf.Abs(transaction.amount);
            }
        }

        currencyMetrics.netGain = currencyMetrics.totalEarned - currencyMetrics.totalSpent;
    }

    /// <summary>
    /// 获取货币数量
    /// </summary>
    public int GetCurrencyAmount(CurrencyType currencyType)
    {
        if (currencies.ContainsKey(currencyType))
        {
            return currencies[currencyType].amount;
        }
        return 0;
    }

    /// <summary>
    /// 获取货币容量
    /// </summary>
    public int GetCurrencyCapacity(CurrencyType currencyType)
    {
        if (currencies.ContainsKey(currencyType))
        {
            return currencies[currencyType].capacity;
        }
        return 0;
    }

    /// <summary>
    /// 添加货币
    /// </summary>
    public bool AddCurrency(CurrencyType currencyType, int amount)
    {
        if (!currencies.ContainsKey(currencyType) || amount <= 0)
        {
            return false;
        }

        CurrencyData currency = currencies[currencyType];
        int oldAmount = currency.amount;

        // 应用奖励倍率
        float bonusMultiplier = GetTotalBonusMultiplier(currencyType);
        int actualAmount = Mathf.RoundToInt(amount * bonusMultiplier);

        currency.amount = Mathf.Min(currency.amount + actualAmount, currency.capacity);
        int actualAdded = currency.amount - oldAmount;

        if (actualAdded > 0)
        {
            EventManager.Trigger(GameEvents.CurrencyChanged, currencyType, currency.amount);

            // 记录交易
            CurrencyTransaction transaction = new CurrencyTransaction
            {
                currencyType = currencyType,
                amount = actualAdded,
                timestamp = Time.time,
                description = $"获得货币: {currencyType}",
                transactionType = TransactionType.Earned
            };
            transactionHistory.Add(transaction);
            EventManager.Trigger(GameEvents.CurrencyTransactionCompleted, transaction);

            if (enableDebugMode)
            {
                Debug.Log($"添加货币: {currencyType} +{actualAdded} (奖励倍率: {bonusMultiplier}), 当前: {currency.amount}/{currency.capacity}");
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 移除货币
    /// </summary>
    public bool RemoveCurrency(CurrencyType currencyType, int amount)
    {
        if (!currencies.ContainsKey(currencyType) || amount <= 0)
        {
            return false;
        }

        CurrencyData currency = currencies[currencyType];
        if (currency.amount < amount)
        {
            return false; // 货币不足
        }

        currency.amount -= amount;

        EventManager.Trigger(GameEvents.CurrencyChanged, currencyType, currency.amount);

        // 记录交易
        CurrencyTransaction transaction = new CurrencyTransaction
        {
            currencyType = currencyType,
            amount = -amount,
            timestamp = Time.time,
            description = $"消耗货币: {currencyType}",
            transactionType = TransactionType.Spent
        };
        transactionHistory.Add(transaction);
        EventManager.Trigger(GameEvents.CurrencyTransactionCompleted, transaction);

        if (enableDebugMode)
        {
            Debug.Log($"移除货币: {currencyType} -{amount}, 当前: {currency.amount}/{currency.capacity}");
        }

        return true;
    }

    /// <summary>
    /// 检查货币是否足够
    /// </summary>
    public bool HasEnoughCurrency(CurrencyType currencyType, int amount)
    {
        return GetCurrencyAmount(currencyType) >= amount;
    }

    /// <summary>
    /// 检查多种货币是否足够
    /// </summary>
    public bool HasEnoughCurrencies(Dictionary<CurrencyType, int> requiredCurrencies)
    {
        foreach (var kvp in requiredCurrencies)
        {
            if (!HasEnoughCurrency(kvp.Key, kvp.Value))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 消耗多种货币
    /// </summary>
    public bool ConsumeCurrencies(Dictionary<CurrencyType, int> currencyCosts)
    {
        if (!HasEnoughCurrencies(currencyCosts))
        {
            return false;
        }

        foreach (var kvp in currencyCosts)
        {
            RemoveCurrency(kvp.Key, kvp.Value);
        }

        return true;
    }

    /// <summary>
    /// 获取总奖励倍率
    /// </summary>
    float GetTotalBonusMultiplier(CurrencyType currencyType)
    {
        if (!activeBonuses.ContainsKey(currencyType))
        {
            return 1f;
        }

        float totalMultiplier = 1f;
        foreach (CurrencyBonus bonus in activeBonuses[currencyType])
        {
            totalMultiplier *= bonus.multiplier;
        }

        return totalMultiplier;
    }

    /// <summary>
    /// 添加货币奖励
    /// </summary>
    public void AddCurrencyBonus(CurrencyType currencyType, CurrencyBonus bonus)
    {
        if (!activeBonuses.ContainsKey(currencyType))
        {
            activeBonuses[currencyType] = new List<CurrencyBonus>();
        }

        activeBonuses[currencyType].Add(bonus);

        if (enableDebugMode)
        {
            Debug.Log($"添加货币奖励: {currencyType} 倍率:{bonus.multiplier} 持续时间:{bonus.remainingTime}");
        }
    }

    /// <summary>
    /// 注册货币生成器
    /// </summary>
    public void RegisterCurrencyGenerator(CurrencyGenerator generator)
    {
        if (!currencyGenerators.Contains(generator))
        {
            currencyGenerators.Add(generator);

            if (enableDebugMode)
            {
                Debug.Log($"注册货币生成器: {generator.currencyType} 生成率:{generator.generationRate}");
            }
        }
    }

    /// <summary>
    /// 注销货币生成器
    /// </summary>
    public void UnregisterCurrencyGenerator(CurrencyGenerator generator)
    {
        currencyGenerators.Remove(generator);

        if (enableDebugMode)
        {
            Debug.Log($"注销货币生成器: {generator.currencyType}");
        }
    }

    /// <summary>
    /// 增加货币容量
    /// </summary>
    public void IncreaseCurrencyCapacity(CurrencyType currencyType, int amount)
    {
        if (currencies.ContainsKey(currencyType))
        {
            currencies[currencyType].capacity += amount;

            if (enableDebugMode)
            {
                Debug.Log($"增加货币容量: {currencyType} +{amount}, 新容量: {currencies[currencyType].capacity}");
            }
        }
    }

    /// <summary>
    /// 货币转换
    /// </summary>
    public bool ConvertCurrency(CurrencyType fromType, CurrencyType toType, int fromAmount, float conversionRate)
    {
        if (!HasEnoughCurrency(fromType, fromAmount))
        {
            return false;
        }

        int toAmount = Mathf.RoundToInt(fromAmount * conversionRate);

        if (RemoveCurrency(fromType, fromAmount))
        {
            AddCurrency(toType, toAmount);

            // 记录转换交易
            CurrencyTransaction transaction = new CurrencyTransaction
            {
                currencyType = fromType,
                amount = -fromAmount,
                timestamp = Time.time,
                description = $"货币转换: {fromType} -> {toType} ({conversionRate})",
                transactionType = TransactionType.Converted
            };
            transactionHistory.Add(transaction);

            if (enableDebugMode)
            {
                Debug.Log($"货币转换: {fromAmount} {fromType} -> {toAmount} {toType}");
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 获取货币指标
    /// </summary>
    public CurrencyMetrics GetCurrencyMetrics()
    {
        return currencyMetrics;
    }

    /// <summary>
    /// 获取交易历史
    /// </summary>
    public List<CurrencyTransaction> GetTransactionHistory(int maxEntries = 100)
    {
        int startIndex = Mathf.Max(0, transactionHistory.Count - maxEntries);
        return transactionHistory.GetRange(startIndex, transactionHistory.Count - startIndex);
    }

    /// <summary>
    /// 获取活跃奖励
    /// </summary>
    public List<CurrencyBonus> GetActiveBonuses(CurrencyType currencyType)
    {
        if (activeBonuses.ContainsKey(currencyType))
        {
            return new List<CurrencyBonus>(activeBonuses[currencyType]);
        }
        return new List<CurrencyBonus>();
    }

    /// <summary>
    /// 重置货币系统
    /// </summary>
    public void ResetCurrencySystem()
    {
        InitializeCurrencies();
        InitializeCurrencyBonuses();
        currencyGenerators.Clear();
        transactionHistory.Clear();
        currencyMetrics = new CurrencyMetrics();

        if (enableDebugMode)
        {
            Debug.Log("货币系统重置");
        }
    }

    // 事件处理方法
    void OnGameEnded(GameResult result, VictoryConditionType condition)
    {
        // 游戏结束奖励
        int rewardAmount = result == GameResult.PlayerVictory ? 500 : 200;
        AddCurrency(CurrencyType.SoftCurrency, rewardAmount);

        if (enableDebugMode)
        {
            Debug.Log($"游戏结束奖励: {rewardAmount} 软货币");
        }
    }

    void OnAchievementUnlocked(Achievement achievement)
    {
        // 成就解锁奖励
        int rewardAmount = achievement.rewardAmount;
        AddCurrency(CurrencyType.Tokens, rewardAmount);

        if (enableDebugMode)
        {
            Debug.Log($"成就奖励: {rewardAmount} 代币");
        }
    }

    void OnEconomyTransaction(EconomyTransaction transaction)
    {
        // 将经济交易转换为货币交易
        if (transaction.resourceType == ResourceType.Gold)
        {
            if (transaction.type == TransactionType.Income)
            {
                AddCurrency(CurrencyType.SoftCurrency, transaction.amount);
            }
        }
    }
}

// 货币类型枚举
public enum CurrencyType
{
    SoftCurrency,      // 软货币（金币）
    HardCurrency,      // 硬货币（钻石）
    Tokens,           // 代币
    EventCurrency,    // 活动货币
    SeasonalCurrency  // 季节货币
}

// 交易类型枚举
public enum TransactionType
{
    Earned,
    Spent,
    Converted,
    Rewarded
}

// 货币数据类
[System.Serializable]
public class CurrencyData
{
    public CurrencyType type;
    public int amount;
    public int capacity;

    public CurrencyData(CurrencyType type, int amount, int capacity)
    {
        this.type = type;
        this.amount = amount;
        this.capacity = capacity;
    }
}

// 货币生成器接口
public interface CurrencyGenerator
{
    CurrencyType currencyType { get; }
    float generationRate { get; set; }
    bool isActive { get; set; }
}

// 货币奖励类
[System.Serializable]
public class CurrencyBonus
{
    public string bonusId;
    public CurrencyBonusType bonusType;
    public float multiplier;
    public float remainingTime;
    public string source;
}

// 货币交易类
[System.Serializable]
public class CurrencyTransaction
{
    public CurrencyType currencyType;
    public int amount;
    public float timestamp;
    public string description;
    public TransactionType transactionType;
}

// 货币指标类
[System.Serializable]
public class CurrencyMetrics
{
    public float totalEarned;
    public float totalSpent;
    public float netGain;
    public float earningRate;
    public float spendingRate;
}

// 货币奖励类型枚举
public enum CurrencyBonusType
{
    Multiplier,
    Boost,
    EventBonus,
    SeasonalBonus
}
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 战术卡牌系统
/// 管理卡牌收集、卡组构建、对战和卡牌效果
/// </summary>
public class CardSystem : MonoBehaviour
{
    [Header("卡牌系统配置")]
    public bool enableCardSystem = true;
    public bool enableDebugMode = false;
    public float cardUpdateInterval = 1f; // 卡牌更新间隔（秒）

    [Header("卡牌收集配置")]
    public int maxCardCollection = 1000;
    public int cardsPerPack = 5;
    public int maxDeckSize = 30;
    public int minDeckSize = 20;

    [Header("卡牌对战配置")]
    public int maxHandSize = 7;
    public int startingHandSize = 5;
    public int maxMana = 10;
    public float turnTimeLimit = 60f; // 回合时间限制（秒）

    // 单例模式
    private static CardSystem _instance;
    public static CardSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<CardSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("CardSystem");
                    _instance = go.AddComponent<CardSystem>();
                }
            }
            return _instance;
        }
    }

    // 卡牌数据
    private List<Card> cardCollection = new List<Card>();
    private Dictionary<CardRarity, List<Card>> cardsByRarity = new Dictionary<CardRarity, List<Card>>();
    private List<Deck> playerDecks = new List<Deck>();
    private List<CardPack> availablePacks = new List<CardPack>();

    // 对战数据
    private CardBattle currentBattle = null;
    private List<CardEffect> activeEffects = new List<CardEffect>();

    // 卡牌统计
    private CardStatistics cardStats = new CardStatistics();

    // 事件系统
    public static System.Action<Card> OnCardCollected;
    public static System.Action<Deck> OnDeckCreated;
    public static System.Action<CardBattle> OnBattleStarted;
    public static System.Action<CardBattle> OnBattleEnded;
    public static System.Action<Card, CardEffect> OnCardEffectApplied;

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

        InitializeCardSystem();
    }

    void Start()
    {
        LoadCardData();
        StartCardUpdates();
    }

    void Update()
    {
        if (enableCardSystem)
        {
            UpdateCardSystem();
        }
    }

    /// <summary>
    /// 初始化卡牌系统
    /// </summary>
    void InitializeCardSystem()
    {
        // 初始化卡牌库
        InitializeCardLibrary();

        // 初始化卡包
        InitializeCardPacks();

        // 创建默认卡组
        CreateDefaultDeck();
    }

    /// <summary>
    /// 初始化卡牌库
    /// </summary>
    void InitializeCardLibrary()
    {
        // 单位卡牌
        AddCard(new Card
        {
            id = 1,
            name = "步兵",
            description = "基础地面单位",
            type = CardType.Unit,
            rarity = CardRarity.Common,
            cost = 2,
            unitStats = new UnitCardStats { attack = 10, defense = 5, health = 50, speed = 5 },
            effects = new List<CardEffect> { new CardEffect { type = EffectType.SummonUnit, value = 1 } }
        });

        AddCard(new Card
        {
            id = 2,
            name = "弓箭手",
            description = "远程攻击单位",
            type = CardType.Unit,
            rarity = CardRarity.Common,
            cost = 3,
            unitStats = new UnitCardStats { attack = 15, defense = 3, health = 40, speed = 4, range = 8 },
            effects = new List<CardEffect> { new CardEffect { type = EffectType.SummonUnit, value = 1 } }
        });

        AddCard(new Card
        {
            id = 3,
            name = "骑士",
            description = "重型近战单位",
            type = CardType.Unit,
            rarity = CardRarity.Uncommon,
            cost = 5,
            unitStats = new UnitCardStats { attack = 25, defense = 15, health = 80, speed = 6 },
            effects = new List<CardEffect> { new CardEffect { type = EffectType.SummonUnit, value = 1 } }
        });

        // 建筑卡牌
        AddCard(new Card
        {
            id = 4,
            name = "箭塔",
            description = "自动攻击附近敌人的防御塔",
            type = CardType.Building,
            rarity = CardRarity.Common,
            cost = 4,
            buildingStats = new BuildingCardStats { attack = 20, defense = 10, health = 100, range = 10 },
            effects = new List<CardEffect> { new CardEffect { type = EffectType.BuildStructure, value = 1 } }
        });

        AddCard(new Card
        {
            id = 5,
            name = "兵营",
            description = "生产单位的建筑",
            type = CardType.Building,
            rarity = CardRarity.Uncommon,
            cost = 6,
            buildingStats = new BuildingCardStats { defense = 20, health = 150, productionRate = 1 },
            effects = new List<CardEffect> { new CardEffect { type = EffectType.BuildStructure, value = 1 } }
        });

        // 战术卡牌
        AddCard(new Card
        {
            id = 6,
            name = "冲锋",
            description = "增加所有单位的移动速度",
            type = CardType.Tactic,
            rarity = CardRarity.Common,
            cost = 3,
            effects = new List<CardEffect>
            {
                new CardEffect { type = EffectType.BuffMoveSpeed, value = 0.5f, duration = 10f }
            }
        });

        AddCard(new Card
        {
            id = 7,
            name = "火球术",
            description = "对区域造成伤害",
            type = CardType.Spell,
            rarity = CardRarity.Uncommon,
            cost = 4,
            effects = new List<CardEffect>
            {
                new CardEffect { type = EffectType.AreaDamage, value = 50f, range = 5f }
            }
        });

        AddCard(new Card
        {
            id = 8,
            name = "资源增幅",
            description = "临时增加资源获取",
            type = CardType.Economy,
            rarity = CardRarity.Rare,
            cost = 2,
            effects = new List<CardEffect>
            {
                new CardEffect { type = EffectType.ResourceBoost, value = 2f, duration = 30f }
            }
        });
    }

    /// <summary>
    /// 添加卡牌到库中
    /// </summary>
    void AddCard(Card card)
    {
        cardCollection.Add(card);

        if (!cardsByRarity.ContainsKey(card.rarity))
        {
            cardsByRarity[card.rarity] = new List<Card>();
        }
        cardsByRarity[card.rarity].Add(card);
    }

    /// <summary>
    /// 初始化卡包
    /// </summary>
    void InitializeCardPacks()
    {
        availablePacks.Add(new CardPack
        {
            id = 1,
            name = "新手卡包",
            description = "包含基础卡牌的入门卡包",
            cost = 100,
            rarityDistribution = new Dictionary<CardRarity, float>
            {
                { CardRarity.Common, 0.7f },
                { CardRarity.Uncommon, 0.25f },
                { CardRarity.Rare, 0.05f }
            }
        });

        availablePacks.Add(new CardPack
        {
            id = 2,
            name = "精英卡包",
            description = "包含高级卡牌的精英卡包",
            cost = 500,
            rarityDistribution = new Dictionary<CardRarity, float>
            {
                { CardRarity.Common, 0.4f },
                { CardRarity.Uncommon, 0.4f },
                { CardRarity.Rare, 0.15f },
                { CardRarity.Epic, 0.05f }
            }
        });
    }

    /// <summary>
    /// 创建默认卡组
    /// </summary>
    void CreateDefaultDeck()
    {
        Deck defaultDeck = new Deck
        {
            id = 1,
            name = "默认卡组",
            cards = new List<Card>(),
            isActive = true
        };

        // 添加一些基础卡牌到默认卡组
        var basicCards = cardCollection.Where(c => c.rarity == CardRarity.Common).Take(20).ToList();
        defaultDeck.cards.AddRange(basicCards);

        playerDecks.Add(defaultDeck);
        OnDeckCreated?.Invoke(defaultDeck);
    }

    /// <summary>
    /// 开包获得卡牌
    /// </summary>
    public List<Card> OpenPack(int packId)
    {
        CardPack pack = availablePacks.Find(p => p.id == packId);
        if (pack == null)
        {
            return new List<Card>();
        }

        List<Card> newCards = new List<Card>();

        for (int i = 0; i < cardsPerPack; i++)
        {
            Card newCard = DrawCardFromPack(pack);
            if (newCard != null)
            {
                cardCollection.Add(newCard);
                newCards.Add(newCard);
                OnCardCollected?.Invoke(newCard);
            }
        }

        return newCards;
    }

    /// <summary>
    /// 从卡包中抽取一张卡牌
    /// </summary>
    Card DrawCardFromPack(CardPack pack)
    {
        float random = Random.value;
        float cumulative = 0f;

        foreach (var rarityPair in pack.rarityDistribution)
        {
            cumulative += rarityPair.Value;
            if (random <= cumulative)
            {
                var cardsOfRarity = cardsByRarity[rarityPair.Key];
                if (cardsOfRarity.Count > 0)
                {
                    return cardsOfRarity[Random.Range(0, cardsOfRarity.Count)];
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 创建新卡组
    /// </summary>
    public Deck CreateDeck(string name, List<int> cardIds)
    {
        if (cardIds.Count < minDeckSize || cardIds.Count > maxDeckSize)
        {
            return null;
        }

        Deck newDeck = new Deck
        {
            id = GenerateDeckId(),
            name = name,
            cards = cardIds.Select(id => cardCollection.Find(c => c.id == id)).Where(c => c != null).ToList(),
            isActive = false
        };

        playerDecks.Add(newDeck);
        OnDeckCreated?.Invoke(newDeck);

        return newDeck;
    }

    /// <summary>
    /// 开始卡牌对战
    /// </summary>
    public CardBattle StartBattle(int deckId, int opponentDeckId)
    {
        Deck playerDeck = playerDecks.Find(d => d.id == deckId);
        Deck opponentDeck = playerDecks.Find(d => d.id == opponentDeckId);

        if (playerDeck == null || opponentDeck == null)
        {
            return null;
        }

        currentBattle = new CardBattle
        {
            id = GenerateBattleId(),
            playerDeck = playerDeck,
            opponentDeck = opponentDeck,
            playerHand = new List<Card>(),
            opponentHand = new List<Card>(),
            playerMana = 0,
            opponentMana = 0,
            currentTurn = 0,
            isPlayerTurn = true,
            battleState = BattleState.Preparing
        };

        // 初始化手牌
        InitializeHand(currentBattle.playerHand, playerDeck);
        InitializeHand(currentBattle.opponentHand, opponentDeck);

        currentBattle.battleState = BattleState.Ongoing;
        OnBattleStarted?.Invoke(currentBattle);

        return currentBattle;
    }

    /// <summary>
    /// 初始化手牌
    /// </summary>
    void InitializeHand(List<Card> hand, Deck deck)
    {
        List<Card> deckCopy = new List<Card>(deck.cards);
        for (int i = 0; i < startingHandSize && deckCopy.Count > 0; i++)
        {
            int randomIndex = Random.Range(0, deckCopy.Count);
            hand.Add(deckCopy[randomIndex]);
            deckCopy.RemoveAt(randomIndex);
        }
    }

    /// <summary>
    /// 打出卡牌
    /// </summary>
    public bool PlayCard(int cardId, Vector3 targetPosition)
    {
        if (currentBattle == null || !currentBattle.isPlayerTurn)
        {
            return false;
        }

        Card card = currentBattle.playerHand.Find(c => c.id == cardId);
        if (card == null || currentBattle.playerMana < card.cost)
        {
            return false;
        }

        // 移除手牌
        currentBattle.playerHand.Remove(card);
        currentBattle.playerMana -= card.cost;

        // 应用卡牌效果
        ApplyCardEffects(card, targetPosition);

        // 抽牌
        DrawCard(currentBattle.playerHand, currentBattle.playerDeck);

        return true;
    }

    /// <summary>
    /// 应用卡牌效果
    /// </summary>
    void ApplyCardEffects(Card card, Vector3 targetPosition)
    {
        foreach (CardEffect effect in card.effects)
        {
            ApplyCardEffect(effect, targetPosition);
            OnCardEffectApplied?.Invoke(card, effect);
        }
    }

    /// <summary>
    /// 应用单个卡牌效果
    /// </summary>
    void ApplyCardEffect(CardEffect effect, Vector3 targetPosition)
    {
        switch (effect.type)
        {
            case EffectType.SummonUnit:
                // 召唤单位
                SummonUnitAtPosition(targetPosition, effect.value);
                break;
            case EffectType.BuildStructure:
                // 建造建筑
                BuildStructureAtPosition(targetPosition, effect.value);
                break;
            case EffectType.AreaDamage:
                // 区域伤害
                DealAreaDamage(targetPosition, effect.value, effect.range);
                break;
            case EffectType.BuffMoveSpeed:
                // 增益移动速度
                BuffUnitsInRange(targetPosition, effect.range, EffectType.BuffMoveSpeed, effect.value, effect.duration);
                break;
            case EffectType.ResourceBoost:
                // 资源增幅
                BoostResources(effect.value, effect.duration);
                break;
        }

        activeEffects.Add(effect);
    }

    /// <summary>
    /// 抽牌
    /// </summary>
    void DrawCard(List<Card> hand, Deck deck)
    {
        if (hand.Count >= maxHandSize || deck.cards.Count == 0)
        {
            return;
        }

        int randomIndex = Random.Range(0, deck.cards.Count);
        hand.Add(deck.cards[randomIndex]);
    }

    /// <summary>
    /// 结束回合
    /// </summary>
    public void EndTurn()
    {
        if (currentBattle == null)
        {
            return;
        }

        currentBattle.isPlayerTurn = !currentBattle.isPlayerTurn;
        currentBattle.currentTurn++;

        // 增加法力值
        if (currentBattle.isPlayerTurn)
        {
            currentBattle.playerMana = Mathf.Min(currentBattle.playerMana + 1, maxMana);
        }
        else
        {
            currentBattle.opponentMana = Mathf.Min(currentBattle.opponentMana + 1, maxMana);
        }

        // AI回合
        if (!currentBattle.isPlayerTurn)
        {
            StartCoroutine(AITurn());
        }
    }

    /// <summary>
    /// AI回合
    /// </summary>
    System.Collections.IEnumerator AITurn()
    {
        yield return new WaitForSeconds(1f); // AI思考时间

        // 简单的AI逻辑：随机打出一张牌
        if (currentBattle.opponentHand.Count > 0)
        {
            Card cardToPlay = currentBattle.opponentHand[Random.Range(0, currentBattle.opponentHand.Count)];
            if (currentBattle.opponentMana >= cardToPlay.cost)
            {
                Vector3 randomPosition = new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
                PlayCard(cardToPlay.id, randomPosition);
            }
        }

        yield return new WaitForSeconds(1f);
        EndTurn();
    }

    /// <summary>
    /// 结束对战
    /// </summary>
    public void EndBattle(BattleResult result)
    {
        if (currentBattle == null)
        {
            return;
        }

        currentBattle.result = result;
        currentBattle.battleState = BattleState.Finished;

        OnBattleEnded?.Invoke(currentBattle);

        // 清理对战数据
        activeEffects.Clear();
        currentBattle = null;
    }

    // 辅助方法（简化实现）
    void SummonUnitAtPosition(Vector3 position, float value) { }
    void BuildStructureAtPosition(Vector3 position, float value) { }
    void DealAreaDamage(Vector3 position, float damage, float range) { }
    void BuffUnitsInRange(Vector3 position, float range, EffectType effectType, float value, float duration) { }
    void BoostResources(float multiplier, float duration) { }

    /// <summary>
    /// 生成卡组ID
    /// </summary>
    int GenerateDeckId()
    {
        return playerDecks.Count > 0 ? playerDecks.Max(d => d.id) + 1 : 1;
    }

    /// <summary>
    /// 生成对战ID
    /// </summary>
    int GenerateBattleId()
    {
        return Random.Range(1000, 9999);
    }

    /// <summary>
    /// 更新卡牌系统
    /// </summary>
    void UpdateCardSystem()
    {
        // 更新活跃效果
        UpdateActiveEffects();

        // 更新当前对战
        if (currentBattle != null)
        {
            UpdateBattle();
        }
    }

    /// <summary>
    /// 更新活跃效果
    /// </summary>
    void UpdateActiveEffects()
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            CardEffect effect = activeEffects[i];
            if (effect.duration > 0)
            {
                effect.duration -= Time.deltaTime;
                if (effect.duration <= 0)
                {
                    activeEffects.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>
    /// 更新对战
    /// </summary>
    void UpdateBattle()
    {
        // 检查胜利条件
        if (currentBattle.battleState == BattleState.Ongoing)
        {
            // 简化胜利条件检查
            if (currentBattle.currentTurn > 50) // 回合数限制
            {
                EndBattle(BattleResult.Draw);
            }
        }
    }

    /// <summary>
    /// 获取卡牌收藏
    /// </summary>
    public List<Card> GetCardCollection()
    {
        return new List<Card>(cardCollection);
    }

    /// <summary>
    /// 获取玩家卡组
    /// </summary>
    public List<Deck> GetPlayerDecks()
    {
        return new List<Deck>(playerDecks);
    }

    /// <summary>
    /// 获取当前对战
    /// </summary>
    public CardBattle GetCurrentBattle()
    {
        return currentBattle;
    }

    /// <summary>
    /// 加载卡牌数据
    /// </summary>
    private void LoadCardData()
    {
        // 从PlayerPrefs或文件加载卡牌数据
        // 这里是简化实现
    }

    /// <summary>
    /// 保存卡牌数据
    /// </summary>
    private void SaveCardData()
    {
        // 保存卡牌数据到PlayerPrefs或文件
        // 这里是简化实现
    }

    /// <summary>
    /// 开始卡牌更新
    /// </summary>
    private void StartCardUpdates()
    {
        InvokeRepeating("UpdateCardSystem", 0f, cardUpdateInterval);
    }
}

// 卡牌相关数据结构
[System.Serializable]
public class Card
{
    public int id;
    public string name;
    public string description;
    public CardType type;
    public CardRarity rarity;
    public int cost;
    public UnitCardStats unitStats;
    public BuildingCardStats buildingStats;
    public List<CardEffect> effects;
}

[System.Serializable]
public class UnitCardStats
{
    public float attack;
    public float defense;
    public float health;
    public float speed;
    public float range;
}

[System.Serializable]
public class BuildingCardStats
{
    public float attack;
    public float defense;
    public float health;
    public float range;
    public float productionRate;
}

[System.Serializable]
public class CardEffect
{
    public EffectType type;
    public float value;
    public float range;
    public float duration;
}

[System.Serializable]
public class Deck
{
    public int id;
    public string name;
    public List<Card> cards;
    public bool isActive;
}

[System.Serializable]
public class CardPack
{
    public int id;
    public string name;
    public string description;
    public int cost;
    public Dictionary<CardRarity, float> rarityDistribution;
}

[System.Serializable]
public class CardBattle
{
    public int id;
    public Deck playerDeck;
    public Deck opponentDeck;
    public List<Card> playerHand;
    public List<Card> opponentHand;
    public int playerMana;
    public int opponentMana;
    public int currentTurn;
    public bool isPlayerTurn;
    public BattleState battleState;
    public BattleResult result;
}

[System.Serializable]
public class CardStatistics
{
    public int totalCardsCollected;
    public int totalBattlesPlayed;
    public int totalBattlesWon;
    public int totalPacksOpened;
}

// 枚举定义
public enum CardType
{
    Unit,
    Building,
    Spell,
    Tactic,
    Economy
}

public enum CardRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

public enum EffectType
{
    SummonUnit,
    BuildStructure,
    AreaDamage,
    BuffMoveSpeed,
    ResourceBoost,
    Heal,
    Shield,
    DrawCard
}

public enum BattleState
{
    Preparing,
    Ongoing,
    Finished
}

public enum BattleResult
{
    Victory,
    Defeat,
    Draw
}
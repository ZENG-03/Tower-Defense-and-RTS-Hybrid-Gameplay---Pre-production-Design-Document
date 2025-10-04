using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;

/// <summary>
/// GameManager系统集成测试
/// </summary>
public class GameManagerIntegrationTests
{
    private GameObject gameManagerObject;
    private GameManager gameManager;

    [SetUp]
    public void Setup()
    {
        // 创建GameManager实例
        gameManagerObject = new GameObject("GameManager");
        gameManager = gameManagerObject.AddComponent<GameManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (gameManagerObject != null)
        {
            Object.DestroyImmediate(gameManagerObject);
        }
    }

    [Test]
    public void GameManager_InitializeManagers_AllSystemsCreated()
    {
        // 调用私有方法InitializeManagers（通过反射）
        var method = typeof(GameManager).GetMethod("InitializeManagers",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method.Invoke(gameManager, null);

        // 验证所有系统都被创建
        Assert.IsNotNull(gameManager.heroSystem, "HeroSystem should be initialized");
        Assert.IsNotNull(gameManager.cardSystem, "CardSystem should be initialized");
        Assert.IsNotNull(gameManager.pvpSystem, "PVPSystem should be initialized");
        Assert.IsNotNull(gameManager.abTestFramework, "ABTestFramework should be initialized");
        Assert.IsNotNull(gameManager.accessibilityManager, "AccessibilityManager should be initialized");
        Assert.IsNotNull(gameManager.economySystem, "EconomySystem should be initialized");
        Assert.IsNotNull(gameManager.shopSystem, "ShopSystem should be initialized");
        Assert.IsNotNull(gameManager.currencySystem, "CurrencySystem should be initialized");
        Assert.IsNotNull(gameManager.questSystem, "QuestSystem should be initialized");
        Assert.IsNotNull(gameManager.socialSystem, "SocialSystem should be initialized");
        Assert.IsNotNull(gameManager.leaderboardSystem, "LeaderboardSystem should be initialized");
        Assert.IsNotNull(gameManager.tutorialSystem, "TutorialSystem should be initialized");
        Assert.IsNotNull(gameManager.saveSystem, "SaveSystem should be initialized");

        // 验证WeatherSystem也被创建
        Assert.IsNotNull(gameManager.weatherSystem, "WeatherSystem should be initialized");
    }

    [Test]
    public void GameManager_Singleton_InstanceCreated()
    {
        // 验证单例模式工作正常
        Assert.IsNotNull(GameManager.Instance, "GameManager singleton instance should exist");
        Assert.AreEqual(gameManager, GameManager.Instance, "Singleton instance should be the created GameManager");
    }
}
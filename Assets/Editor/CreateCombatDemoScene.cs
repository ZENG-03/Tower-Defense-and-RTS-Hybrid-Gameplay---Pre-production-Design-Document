#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using Game.Combat;

public class CreateCombatDemoScene
{
    [MenuItem("Tools/Create Combat Demo Scene")]
    public static void CreateDemo()
    {
        // Create root
        var root = new GameObject("CombatDemoRoot");

        // Create WorldManager
        var wmObj = new GameObject("WorldManager");
        var wm = wmObj.AddComponent<WorldManager>();
        wmObj.transform.parent = root.transform;

        // Create UnifiedAttackSystem
        var uasObj = new GameObject("UnifiedAttackSystem");
        var uas = uasObj.AddComponent<Game.Combat.UnifiedAttackSystem>();
        uasObj.transform.parent = root.transform;

        // Load projectile prefab from Resources (if exists)
        var projPrefab = Resources.Load<GameObject>("ProjectilePrefab");

        // Create Friendly Unit
        var friendly = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        friendly.name = "FriendlyUnit";
        friendly.tag = "Friendly";
        friendly.transform.position = new Vector3(-2, 0, 0);
        var fu = friendly.AddComponent<Game.Combat.Unit>();
        fu.unitId = "friendly_1";
        fu.attackPower = 12f;
        fu.attackRange = 5f;
        fu.attackCooldown = 1f;
        if (projPrefab != null) fu.projectilePrefab = projPrefab;
        friendly.transform.parent = root.transform;

        // Create Enemy Unit
        var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = "EnemyUnit";
        enemy.tag = "Enemy";
        enemy.transform.position = new Vector3(2, 0, 0);
        var eu = enemy.AddComponent<Game.Combat.Unit>();
        eu.unitId = "enemy_1";
        eu.maxHealth = 80f;
        if (projPrefab != null) eu.projectilePrefab = projPrefab;
        enemy.transform.parent = root.transform;

        // Create Building
        var building = GameObject.CreatePrimitive(PrimitiveType.Cube);
        building.name = "DefenseBuilding";
        building.transform.position = new Vector3(0, 0, 4);
        var b = building.AddComponent<Game.Combat.Building>();
        b.buildingId = "tower_1";
        b.attackRange = 6f;
        building.transform.parent = root.transform;

        // Select root
        Selection.activeGameObject = root;
        Debug.Log("Combat demo scene objects created. Adjust positions, tags, and inspect components to run in Editor Play mode.");
    }
}
#endif

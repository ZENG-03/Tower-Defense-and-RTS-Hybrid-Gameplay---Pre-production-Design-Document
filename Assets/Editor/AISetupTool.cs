// 新增文件: Assets/Editor/AISetupTool.cs
// 说明: Unity 编辑器工具：一键创建示例 GameObjects 用于 AI demo (CombatDetectionSystem, AIStrategyDirector, CapturePointComponent, Enemy AA Unit)

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using TD_RTS.AI;

public static class AISetupTool
{
    [MenuItem("Tools/Setup AI Demo Scene (Create Objects)")]
    public static void CreateAIDemoObjects()
    {
        // Create or find CombatDetectionSystem
        GameObject cdsGo = GameObject.Find("CombatDetectionSystem");
        if (cdsGo == null)
            cdsGo = new GameObject("CombatDetectionSystem");

        var cds = cdsGo.GetComponent<CombatDetectionSystem>();
        if (cds == null) cds = cdsGo.AddComponent<CombatDetectionSystem>();

        // Try find a CombatSystemConfig asset in project
        string[] guids = AssetDatabase.FindAssets("t:CombatSystemConfig");
        if (guids != null && guids.Length > 0)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var cfg = AssetDatabase.LoadAssetAtPath<CombatSystemConfig>(path);
            if (cfg != null)
            {
                cds.combatConfig = cfg;
                Debug.Log($"Assigned CombatSystemConfig from {path} to CombatDetectionSystem.");
            }
        }
        else
        {
            Debug.Log("No CombatSystemConfig asset found in project. You can create one via Assets/Create/Game Config/Combat System Config.");
        }

        // Provide convenience: if no config exists, leave it to user or create via menu Tools/Create Default CombatSystemConfig
        // (see the other menu item below)

        // Ensure CDS uses config grid size when placing objects
        float cellSize = cds != null && cds.gridCellSize > 0 ? cds.gridCellSize : 1f;

        // Create AIStrategyDirector and AIStrategyManager
        GameObject directorGo = GameObject.Find("AIStrategyDirector");
        if (directorGo == null)
            directorGo = new GameObject("AIStrategyDirector");

        var director = directorGo.GetComponent<AIStrategyDirector>();
        if (director == null) director = directorGo.AddComponent<AIStrategyDirector>();

        var manager = directorGo.GetComponent<AIStrategyManager>();
        if (manager == null) manager = directorGo.AddComponent<AIStrategyManager>();

        // Create CapturePointComponent GameObject
        GameObject cpGo = GameObject.Find("CapturePoint_CP1");
        if (cpGo == null) cpGo = new GameObject("CapturePoint_CP1");
        var cpComp = cpGo.GetComponent<CapturePointComponent>();
        if (cpComp == null) cpComp = cpGo.AddComponent<CapturePointComponent>();
        cpComp.tilePosition = new Vector2Int(2, 2);
        cpComp.baseValue = 10f;
        cpComp.allowAirCapture = true;
        cpGo.transform.position = new Vector3(cpComp.tilePosition.x * cellSize, 0f, cpComp.tilePosition.y * cellSize);

        // Create Enemy AA unit
        GameObject aaGo = GameObject.Find("Enemy_AA1");
        if (aaGo == null) aaGo = new GameObject("Enemy_AA1");
        var aa = aaGo.GetComponent<Unit>();
        if (aa == null) aa = aaGo.AddComponent<Unit>();
        aa.teamId = "Enemy";
        aa.canAttackAir = true;
        aa.antiAirPower = 200f; // high value
        aa.worldPosition = cpGo.transform.position;
        aa.transform.position = cpGo.transform.position;

        // Register unit with CDS if available
        if (cds != null)
        {
            cds.RegisterUnit(aa);
            Debug.Log("Registered Enemy_AA1 with CombatDetectionSystem.");
        }

        // Select created objects
        Selection.objects = new Object[] { cdsGo, directorGo, cpGo, aaGo };

        Debug.Log("AI demo objects created/validated in scene.");
    }

    [MenuItem("Tools/Create Default CombatSystemConfig")]
    public static void CreateDefaultCombatSystemConfig()
    {
        // Create folder if missing
        string folder = "Assets/Configs";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "Configs");

        string path = folder + "/DefaultCombatSystemConfig.asset";
        var existing = AssetDatabase.LoadAssetAtPath<CombatSystemConfig>(path);
        if (existing != null)
        {
            Debug.Log("DefaultCombatSystemConfig already exists at " + path);
            Selection.activeObject = existing;
            return;
        }

        var config = ScriptableObject.CreateInstance<CombatSystemConfig>();
        // set recommended defaults
        config.gridCellSize = 1f;
        config.antiAirEvalRadius = 6;
        config.antiAirMaxRawRisk = 100f;

        AssetDatabase.CreateAsset(config, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Created DefaultCombatSystemConfig at " + path + ". You can now assign it to CombatDetectionSystem or run the AI demo setup.");
        Selection.activeObject = config;
    }
}
#endif

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 中立建筑占领系统
/// 管理中立建筑的占领、控制和争夺机制
/// </summary>
public class NeutralBuildingCaptureSystem : MonoBehaviour
{
    [Header("占领系统配置")]
    public bool enableDebugMode = false;
    public bool enableCaptureSystem = true;
    public float captureUpdateInterval = 0.5f; // 占领更新间隔（秒）
    
    [Header("占领参数配置")]
    public float captureRadius = 2f; // 占领半径
    public float captureSpeed = 10f; // 占领速度（每秒）
    public float captureThreshold = 100f; // 占领阈值
    public float neutralDecayRate = 5f; // 中立衰减速度
    
    [Header("争夺配置")]
    public float conflictCaptureSpeed = 5f; // 争夺时的占领速度
    public float conflictThreshold = 50f; // 争夺阈值
    public bool enableCaptureConflict = true;
    
    // 单例模式
    private static NeutralBuildingCaptureSystem _instance;
    public static NeutralBuildingCaptureSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<NeutralBuildingCaptureSystem>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("NeutralBuildingCaptureSystem");
                    _instance = go.AddComponent<NeutralBuildingCaptureSystem>();
                }
            }
            return _instance;
        }
    }
    
    // 占领数据
    private List<NeutralBuilding> neutralBuildings = new List<NeutralBuilding>();
    private Dictionary<Building, CaptureData> captureData = new Dictionary<Building, CaptureData>();
    private float lastCaptureUpdate = 0f;
    
    // 占领统计
    private CaptureStatistics captureStats = new CaptureStatistics();
    
    // 事件系统
    public static System.Action<Building, Team> OnBuildingCaptured;
    public static System.Action<Building, Team, Team> OnBuildingOwnershipChanged;
    public static System.Action<Building, float> OnCaptureProgressUpdated;
    public static System.Action<Building> OnCaptureStarted;
    public static System.Action<Building> OnCaptureCompleted;
    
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
    
    void Update()
    {
        if (!enableCaptureSystem) return;
        
        if (Time.time - lastCaptureUpdate >= captureUpdateInterval)
        {
            UpdateCaptureProgress();
            lastCaptureUpdate = Time.time;
        }
    }
    
    /// <summary>
    /// 更新占领进度
    /// </summary>
    void UpdateCaptureProgress()
    {
        var buildingsToRemove = new List<Building>();
        
        foreach (var kvp in captureData)
        {
            Building building = kvp.Key;
            CaptureData data = kvp.Value;
            
            if (building == null)
            {
                buildingsToRemove.Add(building);
                continue;
            }
            
            UpdateBuildingCapture(building, data);
        }
        
        // 清理无效建筑
        foreach (var building in buildingsToRemove)
        {
            captureData.Remove(building);
        }
        
        // 更新统计
        UpdateCaptureStatistics();
    }
    
    /// <summary>
    /// 更新单个建筑的占领进度
    /// </summary>
    void UpdateBuildingCapture(Building building, CaptureData data)
    {
        // 检查建筑周围的控制单位
        var controllingUnits = GetControllingUnits(building);
        
        if (controllingUnits.Count == 0)
        {
            // 没有控制单位，中立衰减
            DecayNeutralCapture(data);
        }
        else
        {
            // 有控制单位，进行占领
            ProcessCapture(building, data, controllingUnits);
        }
        
        // 检查占领完成
        CheckCaptureCompletion(building, data);
        
        // 通知占领进度更新
        OnCaptureProgressUpdated?.Invoke(building, data.captureProgress);
    }
    
    /// <summary>
    /// 获取控制单位
    /// </summary>
    List<Unit> GetControllingUnits(Building building)
    {
        List<Unit> controllingUnits = new List<Unit>();
        
        // 在占领半径内搜索单位
        Collider[] colliders = Physics.OverlapSphere(building.transform.position, captureRadius);
        
        foreach (var col in colliders)
        {
            Unit unit = col.GetComponent<Unit>();
            if (unit != null && unit.currentHealth > 0)
            {
                controllingUnits.Add(unit);
            }
        }
        
        return controllingUnits;
    }
    
    /// <summary>
    /// 处理占领
    /// </summary>
    void ProcessCapture(Building building, CaptureData data, List<Unit> controllingUnits)
    {
        // 计算控制力量
        var controlForces = CalculateControlForces(controllingUnits);
        
        if (controlForces.Count == 0) return;
        
        // 确定主要控制方
        Team primaryController = GetPrimaryController(controlForces);
        
        // 检查是否有冲突
        bool hasConflict = HasCaptureConflict(controlForces);
        
        if (hasConflict && enableCaptureConflict)
        {
            // 处理争夺
            ProcessCaptureConflict(building, data, controlForces);
        }
        else
        {
            // 正常占领
            ProcessNormalCapture(building, data, primaryController, controlForces);
        }
    }
    
    /// <summary>
    /// 计算控制力量
    /// </summary>
    Dictionary<Team, float> CalculateControlForces(List<Unit> units)
    {
        Dictionary<Team, float> controlForces = new Dictionary<Team, float>();
        
        foreach (var unit in units)
        {
            if (unit == null) continue;
            
            Team team = unit.team;
            float force = GetUnitCaptureForce(unit);
            
            if (controlForces.ContainsKey(team))
            {
                controlForces[team] += force;
            }
            else
            {
                controlForces[team] = force;
            }
        }
        
        return controlForces;
    }
    
    /// <summary>
    /// 获取单位占领力量
    /// </summary>
    float GetUnitCaptureForce(Unit unit)
    {
        // 基础占领力量
        float baseForce = 10f;
        
        // 根据单位类型调整
        switch (unit.unitType)
        {
            case UnitType.Infantry:
                baseForce = 15f; // 步兵占领力量强
                break;
            case UnitType.Engineer:
                baseForce = 20f; // 工程师占领力量最强
                break;
            case UnitType.Tank:
                baseForce = 8f; // 坦克占领力量弱
                break;
            case UnitType.Fighter:
                baseForce = 5f; // 飞行器占领力量最弱
                break;
        }
        
        // 根据血量调整
        float healthRatio = unit.currentHealth / unit.maxHealth;
        baseForce *= healthRatio;
        
        return baseForce;
    }
    
    /// <summary>
    /// 获取主要控制方
    /// </summary>
    Team GetPrimaryController(Dictionary<Team, float> controlForces)
    {
        Team primaryController = Team.Neutral;
        float maxForce = 0f;
        
        foreach (var kvp in controlForces)
        {
            if (kvp.Value > maxForce)
            {
                maxForce = kvp.Value;
                primaryController = kvp.Key;
            }
        }
        
        return primaryController;
    }
    
    /// <summary>
    /// 检查是否有占领冲突
    /// </summary>
    bool HasCaptureConflict(Dictionary<Team, float> controlForces)
    {
        if (controlForces.Count < 2) return false;
        
        // 检查是否有多个阵营的控制力量接近
        var sortedForces = controlForces.OrderByDescending(kvp => kvp.Value).ToList();
        
        if (sortedForces.Count >= 2)
        {
            float primaryForce = sortedForces[0].Value;
            float secondaryForce = sortedForces[1].Value;
            
            // 如果第二强的力量超过第一强的70%，认为有冲突
            return secondaryForce > primaryForce * 0.7f;
        }
        
        return false;
    }
    
    /// <summary>
    /// 处理正常占领
    /// </summary>
    void ProcessNormalCapture(Building building, CaptureData data, Team controller, Dictionary<Team, float> controlForces)
    {
        if (!controlForces.ContainsKey(controller)) return;
        
        float controlForce = controlForces[controller];
        float captureSpeed = this.captureSpeed;
        
        // 根据控制力量调整占领速度
        captureSpeed *= (controlForce / 20f); // 基准力量为20
        
        // 更新占领进度
        if (data.currentOwner != controller)
        {
            // 占领敌方建筑
            data.captureProgress += captureSpeed * Time.deltaTime;
        }
        else
        {
            // 巩固己方建筑
            data.captureProgress = Mathf.Min(data.captureProgress + captureSpeed * Time.deltaTime, captureThreshold);
        }
        
        // 限制进度范围
        data.captureProgress = Mathf.Clamp(data.captureProgress, 0f, captureThreshold);
    }
    
    /// <summary>
    /// 处理占领冲突
    /// </summary>
    void ProcessCaptureConflict(Building building, CaptureData data, Dictionary<Team, float> controlForces)
    {
        // 争夺时占领速度减慢
        float conflictSpeed = conflictCaptureSpeed;
        
        // 计算净控制力量
        var sortedForces = controlForces.OrderByDescending(kvp => kvp.Value).ToList();
        
        if (sortedForces.Count >= 2)
        {
            float primaryForce = sortedForces[0].Value;
            float secondaryForce = sortedForces[1].Value;
            float netForce = primaryForce - secondaryForce;
            
            // 根据净力量调整占领速度
            conflictSpeed *= (netForce / 20f);
            
            // 更新占领进度
            Team primaryController = sortedForces[0].Key;
            
            if (data.currentOwner != primaryController)
            {
                data.captureProgress += conflictSpeed * Time.deltaTime;
            }
            else
            {
                data.captureProgress -= conflictSpeed * Time.deltaTime;
            }
        }
        
        // 限制进度范围
        data.captureProgress = Mathf.Clamp(data.captureProgress, 0f, captureThreshold);
    }
    
    /// <summary>
    /// 中立衰减
    /// </summary>
    void DecayNeutralCapture(CaptureData data)
    {
        // 如果没有控制单位，占领进度向中立衰减
        if (data.currentOwner != Team.Neutral)
        {
            data.captureProgress -= neutralDecayRate * Time.deltaTime;
            data.captureProgress = Mathf.Max(data.captureProgress, 0f);
        }
    }
    
    /// <summary>
    /// 检查占领完成
    /// </summary>
    void CheckCaptureCompletion(Building building, CaptureData data)
    {
        if (data.captureProgress >= captureThreshold)
        {
            // 占领完成
            CompleteCapture(building, data);
        }
        else if (data.captureProgress <= 0f && data.currentOwner != Team.Neutral)
        {
            // 失去控制，回到中立
            LoseCapture(building, data);
        }
    }
    
    /// <summary>
    /// 完成占领
    /// </summary>
    void CompleteCapture(Building building, CaptureData data)
    {
        Team newOwner = data.currentOwner;
        Team oldOwner = building.currentOwner;
        
        // 更新建筑所有权
        building.currentOwner = newOwner;
        data.currentOwner = newOwner;
        data.captureProgress = captureThreshold;
        
        // 应用占领效果
        ApplyCaptureEffects(building, newOwner);
        
        if (enableDebugMode)
        {
            Debug.Log($"建筑 {building.name} 被 {newOwner} 占领");
        }
        
        OnBuildingCaptured?.Invoke(building, newOwner);
        
        if (oldOwner != newOwner)
        {
            OnBuildingOwnershipChanged?.Invoke(building, oldOwner, newOwner);
        }
        
        OnCaptureCompleted?.Invoke(building);
    }
    
    /// <summary>
    /// 失去占领
    /// </summary>
    void LoseCapture(Building building, CaptureData data)
    {
        Team oldOwner = building.currentOwner;
        
        // 回到中立状态
        building.currentOwner = Team.Neutral;
        data.currentOwner = Team.Neutral;
        data.captureProgress = 0f;
        
        if (enableDebugMode)
        {
            Debug.Log($"建筑 {building.name} 失去控制，回到中立状态");
        }
        
        OnBuildingOwnershipChanged?.Invoke(building, oldOwner, Team.Neutral);
    }
    
    /// <summary>
    /// 应用占领效果
    /// </summary>
    void ApplyCaptureEffects(Building building, Team newOwner)
    {
        // 根据建筑类型应用不同效果
        switch (building.buildingType)
        {
            case BuildingType.ResourceDepot:
                ApplyResourceDepotEffects(building, newOwner);
                break;
                
            case BuildingType.PowerPlant:
                ApplyPowerPlantEffects(building, newOwner);
                break;
                
            case BuildingType.Outpost:
                ApplyOutpostEffects(building, newOwner);
                break;
                
            default:
                ApplyDefaultCaptureEffects(building, newOwner);
                break;
        }
    }
    
    /// <summary>
    /// 应用资源库效果
    /// </summary>
    void ApplyResourceDepotEffects(Building building, Team newOwner)
    {
        if (newOwner == Team.Player && DualResourceSystem.Instance != null)
        {
            // 增加玩家资源产出
            DualResourceSystem.Instance.AddGoldIncomeSource($"ResourceDepot_{building.GetInstanceID()}", 50f);
            DualResourceSystem.Instance.AddTechPointIncomeSource($"ResourceDepot_{building.GetInstanceID()}", 10f);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"资源库 {building.name} 被 {newOwner} 占领，增加资源产出");
        }
    }
    
    /// <summary>
    /// 应用发电厂效果
    /// </summary>
    void ApplyPowerPlantEffects(Building building, Team newOwner)
    {
        if (newOwner == Team.Player)
        {
            // 增加电力供应，提高生产效率
            if (UnitProductionSystem.Instance != null)
            {
                UnitProductionSystem.Instance.globalProductionSpeedMultiplier *= 1.1f;
            }
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"发电厂 {building.name} 被 {newOwner} 占领，提高生产效率");
        }
    }
    
    /// <summary>
    /// 应用前哨站效果
    /// </summary>
    void ApplyOutpostEffects(Building building, Team newOwner)
    {
        if (newOwner == Team.Player)
        {
            // 增加视野范围或提供战略优势
            // 这里需要根据实际的视野系统实现
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"前哨站 {building.name} 被 {newOwner} 占领，提供战略优势");
        }
    }
    
    /// <summary>
    /// 应用默认占领效果
    /// </summary>
    void ApplyDefaultCaptureEffects(Building building, Team newOwner)
    {
        // 默认效果：增加控制点数或提供其他优势
        if (enableDebugMode)
        {
            Debug.Log($"建筑 {building.name} 被 {newOwner} 占领，应用默认效果");
        }
    }
    
    /// <summary>
    /// 注册中立建筑
    /// </summary>
    public void RegisterNeutralBuilding(Building building)
    {
        if (building == null) return;
        
        // 创建占领数据
        CaptureData data = new CaptureData
        {
            building = building,
            currentOwner = building.currentOwner,
            captureProgress = 0f,
            lastUpdateTime = Time.time
        };
        
        captureData[building] = data;
        
        // 添加到中立建筑列表
        if (building.currentOwner == Team.Neutral)
        {
            NeutralBuilding neutralBuilding = new NeutralBuilding
            {
                building = building,
                captureValue = GetBuildingCaptureValue(building),
                strategicImportance = GetBuildingStrategicImportance(building)
            };
            
            neutralBuildings.Add(neutralBuilding);
        }
        
        if (enableDebugMode)
        {
            Debug.Log($"注册中立建筑: {building.name}");
        }
    }
    
    /// <summary>
    /// 注销中立建筑
    /// </summary>
    public void UnregisterNeutralBuilding(Building building)
    {
        if (building == null) return;
        
        captureData.Remove(building);
        
        // 从中立建筑列表中移除
        neutralBuildings.RemoveAll(nb => nb.building == building);
        
        if (enableDebugMode)
        {
            Debug.Log($"注销中立建筑: {building.name}");
        }
    }
    
    /// <summary>
    /// 获取建筑占领价值
    /// </summary>
    float GetBuildingCaptureValue(Building building)
    {
        switch (building.buildingType)
        {
            case BuildingType.ResourceDepot:
                return 100f;
            case BuildingType.PowerPlant:
                return 80f;
            case BuildingType.Outpost:
                return 60f;
            default:
                return 40f;
        }
    }
    
    /// <summary>
    /// 获取建筑战略重要性
    /// </summary>
    float GetBuildingStrategicImportance(Building building)
    {
        // 根据位置和类型计算战略重要性
        float importance = 50f; // 基础重要性
        
        // 根据建筑类型调整
        switch (building.buildingType)
        {
            case BuildingType.ResourceDepot:
                importance += 30f;
                break;
            case BuildingType.PowerPlant:
                importance += 25f;
                break;
            case BuildingType.Outpost:
                importance += 20f;
                break;
        }
        
        return importance;
    }
    
    /// <summary>
    /// 更新占领统计
    /// </summary>
    void UpdateCaptureStatistics()
    {
        captureStats.totalNeutralBuildings = neutralBuildings.Count;
        captureStats.playerControlledBuildings = captureData.Count(kvp => kvp.Value.currentOwner == Team.Player);
        captureStats.enemyControlledBuildings = captureData.Count(kvp => kvp.Value.currentOwner == Team.Enemy);
        captureStats.neutralBuildings = captureData.Count(kvp => kvp.Value.currentOwner == Team.Neutral);
        captureStats.activeCaptures = captureData.Count(kvp => kvp.Value.captureProgress > 0f && kvp.Value.captureProgress < captureThreshold);
    }
    
    /// <summary>
    /// 获取建筑占领数据
    /// </summary>
    public CaptureData GetCaptureData(Building building)
    {
        if (captureData.ContainsKey(building))
        {
            return captureData[building];
        }
        
        return null;
    }
    
    /// <summary>
    /// 获取占领进度
    /// </summary>
    public float GetCaptureProgress(Building building)
    {
        var data = GetCaptureData(building);
        if (data == null) return 0f;
        
        return data.captureProgress / captureThreshold;
    }
    
    /// <summary>
    /// 获取中立建筑列表
    /// </summary>
    public List<NeutralBuilding> GetNeutralBuildings()
    {
        return new List<NeutralBuilding>(neutralBuildings);
    }
    
    /// <summary>
    /// 获取占领统计
    /// </summary>
    public CaptureStatistics GetCaptureStatistics()
    {
        return captureStats;
    }
    
    /// <summary>
    /// 强制占领建筑
    /// </summary>
    public void ForceCaptureBuilding(Building building, Team newOwner)
    {
        if (building == null) return;
        
        if (!captureData.ContainsKey(building))
        {
            RegisterNeutralBuilding(building);
        }
        
        var data = captureData[building];
        data.currentOwner = newOwner;
        data.captureProgress = captureThreshold;
        
        CompleteCapture(building, data);
        
        if (enableDebugMode)
        {
            Debug.Log($"强制占领建筑: {building.name} -> {newOwner}");
        }
    }
    
    /// <summary>
    /// 重置占领系统
    /// </summary>
    public void ResetCaptureSystem()
    {
        captureData.Clear();
        neutralBuildings.Clear();
        
        if (enableDebugMode)
        {
            Debug.Log("占领系统重置");
        }
    }
}

/// <summary>
/// 占领数据
/// </summary>
[System.Serializable]
public class CaptureData
{
    public Building building;
    public Team currentOwner;
    public float captureProgress;
    public float lastUpdateTime;
}

/// <summary>
/// 中立建筑
/// </summary>
[System.Serializable]
public class NeutralBuilding
{
    public Building building;
    public float captureValue;
    public float strategicImportance;
}

/// <summary>
/// 占领统计
/// </summary>
[System.Serializable]
public class CaptureStatistics
{
    public int totalNeutralBuildings;
    public int playerControlledBuildings;
    public int enemyControlledBuildings;
    public int neutralBuildings;
    public int activeCaptures;
}


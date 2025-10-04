using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 独立批量生产系统：不干扰现有排队生产。
    /// 兵营：周期性批量生成若干 Scout；工厂：批量生成坦克（可配置类型与数量）。
    /// 批量产出单位按质量系数 qualityScale 缩减属性。
    /// 资源检测：逐个尝试；若资源不足则提前停止该批。
    /// 发布事件：BatchProductionExecuted。
    /// </summary>
    public class BatchProductionSystem : MonoBehaviour
    {
        [Header("全局开关")] public bool enableBarracksBatches = true; public bool enableFactoryBatches = true;
        [Header("计时配置")] public float barracksInterval = 20f; public float factoryInterval = 30f;
        [Header("批量规模")] public int scoutsPerBatch = 20; public int tanksPerBatch = 1; public Unit.UnitType factoryBatchType = Unit.UnitType.Tank;
        [Header("品质缩放")] [Range(0.1f,1f)] public float qualityScale = 0.85f;
        [Header("资源控制")] public bool stopBatchOnFirstInsufficient = true;
        [Header("调试")] public bool logBatches = true;
        [Header("效率递减")]
        [Tooltip("是否启用批量生产效率递减")] public bool enableEfficiencyDiminish = true;
        [Tooltip("每次批量生产后效率乘以该系数")] [Range(0.1f,1f)] public float efficiencyDecayPerBatch = 0.9f;
        [Tooltip("效率最小值")] public float minEfficiency = 0.5f;
        [Tooltip("效率每秒恢复速度 (向1恢复)")] public float efficiencyRecoverPerSecond = 0.05f;
        [Tooltip("是否效率同时影响数量 (否则仅影响质量倍率)")] public bool efficiencyAffectsCount = false;
        [Tooltip("是否使用全局统一效率(否则按建筑单独)")] public bool useGlobalEfficiency = false;
        [Header("大规模生产效率递减")]
        [Tooltip("仅在批次数量达到阈值时才应用效率递减（用于资源暴兵场景）")] public bool applyDiminishOnlyWhenMassBatch = true;
        [Tooltip("触发效率递减的最小批次单位数量阈值")] public int massBatchThreshold = 5;

        private float barracksTimer; private float factoryTimer;
        private UnitManager unitManager; private BuildingManagerBehaviour buildingManager; private ResourceManager resourceManager;
        private readonly Dictionary<Building,float> buildingEfficiency = new();
        private float globalEfficiency = 1f;

        public static BatchProductionSystem Instance { get; private set; }
        private void Awake(){ if(Instance==null) Instance=this; else Destroy(gameObject);}
        private void Start(){ unitManager = UnitManager.Instance; buildingManager = BuildingManagerBehaviour.Instance; resourceManager = ResourceManager.Instance; }
        private void Update(){ if(unitManager==null||buildingManager==null||resourceManager==null) return; float dt=Time.deltaTime; RecoverEfficiency(dt); if(enableBarracksBatches){ barracksTimer+=dt; if(barracksTimer>=barracksInterval){ barracksTimer=0f; ExecuteBarracksBatches(); }} if(enableFactoryBatches){ factoryTimer+=dt; if(factoryTimer>=factoryInterval){ factoryTimer=0f; ExecuteFactoryBatches(); }} }
        void RecoverEfficiency(float dt){ if(!enableEfficiencyDiminish) return; if(useGlobalEfficiency){ if(globalEfficiency<1f){ globalEfficiency = Mathf.Min(1f, globalEfficiency + efficiencyRecoverPerSecond*dt); } } else { var keys = new List<Building>(buildingEfficiency.Keys); foreach(var b in keys){ if(b==null) continue; float v=buildingEfficiency[b]; if(v<1f){ v = Mathf.Min(1f, v + efficiencyRecoverPerSecond*dt); buildingEfficiency[b]=v; } } } }
        float GetEfficiency(Building b){ if(!enableEfficiencyDiminish) return 1f; if(useGlobalEfficiency) return globalEfficiency; if(!buildingEfficiency.TryGetValue(b,out var v)){ v=1f; buildingEfficiency[b]=v; } return v; }
        void ApplyPostBatchEfficiency(Building b){ if(!enableEfficiencyDiminish) return; if(useGlobalEfficiency){ globalEfficiency = Mathf.Max(minEfficiency, globalEfficiency * efficiencyDecayPerBatch); } else { float v = GetEfficiency(b); v = Mathf.Max(minEfficiency, v * efficiencyDecayPerBatch); buildingEfficiency[b]=v; } }
        void ExecuteBarracksBatches(){ var list = buildingManager.GetBuildingsByOwnerAndType(GameEntity.Owner.Player, Building.BuildingType.Barracks); foreach(var b in list) ProduceBatch(b, Unit.UnitType.Scout, scoutsPerBatch); }
        void ExecuteFactoryBatches(){ var list = buildingManager.GetBuildingsByOwnerAndType(GameEntity.Owner.Player, Building.BuildingType.Factory); foreach(var b in list) ProduceBatch(b, factoryBatchType, tanksPerBatch); }

        void ProduceBatch(Building building, Unit.UnitType type, int count){ if(building==null||count<=0) return; bool useEff = enableEfficiencyDiminish && (!applyDiminishOnlyWhenMassBatch || count >= massBatchThreshold); float eff = useEff ? GetEfficiency(building) : 1f; int produced=0; int targetCount = count; if(useEff && efficiencyAffectsCount) targetCount = Mathf.Max(1, Mathf.RoundToInt(count * eff)); float effectiveQuality = qualityScale * eff; for(int i=0;i<targetCount;i++){ if(!unitManager.CanAffordUnit(type, building.owner)){ if(stopBatchOnFirstInsufficient) break; else continue; } var u = unitManager.ImmediateProduce(building, type); if(u!=null){ u.ApplyQualityScale(effectiveQuality); produced++; }} if(produced>0){ if(logBatches) Debug.Log($"BatchProduction: {building.buildingType} 生成 {produced}/{targetCount} x {type} (baseQ={qualityScale} eff={(useEff?eff:1f):F2} q={effectiveQuality:F2} diminish={(useEff?"ON":"OFF")})"); EventBus.Publish(new BatchProductionExecuted{ source = building, unitType = type, count = produced, quality = effectiveQuality}); if(useEff) ApplyPostBatchEfficiency(building); }}
        public bool IsUsingGlobalEfficiency => useGlobalEfficiency; // 公开只读
        public float GlobalEfficiency => globalEfficiency;
        /// <summary>枚举所有建筑效率（全局模式下只返回已有记录或提示）</summary>
        public IEnumerable<(Building building,float efficiency)> EnumerateEfficiencies(){ if(useGlobalEfficiency){ yield return (null, globalEfficiency); yield break; } foreach(var kv in buildingEfficiency){ if(kv.Key==null) continue; yield return (kv.Key, kv.Value); } }
    }
}

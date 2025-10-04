using UnityEngine;using System.Collections.Generic;
namespace TD_RTS.Core
{
    /// <summary>简单视野系统：按阵营收集可见单位集合并支持静态 CanSee 查询。支持 Scout 移动隐蔽（减少被探测半径）。</summary>
    public class VisionSystem : MonoBehaviour
    {
        [Header("更新频率")] public float updateInterval = 0.2f; // 降低频率以减少开销
        [Header("调试")] public bool drawGizmos = true; public Color playerColor = new Color(0,1,0,0.15f); public Color aiColor = new Color(1,0,0,0.15f);
        [Header("高价值目标冷却")] public float highValueSpotCooldown = 6f; // 秒
        [Header("空间分区")] public bool useSpatialHash = true; public float cellSize = 5f;
        [Header("高价值全局节流")] public float globalSpotCooldown = 2f;
        [Header("高价值事件窗口限制")] public int maxHighValueSpotsPerWindow = 3; public float spotWindowDuration = 10f; private int spotsInWindow = 0; private float windowStartTime = -999f;
        private float timer;
        private static VisionSystem _instance; public static VisionSystem Instance => _instance;
        private readonly Dictionary<GameEntity.Owner, HashSet<Unit>> visibleUnits = new();
        private readonly Dictionary<(int scoutId,int buildingId), float> lastSpotTime = new();
        private static readonly Building.BuildingType[] HighValueTypes = { Building.BuildingType.Factory, Building.BuildingType.Headquarters, Building.BuildingType.CannonTower };
        private readonly Dictionary<Vector2Int, List<Unit>> spatialBuckets = new();
        private float lastGlobalSpotTime = -999f;
        void Awake(){ if(_instance==null) _instance=this; else Destroy(gameObject); visibleUnits[GameEntity.Owner.Player]=new HashSet<Unit>(); visibleUnits[GameEntity.Owner.AI]=new HashSet<Unit>(); }
        void Update(){ timer+=Time.deltaTime; if(timer>=updateInterval){ timer=0f; RebuildVisibility(); }}
        void RebuildVisibility(){
            visibleUnits[GameEntity.Owner.Player].Clear(); visibleUnits[GameEntity.Owner.AI].Clear();
            var all = UnitRegistry.GetAll();
            if(useSpatialHash){ BuildBuckets(all); }
            foreach(var observerOwner in new[]{GameEntity.Owner.Player, GameEntity.Owner.AI}){
                foreach(var u in all){ if(u==null||u.owner!=observerOwner) continue; float vr=u.visionRange; if(!useSpatialHash){ foreach(var target in all){ if(target==null||target==u) continue; if(CanObserverSeeUnit(u,target,vr)) visibleUnits[observerOwner].Add(target);} }
                    else { foreach(var target in QueryBuckets(u.worldPosition, vr)){ if(target==null||target==u) continue; if(CanObserverSeeUnit(u,target,vr)) visibleUnits[observerOwner].Add(target);} }
                }
                EventBus.Publish(new VisionUpdated{ owner = observerOwner, visibleUnitCount = visibleUnits[observerOwner].Count});
            }
            DetectHighValueTargets();
        }
        void BuildBuckets(IEnumerable<Unit> all){ spatialBuckets.Clear(); foreach(var u in all){ if(u==null) continue; var key = ToCell(u.worldPosition); if(!spatialBuckets.TryGetValue(key,out var list)){ list=new List<Unit>(); spatialBuckets[key]=list;} list.Add(u);} }
        IEnumerable<Unit> QueryBuckets(Vector3 pos,float radius){ int r = Mathf.CeilToInt(radius / cellSize); var center = ToCell(pos); for(int dx=-r; dx<=r; dx++){ for(int dz=-r; dz<=r; dz++){ var key = new Vector2Int(center.x+dx, center.y+dz); if(spatialBuckets.TryGetValue(key,out var list)){ foreach(var u in list) yield return u; } } } }
        Vector2Int ToCell(Vector3 p)=> new(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));
        bool CanObserverSeeUnit(Unit observer, Unit target, float baseRange){ float range = baseRange; // 处理目标隐蔽
            if(target.unitType == Unit.UnitType.Scout && target.IsMoving){ // 移动斥候减少被发现范围
                range *= (1f - Mathf.Clamp01(target.movingStealthFactor)); }
            return (observer.worldPosition - target.worldPosition).sqrMagnitude <= range*range; }
        public IEnumerable<Unit> GetVisibleUnits(GameEntity.Owner owner){ if(visibleUnits.TryGetValue(owner, out var set)) return set; return System.Array.Empty<Unit>(); }
        void DetectHighValueTargets(){ var allUnits = UnitRegistry.GetAll(); var allBuildings = BuildingManager.GetAll(); float now = Time.time; if(now - windowStartTime > spotWindowDuration){ windowStartTime = now; spotsInWindow = 0; } bool globalAllowed = (now - lastGlobalSpotTime) >= globalSpotCooldown && spotsInWindow < maxHighValueSpotsPerWindow; foreach(var u in allUnits){ if(u==null||u.unitType!=Unit.UnitType.Scout) continue; foreach(var b in allBuildings){ if(b==null||b.owner==u.owner) continue; if(System.Array.IndexOf(HighValueTypes,b.buildingType)<0) continue; float distSqr=(u.worldPosition-b.transform.position).sqrMagnitude; if(distSqr<=u.visionRange*u.visionRange){ var key=(u.unitId,b.GetInstanceID()); if(!lastSpotTime.TryGetValue(key,out var t) || now-t>=highValueSpotCooldown){ if(globalAllowed){ lastGlobalSpotTime=now; lastSpotTime[key]=now; EventBus.Publish(new HighValueTargetSpotted{ scout=u,target=b}); spotsInWindow++; globalAllowed = spotsInWindow < maxHighValueSpotsPerWindow; if(!globalAllowed) break; } } } } }
        public static bool CanSee(GameEntity.Owner observerOwner, Unit target){ if(_instance==null || target==null) return false; if(!_instance.visibleUnits.TryGetValue(observerOwner, out var set)) return false; return set.Contains(target); }
        void OnDrawGizmos(){ if(!drawGizmos || _instance!=this) return; DrawOwner(GameEntity.Owner.Player, playerColor); DrawOwner(GameEntity.Owner.AI, aiColor); }
        void DrawOwner(GameEntity.Owner owner, Color c){ if(!visibleUnits.ContainsKey(owner)) return; Gizmos.color = c; foreach(var u in visibleUnits[owner]){ if(u!=null) Gizmos.DrawSphere(u.worldPosition + Vector3.up*0.2f, 0.2f);} }
    }
}

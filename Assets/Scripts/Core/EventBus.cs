using System;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    // 简单事件总线/中心（线程不安全，运行于主线程）
    // 用法示例：EventBus.Subscribe<MyEvent>(OnMyEvent);
    //            EventBus.Publish(new MyEvent { ... });
    public static class EventBus
    {
        // 以事件类型为键，存储委托列表
        private static readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();

        /// <summary>
        /// 订阅事件。
        /// T 为事件类型（可以是 struct 或 class），handler 将在 Publish 时被调用。
        /// 注意：不支持跨线程调用；调用方需在主线程注册/注销。
        /// </summary>
        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!subscribers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>();
                subscribers[type] = list;
            }
            list.Add(handler);
        }

        /// <summary>
        /// 取消订阅事件。
        /// 如果该 handler 不存在则什么也不做。
        /// </summary>
        public static void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (subscribers.TryGetValue(type, out var list))
            {
                list.Remove(handler);
                if (list.Count == 0) subscribers.Remove(type);
            }
        }

        /// <summary>
        /// 发布事件：会同步调用所有订阅者（通过复制列表以避免迭代过程中被修改带来的异常）。
        /// 建议事件处理保持快速；若需要长耗时处理请转为异步/分帧处理。
        /// </summary>
        public static void Publish<T>(T evt)
        {
            var type = typeof(T);
            if (subscribers.TryGetValue(type, out var list))
            {
                // copy to avoid modification during iteration
                var copy = list.ToArray();
                foreach (var d in copy)
                {
                    try
                    {
                        ((Action<T>)d)?.Invoke(evt);
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogException(ex);
                    }
                }
            }
        }

        /// <summary>
        /// 清理所有订阅（例如场景卸载时调用，防止内存泄露或野指针）。
        /// </summary>
        public static void ClearAll()
        {
            subscribers.Clear();
        }
    }

    // 事件定义示例 -> 具体事件可以在任意文件中声明/扩展
    // 这里列出一些常见的事件类型以供参考
    public struct PlayerResourceChanged { public int gold; public int tech; }
    public struct AIResourceChanged { public int gold; public int tech; }

    public struct EntitySpawned { public GameEntity Entity; }
    public struct EntityDestroyed { public GameEntity Entity; }

    // SimpleProducer / UIManager events (Producer, queueCount)
    public struct ProductionQueueUpdated { public GameEntity Producer; public int queueCount; }
    public struct ProductionProgressUpdated { public GameEntity Producer; public float progress; } // progress 0..1

    // Unified production status event (queue + progress + optional building)
    public struct ProductionStatusUpdated { public Building building; public GameEntity Producer; public int queueCount; public float progress; }

    // UnitManager-style production events (more detailed)
    public struct ProductionQueueChanged { public Building building; public int queueLength; }
    public struct ProductionProgress { public Building building; public Unit.UnitType unitType; public float remaining; public float total; }
    public struct ProductionStarted { public Building building; public Unit.UnitType unitType; public float totalTime; }
    public struct ProductionCompleted { public Building building; public Unit unit; }
    
    // Building interaction events
    public struct BuildingCaptured { public Building Building; public GameEntity.Owner NewOwner; }
    public struct BuildingDestroyed { public Building Building; }
    public struct BuildingRepaired { public Building Building; public int RepairAmount; }
    public struct BuildingAttacked { public Building Building; public int Damage; }
    
    // Combat events
    public struct UnitAttacked { public Unit Attacker; public Unit Target; public int Damage; }
    public struct UnitKilled { public Unit Killer; public Unit Victim; }
    public struct CombatStarted { public Unit Unit1; public Unit Unit2; }
    public struct CombatEnded { public Unit Unit1; public Unit Unit2; }

    public struct VisionUpdated { public GameEntity.Owner owner; public int visibleUnitCount; }
    public struct HighValueTargetSpotted { public Unit scout; public Building target; }
    public struct BatchProductionExecuted { public Building source; public Unit.UnitType unitType; public int count; public float quality; }
}
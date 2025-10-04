using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    // 生产组件：支持队列、冷却、队列事件、进度广播
    public class SimpleProducer : MonoBehaviour
    {
        [Header("Production")]
        public EntityStatsSO prototype; // 默认原型（可选）
        public int maxQueue = 5;

        private Queue<EntityStatsSO> queue = new Queue<EntityStatsSO>();
        private float currentTimer = 0f;
        private float currentTotal = 0f;

        private void Update()
        {
            if (queue.Count > 0)
            {
                currentTimer -= Time.deltaTime;
                float progress = 0f;
                if (currentTotal > 0f)
                {
                    progress = Mathf.Clamp01((currentTotal - currentTimer) / currentTotal);
                }

                // 每帧发布进度（旧事件，向后兼容）
                EventBus.Publish(new ProductionProgressUpdated { Producer = GetComponent<GameEntity>(), progress = progress });

                // 发布统一的生产状态事件
                var buildingComp = GetComponent<Building>();
                EventBus.Publish(new ProductionStatusUpdated { building = buildingComp, Producer = GetComponent<GameEntity>(), queueCount = queue.Count, progress = progress });

                if (currentTimer <= 0f)
                {
                    // 完成一个生产项
                    SpawnProduced();
                    queue.Dequeue();

                    if (queue.Count > 0)
                    {
                        var next = queue.Peek();
                        currentTotal = next.buildTime;
                        currentTimer = currentTotal;
                    }
                    else
                    {
                        currentTotal = 0f;
                        currentTimer = 0f;
                    }

                    EventBus.Publish(new ProductionQueueUpdated { Producer = GetComponent<GameEntity>(), queueCount = queue.Count });
                    // 在队列变化时发布统一状态事件
                    EventBus.Publish(new ProductionStatusUpdated { building = buildingComp, Producer = GetComponent<GameEntity>(), queueCount = queue.Count, progress = GetCurrentProgress() });
                }
            }
        }

        public bool TryEnqueue(EntityStatsSO stats)
        {
            if (stats == null) return false;
            if (queue.Count >= maxQueue) return false;

            var ge = GetComponent<GameEntity>();
            // 检查并扣除资源
            if (ge != null && ge.owner == GameEntity.Owner.Player)
            {
                if (!ResourceManager.Instance.CanAffordPlayerGold(stats.costGold) || !ResourceManager.Instance.CanAffordPlayerTechPoints(stats.costTech))
                    return false;
                ResourceManager.Instance.SpendPlayerGold(stats.costGold);
                ResourceManager.Instance.SpendPlayerTechPoints(stats.costTech);
            }
            else if (ge != null && ge.owner == GameEntity.Owner.AI)
            {
                if (!ResourceManager.Instance.CanAffordAIGold(stats.costGold) || !ResourceManager.Instance.CanAffordAITechPoints(stats.costTech))
                    return false;
                ResourceManager.Instance.SpendAIGold(stats.costGold);
                ResourceManager.Instance.SpendAITechPoints(stats.costTech);
            }

            queue.Enqueue(stats);
            if (queue.Count == 1)
            {
                currentTotal = stats.buildTime;
                currentTimer = stats.buildTime;
            }

            // 同时发布旧版与统一版事件以保持兼容性
            EventBus.Publish(new ProductionQueueUpdated { Producer = ge, queueCount = queue.Count });
            var buildingComp = GetComponent<Building>();
            EventBus.Publish(new ProductionStatusUpdated { building = buildingComp, Producer = ge, queueCount = queue.Count, progress = GetCurrentProgress() });
            return true;
        }

        public void TryEnqueueAIProduction()
        {
            if (prototype == null) return;
            TryEnqueue(prototype);
        }

        private void SpawnProduced()
        {
            if (queue == null) return;
            if (queue.Count == 0) return;
            var stats = queue.Peek();
            if (stats == null) return;

            var prefab = stats.prefab;
            if (prefab == null) return;

            var spawnPos = transform.position + transform.forward * 2f;
            GameObject created = null;
            if (ObjectPool.Instance != null)
            {
                created = ObjectPool.Instance.Spawn(prefab, spawnPos, Quaternion.identity);
            }
            else
            {
                created = Instantiate(prefab, spawnPos, Quaternion.identity);
            }

            var ge = created.GetComponent<GameEntity>();
            // 兼容性增强：若 prefab 未包含 GameEntity（或 Unit），则自动添加一个轻量的 GameEntity 以便事件/管理器消费
            if (ge == null)
            {
                ge = created.AddComponent<GameEntity>();
            }
            var owner = GetComponent<GameEntity>()?.owner ?? GameEntity.Owner.Neutral;
            if (ge != null)
            {
                ge.owner = owner;
                ge.maxHealth = stats.maxHealth;
                ge.currentHealth = stats.maxHealth;
            }

            // 如果生成对象包含 Unit 组件，则应用战斗数值并初始化友好字段
            var unitComp = created.GetComponent<Unit>();
            if (unitComp != null)
            {
                unitComp.damage = stats.attackDamage;
                unitComp.unitClass = stats.unitClass;
                // 若 Unit 没有 entityId，则尝试设置
                if (string.IsNullOrEmpty(unitComp.unitId)) unitComp.unitId = "prod_" + System.Guid.NewGuid().ToString("N");
            }

            // 发布实体生成事件（保证 EventBus 接收到非空的 GameEntity）
            EventBus.Publish(new EntitySpawned { Entity = ge });
        }

        // 获取队列长度的辅助方法
        public int GetQueueCount() => queue.Count;

        // 返回队列项的快照（头部优先）。对 UI 列表展示有用。
        public EntityStatsSO[] GetQueueItems()
        {
            return queue.ToArray();
        }

        // 计算队列中索引处项的 ETA（0 表示头部）。包含当前正在生产项的剩余时间以及前面各项的构建时间之和。
        public float GetETAForIndex(int index)
        {
            if (index < 0) return 0f;
            var arr = queue.ToArray();
            if (index >= arr.Length) return 0f;

            float eta = 0f;
            // 当前头部的剩余时间
            if (currentTotal > 0f)
            {
                eta += Mathf.Max(0f, currentTimer);
            }

            // 头部之后的项：累加它们的 buildTime 直到索引处
            for (int i = 1; i <= index; i++)
            {
                if (i < arr.Length)
                    eta += arr[i].buildTime;
            }

            return eta;
        }

        // 取消队列中任意索引处的项（0 表示头部）。默认情况下 refund=true 会退还资源。
        public bool CancelAtIndex(int index, bool refund = true)
        {
            if (index < 0 || index >= queue.Count) return false;
            var list = new List<EntityStatsSO>(queue);
            var removed = list[index];
            list.RemoveAt(index);
            queue = new Queue<EntityStatsSO>(list);

            // 如果移除的是头部，调整当前计时器
            if (index == 0)
            {
                if (queue.Count > 0)
                {
                    var next = queue.Peek();
                    currentTotal = next.buildTime;
                    currentTimer = currentTotal;
                }
                else
                {
                    currentTotal = 0f;
                    currentTimer = 0f;
                }
            }

            // 退还资源
            if (refund && removed != null)
            {
                var ge = GetComponent<GameEntity>();
                if (ge != null && ge.owner == GameEntity.Owner.Player)
                {
                    ResourceManager.Instance.AddPlayerGold(removed.costGold);
                    ResourceManager.Instance.AddPlayerTechPoints(removed.costTech);
                }
                else if (ge != null && ge.owner == GameEntity.Owner.AI)
                {
                    ResourceManager.Instance.AddAIGold(removed.costGold);
                    ResourceManager.Instance.AddAITechPoints(removed.costTech);
                }
            }

            EventBus.Publish(new ProductionQueueUpdated { Producer = GetComponent<GameEntity>(), queueCount = queue.Count });
            var buildingC = GetComponent<Building>();
            EventBus.Publish(new ProductionStatusUpdated { building = buildingC, Producer = GetComponent<GameEntity>(), queueCount = queue.Count, progress = GetCurrentProgress() });
            return true;
        }

        // 将队列中的某个项从一个索引移动到另一个索引，成功返回 true。
        public bool MoveItem(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || toIndex < 0) return false;
            if (fromIndex >= queue.Count || toIndex > queue.Count) return false;

            var list = new List<EntityStatsSO>(queue);
            var item = list[fromIndex];
            list.RemoveAt(fromIndex);
            // 限制 toIndex 范围
            if (toIndex > list.Count) toIndex = list.Count;
            list.Insert(toIndex, item);
            queue = new Queue<EntityStatsSO>(list);

            // 如果头部发生变化，调整计时器：从新头部重新计算 currentTotal/currentTimer
            if (queue.Count > 0)
            {
                var head = queue.Peek();
                currentTotal = head.buildTime;
                // 如果移动未影响当前正在处理的项，保留 currentTimer；若头部被替换，则将计时器限制到新头部的 total
                currentTimer = Mathf.Min(currentTimer, currentTotal);
            }
            else
            {
                currentTotal = 0f; currentTimer = 0f;
            }

            EventBus.Publish(new ProductionQueueUpdated { Producer = GetComponent<GameEntity>(), queueCount = queue.Count });
            var buildingC = GetComponent<Building>();
            EventBus.Publish(new ProductionStatusUpdated { building = buildingC, Producer = GetComponent<GameEntity>(), queueCount = queue.Count, progress = GetCurrentProgress() });
            return true;
        }

        public float GetCurrentProgress()
        {
            if (currentTotal <= 0f) return 0f;
            return Mathf.Clamp01((currentTotal - currentTimer) / currentTotal);
        }

        // 取消下一个（头部）队列项并可选择退还费用
        public bool CancelNext(bool refund = true)
        {
            if (queue.Count == 0) return false;

            var list = new List<EntityStatsSO>(queue);
            var removed = list[0];
            list.RemoveAt(0);
            queue = new Queue<EntityStatsSO>(list);

            if (queue.Count == 0)
            {
                currentTimer = 0f;
                currentTotal = 0f;
            }

            // 退还资源
            if (refund && removed != null)
            {
                var ge = GetComponent<GameEntity>();
                if (ge != null && ge.owner == GameEntity.Owner.Player)
                {
                    ResourceManager.Instance.AddPlayerGold(removed.costGold);
                    ResourceManager.Instance.AddPlayerTechPoints(removed.costTech);
                }
                else if (ge != null && ge.owner == GameEntity.Owner.AI)
                {
                    ResourceManager.Instance.AddAIGold(removed.costGold);
                    ResourceManager.Instance.AddAITechPoints(removed.costTech);
                }
            }

            // 发布更新事件
            EventBus.Publish(new ProductionQueueUpdated { Producer = GetComponent<GameEntity>(), queueCount = queue.Count });
            var buildingC = GetComponent<Building>();
            EventBus.Publish(new ProductionStatusUpdated { building = buildingC, Producer = GetComponent<GameEntity>(), queueCount = queue.Count, progress = GetCurrentProgress() });
            return true;
        }
    }
}

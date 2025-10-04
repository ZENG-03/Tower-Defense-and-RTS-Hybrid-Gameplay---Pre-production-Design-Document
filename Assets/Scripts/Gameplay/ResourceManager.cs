using UnityEngine;
using System.Collections.Generic;

namespace Gameplay
{
    /// <summary>
    /// 资源管理器
    /// 负责管理游戏中的所有资源
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        [Header("资源配置")]
        public ResourceConfig resourceConfig;
        
        [Header("初始资源")]
        public int initialGold = 1000;
        public int initialTechPoints = 100;
        public int initialEnergy = 50;
        public int initialMaterials = 0;
        
        // 当前资源
        private int currentGold;
        private int currentTechPoints;
        private int currentEnergy;
        private int currentMaterials;
        
        // 资源上限
        private int maxGold = 10000;
        private int maxTechPoints = 1000;
        private int maxEnergy = 200;
        private int maxMaterials = 500;
        
        // 资源事件
        public System.Action<ResourceType, int, int> OnResourceChanged; // 类型, 变化量, 当前值
        public System.Action<ResourceType> OnResourceDepleted;
        public System.Action<ResourceType> OnResourceFull;
        
        /// <summary>
        /// 初始化资源管理器
        /// </summary>
        public void Initialize()
        {
            // 注意：此方法应在游戏启动引导阶段或场景初始化时调用一次以初始化状态；重复调用会重置当前资源。
            // 创建资源配置
            if (resourceConfig == null)
            {
                resourceConfig = CreateDefaultResourceConfig();
            }

            // 设置初始资源
            SetInitialResources();

            Debug.Log("资源管理器初始化完成");
        }

        /// <summary>
        /// 创建默认资源配置
        /// </summary>
        ResourceConfig CreateDefaultResourceConfig()
        {
            ResourceConfig config = ScriptableObject.CreateInstance<ResourceConfig>();
            config.InitializeDefault();
            return config;
        }

        /// <summary>
        /// 设置初始资源
        /// </summary>
        void SetInitialResources()
        {
            // 直接写入当前资源值，订阅者会在资源变更时通过事件获得通知
            currentGold = initialGold;
            currentTechPoints = initialTechPoints;
            currentEnergy = initialEnergy;
            currentMaterials = initialMaterials;

            Debug.Log($"初始资源设置 - 金币: {currentGold}, 科技点: {currentTechPoints}, 能量: {currentEnergy}, 材料: {currentMaterials}");
        }
        
        /// <summary>
        /// 添加金币
        /// </summary>
        public bool AddGold(int amount)
        {
            if (amount <= 0) return false;

            int oldValue = currentGold;
            currentGold = Mathf.Min(currentGold + amount, maxGold);
            int actualChange = currentGold - oldValue;

            if (actualChange > 0)
            {
                // 触发资源变更事件，订阅者应短小且非阻塞（不要在订阅回调中执行长耗时操作）
                OnResourceChanged?.Invoke(ResourceType.Gold, actualChange, currentGold);

                if (currentGold >= maxGold)
                {
                    OnResourceFull?.Invoke(ResourceType.Gold);
                }

                Debug.Log($"获得金币: +{actualChange}, 当前: {currentGold}");
                return true;
            }

            return false;
        }
        
        /// <summary>
        /// 消耗金币
        /// </summary>
        public bool SpendGold(int amount)
        {
            if (amount <= 0) return false;

            if (currentGold >= amount)
            {
                currentGold -= amount;
                // 触发资源变更事件，调用方应确保多线程访问受到保护（当前实现假定主线程调用）
                OnResourceChanged?.Invoke(ResourceType.Gold, -amount, currentGold);

                if (currentGold <= 0)
                {
                    OnResourceDepleted?.Invoke(ResourceType.Gold);
                }

                Debug.Log($"消耗金币: -{amount}, 当前: {currentGold}");
                return true;
            }

            Debug.LogWarning($"金币不足: 需要 {amount}, 当前 {currentGold}");
            return false;
        }
        
        /// <summary>
        /// 添加科技点
        /// </summary>
        public bool AddTechPoints(int amount)
        {
            if (amount <= 0) return false;
            
            int oldValue = currentTechPoints;
            currentTechPoints = Mathf.Min(currentTechPoints + amount, maxTechPoints);
            int actualChange = currentTechPoints - oldValue;
            
            if (actualChange > 0)
            {
                OnResourceChanged?.Invoke(ResourceType.TechPoints, actualChange, currentTechPoints);
                
                if (currentTechPoints >= maxTechPoints)
                {
                    OnResourceFull?.Invoke(ResourceType.TechPoints);
                }
                
                Debug.Log($"获得科技点: +{actualChange}, 当前: {currentTechPoints}");
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 消耗科技点
        /// </summary>
        public bool SpendTechPoints(int amount)
        {
            if (amount <= 0) return false;
            
            if (currentTechPoints >= amount)
            {
                currentTechPoints -= amount;
                OnResourceChanged?.Invoke(ResourceType.TechPoints, -amount, currentTechPoints);
                
                if (currentTechPoints <= 0)
                {
                    OnResourceDepleted?.Invoke(ResourceType.TechPoints);
                }
                
                Debug.Log($"消耗科技点: -{amount}, 当前: {currentTechPoints}");
                return true;
            }
            
            Debug.LogWarning($"科技点不足: 需要 {amount}, 当前 {currentTechPoints}");
            return false;
        }
        
        /// <summary>
        /// 添加能量
        /// </summary>
        public bool AddEnergy(int amount)
        {
            if (amount <= 0) return false;
            
            int oldValue = currentEnergy;
            currentEnergy = Mathf.Min(currentEnergy + amount, maxEnergy);
            int actualChange = currentEnergy - oldValue;
            
            if (actualChange > 0)
            {
                OnResourceChanged?.Invoke(ResourceType.Energy, actualChange, currentEnergy);
                
                if (currentEnergy >= maxEnergy)
                {
                    OnResourceFull?.Invoke(ResourceType.Energy);
                }
                
                Debug.Log($"获得能量: +{actualChange}, 当前: {currentEnergy}");
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 消耗能量
        /// </summary>
        public bool SpendEnergy(int amount)
        {
            if (amount <= 0) return false;
            
            if (currentEnergy >= amount)
            {
                currentEnergy -= amount;
                OnResourceChanged?.Invoke(ResourceType.Energy, -amount, currentEnergy);
                
                if (currentEnergy <= 0)
                {
                    OnResourceDepleted?.Invoke(ResourceType.Energy);
                }
                
                Debug.Log($"消耗能量: -{amount}, 当前: {currentEnergy}");
                return true;
            }
            
            Debug.LogWarning($"能量不足: 需要 {amount}, 当前 {currentEnergy}");
            return false;
        }
        
        /// <summary>
        /// 添加材料
        /// </summary>
        public bool AddMaterials(int amount)
        {
            if (amount <= 0) return false;
            
            int oldValue = currentMaterials;
            currentMaterials = Mathf.Min(currentMaterials + amount, maxMaterials);
            int actualChange = currentMaterials - oldValue;
            
            if (actualChange > 0)
            {
                OnResourceChanged?.Invoke(ResourceType.Materials, actualChange, currentMaterials);
                
                if (currentMaterials >= maxMaterials)
                {
                    OnResourceFull?.Invoke(ResourceType.Materials);
                }
                
                Debug.Log($"获得材料: +{actualChange}, 当前: {currentMaterials}");
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 消耗材料
        /// </summary>
        public bool SpendMaterials(int amount)
        {
            if (amount <= 0) return false;
            
            if (currentMaterials >= amount)
            {
                currentMaterials -= amount;
                OnResourceChanged?.Invoke(ResourceType.Materials, -amount, currentMaterials);
                
                if (currentMaterials <= 0)
                {
                    OnResourceDepleted?.Invoke(ResourceType.Materials);
                }
                
                Debug.Log($"消耗材料: -{amount}, 当前: {currentMaterials}");
                return true;
            }
            
            Debug.LogWarning($"材料不足: 需要 {amount}, 当前 {currentMaterials}");
            return false;
        }
        
        /// <summary>
        /// 添加资源（通用方法）
        /// </summary>
        public bool AddResource(ResourceType resourceType, int amount)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return AddGold(amount);
                case ResourceType.TechPoints:
                    return AddTechPoints(amount);
                case ResourceType.Energy:
                    return AddEnergy(amount);
                case ResourceType.Materials:
                    return AddMaterials(amount);
                default:
                    return false;
            }
        }
        
        /// <summary>
        /// 消耗资源（通用方法）
        /// </summary>
        public bool SpendResource(ResourceType resourceType, int amount)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return SpendGold(amount);
                case ResourceType.TechPoints:
                    return SpendTechPoints(amount);
                case ResourceType.Energy:
                    return SpendEnergy(amount);
                case ResourceType.Materials:
                    return SpendMaterials(amount);
                default:
                    return false;
            }
        }
        
        /// <summary>
        /// 检查是否有足够资源
        /// </summary>
        public bool HasEnoughResource(ResourceType resourceType, int amount)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return currentGold >= amount;
                case ResourceType.TechPoints:
                    return currentTechPoints >= amount;
                case ResourceType.Energy:
                    return currentEnergy >= amount;
                case ResourceType.Materials:
                    return currentMaterials >= amount;
                default:
                    return false;
            }
        }
        
        /// <summary>
        /// 检查是否有足够资源（多种类型）
        /// </summary>
        public bool HasEnoughResources(Dictionary<ResourceType, int> resources)
        {
            foreach (var resource in resources)
            {
                if (!HasEnoughResource(resource.Key, resource.Value))
                {
                    return false;
                }
            }
            return true;
        }
        
        /// <summary>
        /// 消耗多种资源
        /// </summary>
        public bool SpendResources(Dictionary<ResourceType, int> resources)
        {
            // 先检查是否有足够资源（事务性检查）
            if (!HasEnoughResources(resources))
            {
                return false;
            }

            // 消耗资源：注意此处不是原子操作，若并发调用可能出现竞态（当前假定在主线程顺序调用）
            foreach (var resource in resources)
            {
                SpendResource(resource.Key, resource.Value);
            }

            return true;
        }
        
        /// <summary>
        /// 设置资源上限
        /// </summary>
        public void SetResourceLimit(ResourceType resourceType, int limit)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    maxGold = limit;
                    break;
                case ResourceType.TechPoints:
                    maxTechPoints = limit;
                    break;
                case ResourceType.Energy:
                    maxEnergy = limit;
                    break;
                case ResourceType.Materials:
                    maxMaterials = limit;
                    break;
            }
        }
        
        /// <summary>
        /// 获取当前资源值
        /// </summary>
        public int GetResource(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return currentGold;
                case ResourceType.TechPoints:
                    return currentTechPoints;
                case ResourceType.Energy:
                    return currentEnergy;
                case ResourceType.Materials:
                    return currentMaterials;
                default:
                    return 0;
            }
        }
        
        /// <summary>
        /// 获取资源上限
        /// </summary>
        public int GetResourceLimit(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    return maxGold;
                case ResourceType.TechPoints:
                    return maxTechPoints;
                case ResourceType.Energy:
                    return maxEnergy;
                case ResourceType.Materials:
                    return maxMaterials;
                default:
                    return 0;
            }
        }
        
        /// <summary>
        /// 获取资源百分比
        /// </summary>
        public float GetResourcePercentage(ResourceType resourceType)
        {
            int current = GetResource(resourceType);
            int max = GetResourceLimit(resourceType);
            return max > 0 ? (float)current / max : 0f;
        }
        
        /// <summary>
        /// 设置资源值
        /// </summary>
        public void SetResource(ResourceType resourceType, int value)
        {
            switch (resourceType)
            {
                case ResourceType.Gold:
                    currentGold = Mathf.Clamp(value, 0, maxGold);
                    break;
                case ResourceType.TechPoints:
                    currentTechPoints = Mathf.Clamp(value, 0, maxTechPoints);
                    break;
                case ResourceType.Energy:
                    currentEnergy = Mathf.Clamp(value, 0, maxEnergy);
                    break;
                case ResourceType.Materials:
                    currentMaterials = Mathf.Clamp(value, 0, maxMaterials);
                    break;
            }
        }
        
        /// <summary>
        /// 获取所有资源信息
        /// </summary>
        public Dictionary<ResourceType, int> GetAllResources()
        {
            return new Dictionary<ResourceType, int>
            {
                { ResourceType.Gold, currentGold },
                { ResourceType.TechPoints, currentTechPoints },
                { ResourceType.Energy, currentEnergy },
                { ResourceType.Materials, currentMaterials }
            };
        }
        
        /// <summary>
        /// 重置所有资源
        /// </summary>
        public void ResetAllResources()
        {
            currentGold = initialGold;
            currentTechPoints = initialTechPoints;
            currentEnergy = initialEnergy;
            currentMaterials = initialMaterials;
            
            Debug.Log("所有资源已重置");
        }
    }
}

using UnityEngine;
using System.Collections;
using Data;

namespace Gameplay
{
    /// <summary>
    /// 建筑基类
    /// 所有游戏建筑的基础类
    /// </summary>
    public class Building : MonoBehaviour
    {
        [Header("建筑属性")]
        public string buildingType = "BasicBuilding";
        public int level = 1;
        public int maxHealth = 200;
        public int currentHealth = 200;
        public int attack = 20;
        public int defense = 10;
        public float attackSpeed = 1f;
        public float attackRange = 4f;
        public float visionRange = 6f;
        
        [Header("建筑状态")]
        public bool isPlayerBuilding = true;
        public bool isActive = false;
        public bool isAttacking = false;
        public bool isDestroyed = false;
        public bool isCapturable = false;
        public bool isCaptured = false;
        
        [Header("功能设置")]
        public bool canProduceUnits = false;
        public bool canGenerateResources = false;
        public bool canUpgrade = true;
        
        [Header("生产设置")]
        public string[] producibleUnits;
        public float productionSpeed = 1f;
        public int maxProductionQueue = 5;
        private Queue<string> productionQueue = new Queue<string>();
        private bool isProducing = false;
        private float productionTimer = 0f;
        
        [Header("资源生成")]
        public ResourceType resourceType = ResourceType.Gold;
        public int resourceAmount = 10;
        public float resourceInterval = 5f;
        private float resourceTimer = 0f;
        
        [Header("AI设置")]
        public AIBehavior aiBehavior = AIBehavior.Defensive;
        public Unit targetUnit;
        
        // 组件引用
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        
        // 状态机
        private BuildingState currentState = BuildingState.Idle;
        private float lastAttackTime = 0f;
        
        // 建筑事件
        public System.Action<Building> OnHealthChanged;
        public System.Action<Building> OnDestruction;
        public System.Action<Building, Unit> OnAttack;
        public System.Action<Building> OnUpgrade;
        public System.Action<Building, string> OnUnitProduced;
        public System.Action<Building, ResourceType, int> OnResourceGenerated;
        
        void Awake()
        {
            // 获取组件
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            
            // 初始化属性
            InitializeBuilding();
        }
        
        /// <summary>
        /// 初始化建筑
        /// </summary>
        void InitializeBuilding()
        {
            currentHealth = maxHealth;
            isDestroyed = false;
            currentState = BuildingState.Idle;
            productionQueue.Clear();
        }
        
        /// <summary>
        /// 设置建筑类型
        /// </summary>
        public void SetBuildingType(string type)
        {
            buildingType = type;
            ApplyBuildingData();
        }
        
        /// <summary>
        /// 设置是否为玩家建筑
        /// </summary>
        public void SetIsPlayerBuilding(bool isPlayer)
        {
            isPlayerBuilding = isPlayer;
            
            // 设置颜色区分
            if (spriteRenderer != null)
            {
                spriteRenderer.color = isPlayer ? Color.blue : Color.red;
            }
        }
        
        /// <summary>
        /// 设置激活状态
        /// </summary>
        public void SetActive(bool active)
        {
            isActive = active;
            gameObject.SetActive(active);
        }
        
        /// <summary>
        /// 应用建筑数据
        /// </summary>
        void ApplyBuildingData()
        {
            // 从配置文件加载数据
            BuildingData buildingData = Resources.Load<BuildingData>($"Data/Buildings/{buildingType}Data");
            if (buildingData != null)
            {
                maxHealth = buildingData.maxHealth;
                attack = buildingData.attack;
                defense = buildingData.defense;
                attackSpeed = buildingData.attackSpeed;
                attackRange = buildingData.attackRange;
                visionRange = buildingData.visionRange;
                
                canProduceUnits = buildingData.canProduceUnits;
                canGenerateResources = buildingData.canGenerateResources;
                canUpgrade = buildingData.canUpgrade;
                isCapturable = buildingData.isCapturable;
                
                producibleUnits = buildingData.producibleUnits;
                productionSpeed = buildingData.productionSpeed;
                maxProductionQueue = buildingData.maxProductionQueue;
                
                resourceType = buildingData.resourceType;
                resourceAmount = buildingData.resourceAmount;
                resourceInterval = buildingData.resourceInterval;
                
                currentHealth = maxHealth;
                
                // 设置视觉效果
                if (buildingData.buildingSprite != null)
                {
                    spriteRenderer.sprite = buildingData.buildingSprite;
                }
                
                if (buildingData.animatorController != null)
                {
                    animator.runtimeAnimatorController = buildingData.animatorController;
                }
            }
            else
            {
                // 使用默认数据
                maxHealth = 200;
                attack = 20;
                defense = 10;
                attackSpeed = 1f;
                attackRange = 4f;
                visionRange = 6f;
                currentHealth = maxHealth;
            }
        }
        
        /// <summary>
        /// 更新建筑
        /// </summary>
        public void UpdateBuilding()
        {
            if (!isActive || isDestroyed) return;
            
            // 更新状态机
            UpdateStateMachine();
            
            // 更新生产
            if (canProduceUnits)
            {
                UpdateProduction();
            }
            
            // 更新资源生成
            if (canGenerateResources)
            {
                UpdateResourceGeneration();
            }
            
            // 更新动画
            UpdateAnimation();
        }
        
        /// <summary>
        /// 更新状态机
        /// </summary>
        void UpdateStateMachine()
        {
            switch (currentState)
            {
                case BuildingState.Idle:
                    UpdateIdleState();
                    break;
                case BuildingState.Attacking:
                    UpdateAttackingState();
                    break;
                case BuildingState.Destroyed:
                    UpdateDestroyedState();
                    break;
            }
        }
        
        /// <summary>
        /// 更新待机状态
        /// </summary>
        void UpdateIdleState()
        {
            // 寻找目标
            if (aiBehavior == AIBehavior.Aggressive || aiBehavior == AIBehavior.Defensive)
            {
                Unit nearestEnemy = FindNearestEnemy();
                if (nearestEnemy != null)
                {
                    float distance = Vector3.Distance(transform.position, nearestEnemy.transform.position);
                    if (distance <= attackRange)
                    {
                        SetTarget(nearestEnemy);
                        ChangeState(BuildingState.Attacking);
                    }
                }
            }
        }
        
        /// <summary>
        /// 更新攻击状态
        /// </summary>
        void UpdateAttackingState()
        {
            if (targetUnit != null && !targetUnit.isDead)
            {
                float distance = Vector3.Distance(transform.position, targetUnit.transform.position);
                
                if (distance <= attackRange)
                {
                    // 在攻击范围内，进行攻击
                    if (Time.time - lastAttackTime >= 1f / attackSpeed)
                    {
                        Attack(targetUnit);
                        lastAttackTime = Time.time;
                    }
                }
                else
                {
                    // 超出攻击范围，失去目标
                    targetUnit = null;
                    ChangeState(BuildingState.Idle);
                }
            }
            else
            {
                // 目标丢失，返回待机状态
                targetUnit = null;
                ChangeState(BuildingState.Idle);
            }
        }
        
        /// <summary>
        /// 更新死亡状态
        /// </summary>
        void UpdateDestroyedState()
        {
            // 死亡状态的处理
        }
        
        /// <summary>
        /// 更新生产
        /// </summary>
        void UpdateProduction()
        {
            if (productionQueue.Count > 0 && !isProducing)
            {
                StartProduction();
            }
            
            if (isProducing)
            {
                productionTimer += Time.deltaTime;
                
                if (productionTimer >= 1f / productionSpeed)
                {
                    FinishProduction();
                }
            }
        }
        
        /// <summary>
        /// 开始生产
        /// </summary>
        void StartProduction()
        {
            isProducing = true;
            productionTimer = 0f;
            
            // 播放生产动画
            if (animator != null)
            {
                animator.SetTrigger("Produce");
            }
            
            Debug.Log($"{buildingType} 开始生产单位");
        }
        
        /// <summary>
        /// 完成生产
        /// </summary>
        void FinishProduction()
        {
            if (productionQueue.Count > 0)
            {
                string unitType = productionQueue.Dequeue();
                
                // 创建单位
                var unitManager = FindObjectOfType<UnitManager>();
                if (unitManager != null)
                {
                    Vector3 spawnPosition = transform.position + Vector3.right * 2f;
                    unitManager.CreateUnit(unitType, spawnPosition, isPlayerBuilding);
                }
                
                // 触发事件
                OnUnitProduced?.Invoke(this, unitType);
                
                Debug.Log($"{buildingType} 生产完成: {unitType}");
            }
            
            isProducing = false;
            productionTimer = 0f;
        }
        
        /// <summary>
        /// 更新资源生成
        /// </summary>
        void UpdateResourceGeneration()
        {
            resourceTimer += Time.deltaTime;
            
            if (resourceTimer >= resourceInterval)
            {
                GenerateResource();
                resourceTimer = 0f;
            }
        }
        
        /// <summary>
        /// 生成资源
        /// </summary>
        void GenerateResource()
        {
            // 获取资源管理器
            var resourceManager = FindObjectOfType<ResourceManager>();
            if (resourceManager != null)
            {
                switch (resourceType)
                {
                    case ResourceType.Gold:
                        resourceManager.AddGold(resourceAmount);
                        break;
                    case ResourceType.TechPoints:
                        resourceManager.AddTechPoints(resourceAmount);
                        break;
                }
            }
            
            // 触发事件
            OnResourceGenerated?.Invoke(this, resourceType, resourceAmount);
            
            Debug.Log($"{buildingType} 生成资源: {resourceType} +{resourceAmount}");
        }
        
        /// <summary>
        /// 更新动画
        /// </summary>
        void UpdateAnimation()
        {
            if (animator != null)
            {
                animator.SetBool("IsAttacking", isAttacking);
                animator.SetBool("IsDestroyed", isDestroyed);
                animator.SetBool("IsProducing", isProducing);
            }
        }
        
        /// <summary>
        /// 攻击目标
        /// </summary>
        public void Attack(Unit target)
        {
            if (target != null && !target.isDead)
            {
                isAttacking = true;
                
                // 计算伤害
                int damage = CalculateDamage(target);
                
                // 对目标造成伤害
                target.TakeDamage(damage);
                
                // 触发攻击事件
                OnAttack?.Invoke(this, target);
                
                // 播放攻击音效
                PlayAttackSound();
                
                Debug.Log($"{buildingType} 攻击 {target.unitType} 造成 {damage} 伤害");
            }
        }
        
        /// <summary>
        /// 计算伤害
        /// </summary>
        int CalculateDamage(Unit target)
        {
            int baseDamage = attack;
            int targetDefense = target.defense;
            
            // 简单的伤害计算
            int damage = Mathf.Max(1, baseDamage - targetDefense);
            
            // 添加随机因素
            damage = Mathf.RoundToInt(damage * Random.Range(0.8f, 1.2f));
            
            return damage;
        }
        
        /// <summary>
        /// 受到伤害
        /// </summary>
        public void TakeDamage(int damage)
        {
            if (isDestroyed) return;
            
            currentHealth -= damage;
            currentHealth = Mathf.Max(0, currentHealth);
            
            // 触发生命值变化事件
            OnHealthChanged?.Invoke(this);
            
            // 检查是否被摧毁
            if (currentHealth <= 0)
            {
                Destroy();
            }
        }
        
        /// <summary>
        /// 摧毁建筑
        /// </summary>
        public void Destroy()
        {
            if (isDestroyed) return;
            
            isDestroyed = true;
            currentState = BuildingState.Destroyed;
            
            // 触发摧毁事件
            OnDestruction?.Invoke(this);
            
            // 播放摧毁音效
            PlayDestructionSound();
            
            Debug.Log($"{buildingType} 被摧毁");
        }
        
        /// <summary>
        /// 升级建筑
        /// </summary>
        public bool Upgrade()
        {
            if (!canUpgrade) return false;
            
            level++;
            
            // 应用升级数据
            BuildingData buildingData = Resources.Load<BuildingData>($"Data/Buildings/{buildingType}Data");
            if (buildingData != null)
            {
                BuildingData upgradedData = buildingData.GetUpgradedData(level);
                
                maxHealth = upgradedData.maxHealth;
                attack = upgradedData.attack;
                defense = upgradedData.defense;
                attackSpeed = upgradedData.attackSpeed;
                attackRange = upgradedData.attackRange;
                visionRange = upgradedData.visionRange;
                
                // 恢复生命值
                currentHealth = maxHealth;
                
                // 更新视觉效果
                if (upgradedData.upgradeSprites != null && level - 1 < upgradedData.upgradeSprites.Length)
                {
                    spriteRenderer.sprite = upgradedData.upgradeSprites[level - 1];
                }
            }
            
            // 触发升级事件
            OnUpgrade?.Invoke(this);
            
            Debug.Log($"{buildingType} 升级到等级 {level}");
            return true;
        }
        
        /// <summary>
        /// 添加生产队列
        /// </summary>
        public bool AddToProductionQueue(string unitType)
        {
            if (!canProduceUnits) return false;
            
            if (productionQueue.Count < maxProductionQueue)
            {
                productionQueue.Enqueue(unitType);
                Debug.Log($"{buildingType} 添加生产队列: {unitType}");
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 检查是否可以升级
        /// </summary>
        public bool CanUpgrade()
        {
            return canUpgrade && level < 5; // 最大等级5
        }
        
        /// <summary>
        /// 寻找最近的敌人
        /// </summary>
        Unit FindNearestEnemy()
        {
            Unit nearestEnemy = null;
            float nearestDistance = float.MaxValue;
            
            // 获取单位管理器
            var unitManager = FindObjectOfType<UnitManager>();
            if (unitManager != null)
            {
                List<Unit> enemies = isPlayerBuilding ? unitManager.GetEnemyUnits() : unitManager.GetPlayerUnits();
                
                foreach (var enemy in enemies)
                {
                    if (enemy != null && !enemy.isDead)
                    {
                        float distance = Vector3.Distance(transform.position, enemy.transform.position);
                        if (distance < nearestDistance && distance <= visionRange)
                        {
                            nearestDistance = distance;
                            nearestEnemy = enemy;
                        }
                    }
                }
            }
            
            return nearestEnemy;
        }
        
        /// <summary>
        /// 设置目标单位
        /// </summary>
        public void SetTarget(Unit target)
        {
            targetUnit = target;
        }
        
        /// <summary>
        /// 改变状态
        /// </summary>
        void ChangeState(BuildingState newState)
        {
            if (currentState != newState)
            {
                currentState = newState;
            }
        }
        
        /// <summary>
        /// 播放攻击音效
        /// </summary>
        void PlayAttackSound()
        {
            BuildingData buildingData = Resources.Load<BuildingData>($"Data/Buildings/{buildingType}Data");
            if (buildingData != null && buildingData.attackSounds != null && buildingData.attackSounds.Length > 0)
            {
                AudioClip attackSound = buildingData.attackSounds[Random.Range(0, buildingData.attackSounds.Length)];
                if (attackSound != null)
                {
                    AudioSource.PlayClipAtPoint(attackSound, transform.position);
                }
            }
        }
        
        /// <summary>
        /// 播放摧毁音效
        /// </summary>
        void PlayDestructionSound()
        {
            BuildingData buildingData = Resources.Load<BuildingData>($"Data/Buildings/{buildingType}Data");
            if (buildingData != null && buildingData.destructionSounds != null && buildingData.destructionSounds.Length > 0)
            {
                AudioClip destructionSound = buildingData.destructionSounds[Random.Range(0, buildingData.destructionSounds.Length)];
                if (destructionSound != null)
                {
                    AudioSource.PlayClipAtPoint(destructionSound, transform.position);
                }
            }
        }
        
        /// <summary>
        /// 获取当前状态
        /// </summary>
        public BuildingState GetCurrentState()
        {
            return currentState;
        }
        
        /// <summary>
        /// 获取生命值百分比
        /// </summary>
        public float GetHealthPercentage()
        {
            return (float)currentHealth / maxHealth;
        }
        
        /// <summary>
        /// 获取生产队列信息
        /// </summary>
        public string[] GetProductionQueue()
        {
            return productionQueue.ToArray();
        }
    }
    
    /// <summary>
    /// 建筑状态
    /// </summary>
    public enum BuildingState
    {
        Idle,       // 待机
        Attacking,  // 攻击
        Destroyed   // 摧毁
    }
}

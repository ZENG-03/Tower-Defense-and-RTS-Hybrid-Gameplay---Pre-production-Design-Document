using UnityEngine;
using System.Collections;

namespace Gameplay
{
    /// <summary>
    /// 单位基类
    /// 所有游戏单位的基础类
    /// </summary>
    public class Unit : MonoBehaviour
    {
        [Header("单位属性")]
        public string unitType = "BasicUnit";
        public int level = 1;
        public int maxHealth = 100;
        public int currentHealth = 100;
        public int attack = 10;
        public int defense = 5;
        public float moveSpeed = 5f;
        public float attackSpeed = 1f;
        public float attackRange = 2f;
        
        [Header("单位状态")]
        public bool isPlayerUnit = true;
        public bool isActive = false;
        public bool isMoving = false;
        public bool isAttacking = false;
        public bool isDead = false;
        
        [Header("AI设置")]
        public AIBehavior aiBehavior = AIBehavior.Passive;
        public Vector3 targetPosition;
        public Unit targetUnit;
        
        // 组件引用
        private Rigidbody2D rb;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        
        // 状态机
        private UnitState currentState = UnitState.Idle;
        private float lastAttackTime = 0f;
        
        // 单位事件
        public System.Action<Unit> OnHealthChanged;
        public System.Action<Unit> OnDeath;
        public System.Action<Unit, Unit> OnAttack;
        
        void Awake()
        {
            // 获取组件
            rb = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            
            // 初始化属性
            InitializeUnit();
        }
        
        /// <summary>
        /// 初始化单位
        /// </summary>
        void InitializeUnit()
        {
            currentHealth = maxHealth;
            isDead = false;
            currentState = UnitState.Idle;
        }
        
        /// <summary>
        /// 设置单位类型
        /// </summary>
        public void SetUnitType(string type)
        {
            unitType = type;
            ApplyUnitStats();
        }
        
        /// <summary>
        /// 设置是否为玩家单位
        /// </summary>
        public void SetIsPlayerUnit(bool isPlayer)
        {
            isPlayerUnit = isPlayer;
            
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
        /// 应用单位属性
        /// </summary>
        void ApplyUnitStats()
        {
            // 根据单位类型设置属性
            switch (unitType)
            {
                case "BasicSoldier":
                    maxHealth = 100;
                    attack = 15;
                    defense = 5;
                    moveSpeed = 5f;
                    attackSpeed = 1f;
                    attackRange = 2f;
                    break;
                    
                case "Engineer":
                    maxHealth = 80;
                    attack = 5;
                    defense = 3;
                    moveSpeed = 4f;
                    attackSpeed = 0.5f;
                    attackRange = 1f;
                    break;
                    
                case "Commander":
                    maxHealth = 150;
                    attack = 20;
                    defense = 10;
                    moveSpeed = 4f;
                    attackSpeed = 0.8f;
                    attackRange = 3f;
                    break;
                    
                case "BasicRobot":
                    maxHealth = 120;
                    attack = 18;
                    defense = 8;
                    moveSpeed = 4f;
                    attackSpeed = 1.2f;
                    attackRange = 2.5f;
                    break;
                    
                case "HeavyMech":
                    maxHealth = 200;
                    attack = 30;
                    defense = 15;
                    moveSpeed = 2f;
                    attackSpeed = 0.5f;
                    attackRange = 3f;
                    break;
            }
            
            currentHealth = maxHealth;
        }
        
        /// <summary>
        /// 更新单位
        /// </summary>
        public void UpdateUnit()
        {
            if (!isActive || isDead) return;
            
            // 更新状态机
            UpdateStateMachine();
            
            // 更新AI行为
            UpdateAIBehavior();
            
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
                case UnitState.Idle:
                    UpdateIdleState();
                    break;
                case UnitState.Moving:
                    UpdateMovingState();
                    break;
                case UnitState.Attacking:
                    UpdateAttackingState();
                    break;
                case UnitState.Dead:
                    UpdateDeadState();
                    break;
            }
        }
        
        /// <summary>
        /// 更新待机状态
        /// </summary>
        void UpdateIdleState()
        {
            // 寻找目标
            if (aiBehavior == AIBehavior.Aggressive)
            {
                Unit nearestEnemy = FindNearestEnemy();
                if (nearestEnemy != null)
                {
                    float distance = Vector3.Distance(transform.position, nearestEnemy.transform.position);
                    if (distance <= attackRange)
                    {
                        SetTarget(nearestEnemy);
                        ChangeState(UnitState.Attacking);
                    }
                    else
                    {
                        SetTargetPosition(nearestEnemy.transform.position);
                        ChangeState(UnitState.Moving);
                    }
                }
            }
        }
        
        /// <summary>
        /// 更新移动状态
        /// </summary>
        void UpdateMovingState()
        {
            if (targetPosition != Vector3.zero)
            {
                Vector3 direction = (targetPosition - transform.position).normalized;
                Move(direction);
                
                // 检查是否到达目标位置
                float distance = Vector3.Distance(transform.position, targetPosition);
                if (distance < 0.5f)
                {
                    targetPosition = Vector3.zero;
                    ChangeState(UnitState.Idle);
                }
            }
            else
            {
                ChangeState(UnitState.Idle);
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
                    // 超出攻击范围，移动到目标
                    SetTargetPosition(targetUnit.transform.position);
                    ChangeState(UnitState.Moving);
                }
            }
            else
            {
                // 目标丢失，返回待机状态
                targetUnit = null;
                ChangeState(UnitState.Idle);
            }
        }
        
        /// <summary>
        /// 更新死亡状态
        /// </summary>
        void UpdateDeadState()
        {
            // 死亡状态的处理
        }
        
        /// <summary>
        /// 更新AI行为
        /// </summary>
        void UpdateAIBehavior()
        {
            // AI行为逻辑
            switch (aiBehavior)
            {
                case AIBehavior.Passive:
                    // 被动行为，不主动攻击
                    break;
                case AIBehavior.Aggressive:
                    // 主动行为，主动寻找敌人
                    break;
                case AIBehavior.Defensive:
                    // 防御行为，保护友军
                    break;
            }
        }
        
        /// <summary>
        /// 更新动画
        /// </summary>
        void UpdateAnimation()
        {
            if (animator != null)
            {
                animator.SetBool("IsMoving", isMoving);
                animator.SetBool("IsAttacking", isAttacking);
                animator.SetBool("IsDead", isDead);
            }
        }
        
        /// <summary>
        /// 移动单位
        /// </summary>
        public void Move(Vector3 direction)
        {
            if (rb != null)
            {
                rb.velocity = direction * moveSpeed;
                isMoving = true;
                
                // 设置朝向
                if (direction.x != 0)
                {
                    transform.localScale = new Vector3(direction.x > 0 ? 1 : -1, 1, 1);
                }
            }
        }
        
        /// <summary>
        /// 停止移动
        /// </summary>
        public void StopMoving()
        {
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                isMoving = false;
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
                
                Debug.Log($"{unitType} 攻击 {target.unitType} 造成 {damage} 伤害");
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
            if (isDead) return;
            
            currentHealth -= damage;
            currentHealth = Mathf.Max(0, currentHealth);
            
            // 触发生命值变化事件
            OnHealthChanged?.Invoke(this);
            
            // 检查是否死亡
            if (currentHealth <= 0)
            {
                Die();
            }
        }
        
        /// <summary>
        /// 死亡
        /// </summary>
        public void Die()
        {
            if (isDead) return;
            
            isDead = true;
            currentState = UnitState.Dead;
            
            // 停止移动
            StopMoving();
            
            // 触发死亡事件
            OnDeath?.Invoke(this);
            
            Debug.Log($"{unitType} 死亡");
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
                List<Unit> enemies = isPlayerUnit ? unitManager.GetEnemyUnits() : unitManager.GetPlayerUnits();
                
                foreach (var enemy in enemies)
                {
                    if (enemy != null && !enemy.isDead)
                    {
                        float distance = Vector3.Distance(transform.position, enemy.transform.position);
                        if (distance < nearestDistance)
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
        /// 设置目标位置
        /// </summary>
        public void SetTargetPosition(Vector3 position)
        {
            targetPosition = position;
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
        void ChangeState(UnitState newState)
        {
            if (currentState != newState)
            {
                currentState = newState;
            }
        }
        
        /// <summary>
        /// 获取当前状态
        /// </summary>
        public UnitState GetCurrentState()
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
    }
    
    /// <summary>
    /// 单位状态
    /// </summary>
    public enum UnitState
    {
        Idle,       // 待机
        Moving,     // 移动
        Attacking,  // 攻击
        Dead        // 死亡
    }
    
    /// <summary>
    /// AI行为类型
    /// </summary>
    public enum AIBehavior
    {
        Passive,    // 被动
        Aggressive, // 主动
        Defensive   // 防御
    }
}

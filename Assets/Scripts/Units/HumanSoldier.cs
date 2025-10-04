using UnityEngine;
using Gameplay;
using Data;

namespace Units
{
    /// <summary>
    /// 人类士兵单位
    /// 基础步兵单位，平衡的攻击和防御能力
    /// </summary>
    public class HumanSoldier : Unit
    {
        [Header("人类士兵特殊属性")]
        public int morale = 100;
        public float reloadTime = 2f;
        public int ammo = 30;
        public int maxAmmo = 30;
        
        private float lastReloadTime = 0f;
        private bool isReloading = false;
        
        void Start()
        {
            InitializeHumanSoldier();
        }
        
        /// <summary>
        /// 初始化人类士兵
        /// </summary>
        void InitializeHumanSoldier()
        {
            // 设置单位类型
            unitType = "HumanSoldier";
            
            // 应用单位数据
            ApplyUnitData();
            
            // 设置特殊属性
            morale = 100;
            ammo = maxAmmo;
            isReloading = false;
        }
        
        /// <summary>
        /// 应用单位数据
        /// </summary>
        void ApplyUnitData()
        {
            // 从配置文件加载数据
            UnitData unitData = Resources.Load<UnitData>("Data/Units/HumanSoldierData");
            if (unitData != null)
            {
                maxHealth = unitData.maxHealth;
                attack = unitData.attack;
                defense = unitData.defense;
                moveSpeed = unitData.moveSpeed;
                attackSpeed = unitData.attackSpeed;
                attackRange = unitData.attackRange;
                
                currentHealth = maxHealth;
                
                // 设置视觉效果
                if (unitData.unitSprite != null)
                {
                    GetComponent<SpriteRenderer>().sprite = unitData.unitSprite;
                }
                
                if (unitData.animatorController != null)
                {
                    GetComponent<Animator>().runtimeAnimatorController = unitData.animatorController;
                }
            }
            else
            {
                // 使用默认数据
                maxHealth = 100;
                attack = 15;
                defense = 5;
                moveSpeed = 5f;
                attackSpeed = 1f;
                attackRange = 2f;
                currentHealth = maxHealth;
            }
        }
        
        /// <summary>
        /// 重写攻击方法
        /// </summary>
        public override void Attack(Unit target)
        {
            if (target != null && !target.isDead)
            {
                // 检查弹药
                if (ammo <= 0 && !isReloading)
                {
                    StartReload();
                    return;
                }
                
                // 消耗弹药
                if (ammo > 0)
                {
                    ammo--;
                    
                    // 执行攻击
                    base.Attack(target);
                    
                    // 播放攻击音效
                    PlayAttackSound();
                    
                    // 检查是否需要重新装弹
                    if (ammo <= 0)
                    {
                        StartReload();
                    }
                }
            }
        }
        
        /// <summary>
        /// 开始重新装弹
        /// </summary>
        void StartReload()
        {
            if (!isReloading)
            {
                isReloading = true;
                lastReloadTime = Time.time;
                
                // 播放装弹动画
                if (animator != null)
                {
                    animator.SetTrigger("Reload");
                }
                
                Debug.Log($"{unitType} 开始重新装弹");
            }
        }
        
        /// <summary>
        /// 完成重新装弹
        /// </summary>
        void FinishReload()
        {
            ammo = maxAmmo;
            isReloading = false;
            
            Debug.Log($"{unitType} 装弹完成");
        }
        
        /// <summary>
        /// 播放攻击音效
        /// </summary>
        void PlayAttackSound()
        {
            UnitData unitData = Resources.Load<UnitData>("Data/Units/HumanSoldierData");
            if (unitData != null && unitData.attackSounds != null && unitData.attackSounds.Length > 0)
            {
                AudioClip attackSound = unitData.attackSounds[Random.Range(0, unitData.attackSounds.Length)];
                if (attackSound != null)
                {
                    AudioSource.PlayClipAtPoint(attackSound, transform.position);
                }
            }
        }
        
        /// <summary>
        /// 更新人类士兵
        /// </summary>
        public override void UpdateUnit()
        {
            base.UpdateUnit();
            
            // 更新装弹状态
            if (isReloading)
            {
                if (Time.time - lastReloadTime >= reloadTime)
                {
                    FinishReload();
                }
            }
            
            // 更新士气
            UpdateMorale();
        }
        
        /// <summary>
        /// 更新士气
        /// </summary>
        void UpdateMorale()
        {
            // 根据生命值影响士气
            float healthPercentage = GetHealthPercentage();
            
            if (healthPercentage < 0.5f)
            {
                morale = Mathf.Max(50, morale - 1);
            }
            else if (healthPercentage > 0.8f)
            {
                morale = Mathf.Min(100, morale + 1);
            }
            
            // 士气影响攻击力
            float moraleMultiplier = morale / 100f;
            int baseAttack = Resources.Load<UnitData>("Data/Units/HumanSoldierData")?.attack ?? 15;
            attack = Mathf.RoundToInt(baseAttack * moraleMultiplier);
        }
        
        /// <summary>
        /// 重写受到伤害方法
        /// </summary>
        public override void TakeDamage(int damage)
        {
            base.TakeDamage(damage);
            
            // 受到伤害时士气下降
            morale = Mathf.Max(0, morale - 5);
            
            // 播放受伤音效
            PlayDamageSound();
        }
        
        /// <summary>
        /// 播放受伤音效
        /// </summary>
        void PlayDamageSound()
        {
            UnitData unitData = Resources.Load<UnitData>("Data/Units/HumanSoldierData");
            if (unitData != null && unitData.moveSounds != null && unitData.moveSounds.Length > 0)
            {
                AudioClip damageSound = unitData.moveSounds[Random.Range(0, unitData.moveSounds.Length)];
                if (damageSound != null)
                {
                    AudioSource.PlayClipAtPoint(damageSound, transform.position);
                }
            }
        }
        
        /// <summary>
        /// 重写死亡方法
        /// </summary>
        public override void Die()
        {
            // 播放死亡音效
            PlayDeathSound();
            
            base.Die();
        }
        
        /// <summary>
        /// 播放死亡音效
        /// </summary>
        void PlayDeathSound()
        {
            UnitData unitData = Resources.Load<UnitData>("Data/Units/HumanSoldierData");
            if (unitData != null && unitData.deathSounds != null && unitData.deathSounds.Length > 0)
            {
                AudioClip deathSound = unitData.deathSounds[Random.Range(0, unitData.deathSounds.Length)];
                if (deathSound != null)
                {
                    AudioSource.PlayClipAtPoint(deathSound, transform.position);
                }
            }
        }
        
        /// <summary>
        /// 获取士气百分比
        /// </summary>
        public float GetMoralePercentage()
        {
            return (float)morale / 100f;
        }
        
        /// <summary>
        /// 获取弹药百分比
        /// </summary>
        public float GetAmmoPercentage()
        {
            return (float)ammo / maxAmmo;
        }
        
        /// <summary>
        /// 检查是否正在装弹
        /// </summary>
        public bool IsReloading()
        {
            return isReloading;
        }
    }
}

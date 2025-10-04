using UnityEngine;
using TD_RTS.Core;

namespace Game.Combat
{
    public class Building : MonoBehaviour
    {
        public string buildingId;
        public float maxHealth = 500f;
        public float currentHealth = 500f;
        public float attackPower = 20f;
        public float attackRange = 8f;
        public float attackCooldown = 2.5f;
        
        [Header("摧毁效果")]
        public GameObject destructionEffectPrefab;
        public AudioClip destructionSound;
        public int resourceDropAmount = 50;
        public GameObject[] lootDrops; // 可掉落的物品预制体

        private float lastAttackTime = -999f;
        private bool isDestroyed = false;

        void Start()
        {
            currentHealth = maxHealth;
        }

        public bool CanAttack()
        {
            get { return Time.time - lastAttackTime >= attackCooldown; }
        }

        public void AttackUnit(Unit unit)
        {
            if (unit == null) return;
            if (!CanAttack()) return;
            lastAttackTime = Time.time;
            unit.TakeDamage(attackPower);
        }

        public void TakeDamage(float amount)
        {
            if (isDestroyed) return;
            
            currentHealth -= amount;
            
            // 发布建筑受击事件
            EventBus.Publish(new BuildingAttacked { Building = this, Damage = Mathf.RoundToInt(amount) });
            
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        void Die()
        {
            if (isDestroyed) return;
            isDestroyed = true;
            
            // 发布建筑摧毁事件
            EventBus.Publish(new BuildingDestroyed { Building = this });
            
            // 播放摧毁特效
            if (destructionEffectPrefab != null)
            {
                GameObject effect = Instantiate(destructionEffectPrefab, transform.position, transform.rotation);
                // 自动销毁特效对象
                Destroy(effect, 5f);
            }
            
            // 播放摧毁音效
            if (destructionSound != null)
            {
                AudioSource.PlayClipAtPoint(destructionSound, transform.position);
            }
            
            // 掉落资源
            DropResources();
            
            // 掉落物品
            DropLoot();
            
            // 延迟销毁，让特效和音效播放完成
            Destroy(gameObject, 0.5f);
        }
        
        private void DropResources()
        {
            if (resourceDropAmount > 0)
            {
                // 这里可以集成到资源管理系统
                // ResourceManager.Instance.AddPlayerGold(resourceDropAmount);
                Debug.Log($"建筑 {buildingId} 摧毁，掉落 {resourceDropAmount} 资源");
            }
        }
        
        private void DropLoot()
        {
            if (lootDrops != null && lootDrops.Length > 0)
            {
                // 随机掉落物品
                int dropCount = Random.Range(0, 3); // 最多掉落3个物品
                for (int i = 0; i < dropCount; i++)
                {
                    GameObject lootPrefab = lootDrops[Random.Range(0, lootDrops.Length)];
                    if (lootPrefab != null)
                    {
                        Vector3 dropPosition = transform.position + new Vector3(
                            Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f));
                        Instantiate(lootPrefab, dropPosition, Quaternion.identity);
                    }
                }
            }
        }
    }
}


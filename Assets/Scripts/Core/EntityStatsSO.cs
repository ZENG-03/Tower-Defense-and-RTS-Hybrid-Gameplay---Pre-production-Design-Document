using UnityEngine;

namespace TD_RTS.Core
{
    [CreateAssetMenu(menuName = "TD_RTS/EntityStats", fileName = "EntityStatsSO")]
    public class EntityStatsSO : ScriptableObject
    {
        public string id;
        public string displayNameKey; // 本地化键
        public GameObject prefab;
        public int costGold = 100;
        public int costTech = 0;
        public float buildTime = 5f; // 秒
        public int maxHealth = 100;
        [Header("Combat")]
        public int attackDamage = 10;
        public Unit.UnitClass unitClass = Unit.UnitClass.Infantry;

        // 其他数值（攻击/防护等）可按需添加
    }
}

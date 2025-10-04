#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

namespace TD_RTS.Core.EditorTools
{
    public static class GenerateDefaultUnitRoleInfo
    {
        private const string MENU_PATH = "Tools/Unit Roles/生成默认角色数据";
        private static readonly (Unit.UnitType type,string role,float dps,float dura,string[] counters,string[] synergy)[] PRESETS = new []
        {
            (Unit.UnitType.Scout, "侦察", 2f, 3f, new[]{"FogProbe"}, new[]{"Engineer","Tank"}),
            (Unit.UnitType.Engineer, "支援", 1f, 4f, new[]{"StructureWreck"}, new[]{"Scout"}),
            (Unit.UnitType.LightTank, "机动主战", 8f, 8f, new[]{"Scout"}, new[]{"Tank"}),
            (Unit.UnitType.Tank, "重装主战", 10f, 12f, new[]{"LightArmor"}, new[]{"LightTank","Scout"}),
            (Unit.UnitType.HeavyTank, "攻坚", 14f, 18f, new[]{"Structure"}, new[]{"Engineer"}),
            (Unit.UnitType.Fighter, "制空", 9f, 6f, new[]{"Bomber"}, new[]{"Scout"}),
            (Unit.UnitType.Bomber, "轰炸", 16f, 7f, new[]{"Structure"}, new[]{"Fighter"}),
        };

        [MenuItem(MENU_PATH)]
        public static void Generate()
        {
            string folder = "Assets/Resources/UnitRoles";
            if(!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            int created = 0; int skipped = 0;
            foreach(var p in PRESETS)
            {
                string path = $"{folder}/{p.type}_RoleInfo.asset";
                var existing = AssetDatabase.LoadAssetAtPath<UnitRoleInfo>(path);
                if(existing != null){ skipped++; continue; }
                var asset = ScriptableObject.CreateInstance<UnitRoleInfo>();
                asset.unitType = p.type;
                asset.role = p.role;
                asset.dpsScore = p.dps;
                asset.durabilityScore = p.dura;
                asset.counterTags = p.counters;
                asset.synergyTags = p.synergy;
                AssetDatabase.CreateAsset(asset, path);
                created++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[GenerateDefaultUnitRoleInfo] 创建: {created} 跳过(已存在): {skipped} 目录: {folder}");
            if(created>0) Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>("Assets/Resources/UnitRoles");
        }
    }
}
#endif


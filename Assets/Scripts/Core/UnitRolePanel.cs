using UnityEngine;
#if TMP_PRESENT
using TMPro;
#endif
#if UNITY_UI
using UnityEngine.UI;
#endif

namespace TD_RTS.Core
{
    /// <summary>
    /// 简单展示指定 UnitType 的角色评分信息（从 Resources/UnitRoles 加载 UnitRoleInfo）。
    /// 未来可对接正式 UI 系统，这里仅做调试输出与可选文本绑定。
    /// </summary>
    public class UnitRolePanel : MonoBehaviour
    {
        [Header("展示目标")]
        public Unit.UnitType targetType;
        [Header("自动加载时机")] public bool loadOnStart = true;
        [Header("可选文本组件 (优先 TMP)")]
#if TMP_PRESENT
        public TextMeshProUGUI tmpText;
#endif
#if UNITY_UI
        public Text uiText;
#endif
        [TextArea] public string formatted; // 供 Inspector 查看

        private UnitRoleInfo cached;

        void Start(){ if(loadOnStart) Refresh(); }

        [ContextMenu("Refresh Now")] public void Refresh(){ cached = LoadInfo(targetType); if(cached==null){ formatted = $"[UnitRolePanel] 未找到 {targetType} 的 UnitRoleInfo (放置于 Resources/UnitRoles)"; Debug.LogWarning(formatted); ApplyText(); return;} var counters = (cached.counterTags!=null && cached.counterTags.Length>0)? string.Join(", ", cached.counterTags): "-"; var synergies = (cached.synergyTags!=null && cached.synergyTags.Length>0)? string.Join(", ", cached.synergyTags): "-"; formatted = $"Unit: {cached.unitType}\nRole: {cached.role}\nDPS: {cached.dpsScore}\nDurability: {cached.durabilityScore}\nCounters: {counters}\nSynergy: {synergies}"; Debug.Log($"[UnitRolePanel]\n{formatted}"); ApplyText(); }

        UnitRoleInfo LoadInfo(Unit.UnitType t){ var all = Resources.LoadAll<UnitRoleInfo>("UnitRoles"); foreach(var info in all){ if(info!=null && info.unitType==t) return info; } return null; }

        void ApplyText(){
#if TMP_PRESENT
            if(tmpText!=null) tmpText.text = formatted;
#endif
#if UNITY_UI
            if(uiText!=null) uiText.text = formatted;
#endif
        }
    }
}

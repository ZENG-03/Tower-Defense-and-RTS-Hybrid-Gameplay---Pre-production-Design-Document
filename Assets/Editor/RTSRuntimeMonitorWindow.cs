#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Text;

namespace TD_RTS.Core.EditorTools
{
    public class RTSRuntimeMonitorWindow : EditorWindow
    {
        [MenuItem("Tools/RTS/运行时监控窗口")] public static void Open(){ GetWindow<RTSRuntimeMonitorWindow>("RTS Monitor"); }

        private Vector2 scroll;
        private GUIStyle headerStyle;
        private double lastRepaint;
        public float autoRefreshInterval = 0.5f;

        void OnEnable(){ headerStyle = new GUIStyle(EditorStyles.boldLabel){ fontSize = 12 }; }

        void Update(){ // 自动刷新
            if(EditorApplication.isPlaying){ if(EditorApplication.timeSinceStartup - lastRepaint > autoRefreshInterval){ Repaint(); lastRepaint = EditorApplication.timeSinceStartup; } }
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("RTS 运行时监控", headerStyle);
            EditorGUILayout.Space();
            if(!EditorApplication.isPlaying){ EditorGUILayout.HelpBox("进入 Play 模式以查看实时数据", MessageType.Info); return; }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawBatchProductionSection();
            EditorGUILayout.Space();
            DrawAISection();
            EditorGUILayout.Space();
            DrawVisionStats();
            EditorGUILayout.EndScrollView();
        }

        void DrawBatchProductionSection()
        {
            var bps = BatchProductionSystem.Instance;
            EditorGUILayout.LabelField("[批量生产效率]", headerStyle);
            if(bps == null){ EditorGUILayout.LabelField("未找到 BatchProductionSystem 实例"); return; }
            EditorGUILayout.Toggle("启用效率递减", bps.enableEfficiencyDiminish);
            EditorGUILayout.LabelField("模式", bps.IsUsingGlobalEfficiency? "全局" : "按建筑");
            if(bps.IsUsingGlobalEfficiency)
            {
                EditorGUILayout.Slider("全局效率", bps.GlobalEfficiency, 0f,1f);
            }
            else
            {
                foreach(var (building,eff) in bps.EnumerateEfficiencies())
                {
                    if(building==null) continue;
                    EditorGUILayout.Slider($"{building.buildingType}#{building.GetInstanceID()}", eff,0f,1f);
                }
            }
        }

        void DrawAISection()
        {
            var ai = AIManager.Instance;
            EditorGUILayout.LabelField("[AI 战术 / 生产]", headerStyle);
            if(ai == null){ EditorGUILayout.LabelField("未找到 AIManager 实例"); return; }
            var (dS,dL,dH) = ai.GetDesiredTriplet();
            var (tS,tL,tH) = ai.GetTargetsTriplet();
            EditorGUILayout.LabelField($"期望编制(Scouts/Light/Heavy): {dS}/{dL}/{dH}");
            EditorGUILayout.LabelField($"目标编制(动态评估): {tS}/{tL}/{tH}");
            // 战术模式
            EditorGUILayout.LabelField("战术模式", ai.IsTacticActive ? ai.CurrentTacticName : "None");
            if(ai.IsTacticActive)
            {
                float remain = ai.TacticRemaining; float pct = Mathf.Approximately(ai.tacticDuration,0f)?0f: (1f - remain/ai.tacticDuration);
                Rect r = GUILayoutUtility.GetRect(100,18); EditorGUI.ProgressBar(r, pct, $"战术进度 {(pct*100f):F0}% 剩余 {remain:F1}s");
            }
            // 暴兵模式
            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("暴兵模式", ai.IsMassProductionActive ? ai.MassModeName : "None");
            if(ai.IsMassProductionActive && ai.MassProductionDuration > 0.01f)
            {
                float mpPct = Mathf.Clamp01(ai.MassProductionElapsed / ai.MassProductionDuration);
                float mRemain = ai.MassRemaining;
                Rect r2 = GUILayoutUtility.GetRect(100,18); EditorGUI.ProgressBar(r2, mpPct, $"暴兵进度 {(mpPct*100f):F0}% 剩余 {mRemain:F1}s");
            }
        }

        void DrawVisionStats()
        {
            EditorGUILayout.LabelField("[视野 / FOW]", headerStyle);
            var vision = VisionSystem.Instance;
            var fow = FogOfWarSystem.Instance;
            if(vision == null){ EditorGUILayout.LabelField("未找到 VisionSystem"); }
            else
            {
                int playerVisible = 0; int aiVisible = 0;
                foreach(var _ in vision.GetVisibleUnits(TD_RTS.Core.GameEntity.Owner.Player)) playerVisible++;
                foreach(var _ in vision.GetVisibleUnits(TD_RTS.Core.GameEntity.Owner.AI)) aiVisible++;
                EditorGUILayout.LabelField($"玩家可见敌方单位数: {playerVisible}");
                EditorGUILayout.LabelField($"AI 可见玩家单位数: {aiVisible}");
            }
            if(fow == null){ EditorGUILayout.LabelField("未找到 FogOfWarSystem"); }
            else
            {
                float vis = fow.GetVisibleRatio()*100f; float exp = fow.GetExploredRatio()*100f;
                EditorGUILayout.LabelField($"FOW 可见占比: {vis:F2}%  探索占比: {exp:F2}%");
                // mini bars
                Rect r1 = GUILayoutUtility.GetRect(100,12); EditorGUI.ProgressBar(r1, vis/100f, "Visible");
                Rect r2 = GUILayoutUtility.GetRect(100,12); EditorGUI.ProgressBar(r2, exp/100f, "Explored");
            }
        }
    }
}
#endif

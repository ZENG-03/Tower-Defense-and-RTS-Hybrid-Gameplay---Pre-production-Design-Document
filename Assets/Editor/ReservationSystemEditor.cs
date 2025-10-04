using UnityEngine;
using UnityEditor;
using TD_RTS.Core;
using System.Collections.Generic;

namespace TD_RTS.Editor
{
    /// <summary>
    /// 预占位系统编辑器工具
    /// </summary>
    public class ReservationSystemEditor : EditorWindow
    {
        private ReservationSystem reservationSystem;
        private Vector2 scrollPosition;
        private bool showStats = true;
        private bool showReservations = true;
        private bool showTools = true;
        
        [MenuItem("TD-RTS/预占位系统管理")]
        public static void ShowWindow()
        {
            GetWindow<ReservationSystemEditor>("预占位系统管理");
        }
        
        private void OnEnable()
        {
            reservationSystem = ReservationSystem.Instance;
        }
        
        private void OnGUI()
        {
            if (reservationSystem == null)
            {
                EditorGUILayout.HelpBox("预占位系统未找到，请确保场景中存在 ReservationSystem 组件。", MessageType.Warning);
                
                if (GUILayout.Button("创建预占位系统"))
                {
                    CreateReservationSystem();
                }
                return;
            }
            
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            DrawHeader();
            
            if (showStats)
            {
                DrawStats();
            }
            
            if (showReservations)
            {
                DrawReservations();
            }
            
            if (showTools)
            {
                DrawTools();
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawHeader()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("预占位系统管理", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            showStats = EditorGUILayout.Foldout(showStats, "统计信息");
            showReservations = EditorGUILayout.Foldout(showReservations, "预占位列表");
            showTools = EditorGUILayout.Foldout(showTools, "工具");
            
            EditorGUILayout.Space();
        }
        
        private void DrawStats()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("系统统计", EditorStyles.boldLabel);
            
            var stats = reservationSystem.GetStats();
            
            EditorGUILayout.LabelField($"总预占位数: {stats.totalReservations}");
            EditorGUILayout.LabelField($"待确认: {stats.pendingReservations}");
            EditorGUILayout.LabelField($"已确认: {stats.confirmedReservations}");
            EditorGUILayout.LabelField($"已过期: {stats.expiredReservations}");
            EditorGUILayout.LabelField($"已取消: {stats.cancelledReservations}");
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawReservations()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("预占位列表", EditorStyles.boldLabel);

            var reservations = reservationSystem.GetAllReservations(includeExpired: true);

            if (reservations.Count == 0)
            {
                EditorGUILayout.LabelField("暂无预占位记录");
            }
            else
            {
                foreach (var r in reservations)
                {
                    EditorGUILayout.BeginVertical("box");
                    EditorGUILayout.LabelField($"ID: {r.id}");
                    EditorGUILayout.LabelField($"位置: {r.position}");
                    EditorGUILayout.LabelField($"所有者: {r.owner}");
                    EditorGUILayout.LabelField($"用途: {r.purpose}");
                    EditorGUILayout.LabelField($"优先级: {r.priority}");
                    EditorGUILayout.LabelField($"状态: {r.status}");
                    EditorGUILayout.LabelField($"创建时间: {r.createdAt:F2}");
                    EditorGUILayout.LabelField($"过期时间: {r.expiresAt:F2}");
                    EditorGUILayout.EndVertical();
                }
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawTools()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("工具", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("清理过期预占位"))
            {
                reservationSystem.CleanupExpiredReservationsNow();
            }
            
            if (GUILayout.Button("清除所有预占位"))
            {
                if (EditorUtility.DisplayDialog("确认", "确定要清除所有预占位吗？", "确定", "取消"))
                {
                    reservationSystem.ClearAllReservations();
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("保存到磁盘"))
            {
                reservationSystem.SaveToDisk();
                EditorUtility.DisplayDialog("完成", "已保存到磁盘。", "确定");
            }
            
            if (GUILayout.Button("从磁盘加载"))
            {
                reservationSystem.LoadFromDisk();
                EditorUtility.DisplayDialog("完成", "已从磁盘加载。", "确定");
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("验证数据完整性"))
            {
                var issues = reservationSystem.ValidateDataIntegrity();
                if (issues.Count == 0)
                {
                    EditorUtility.DisplayDialog("校验结果", "数据完整性校验通过。", "确定");
                }
                else
                {
                    EditorUtility.DisplayDialog("校验问题", string.Join("\n", issues.ToArray()), "确定");
                }
            }
            
            if (GUILayout.Button("生成报告"))
            {
                var report = reservationSystem.GenerateReport();
                EditorUtility.DisplayDialog("预占位系统报告", report, "确定");
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
        }
        
        private void CreateReservationSystem()
        {
            GameObject go = new GameObject("ReservationSystem");
            go.AddComponent<ReservationSystem>();
            Selection.activeGameObject = go;
        }
        
        private void CleanupExpiredReservations()
        {
            // 这里需要调用私有方法，实际项目中需要添加公共接口
            EditorUtility.DisplayDialog("提示", "清理过期预占位功能需要添加公共接口。", "确定");
        }
        
        private void SaveReservationsToDisk()
        {
            // 这里需要调用私有方法，实际项目中需要添加公共接口
            EditorUtility.DisplayDialog("提示", "保存到磁盘功能需要添加公共接口。", "确定");
        }
        
        private void LoadReservationsFromDisk()
        {
            // 这里需要调用私有方法，实际项目中需要添加公共接口
            EditorUtility.DisplayDialog("提示", "从磁盘加载功能需要添加公共接口。", "确定");
        }
        
        private void ValidateReservationData()
        {
            // 验证预占位数据的完整性
            EditorUtility.DisplayDialog("提示", "数据验证功能需要实现。", "确定");
        }
        
        private void GenerateReport()
        {
            // 生成预占位系统报告
            var stats = reservationSystem.GetStats();
            string report = $"预占位系统报告\n" +
                          $"生成时间: {System.DateTime.Now}\n" +
                          $"总预占位数: {stats.totalReservations}\n" +
                          $"待确认: {stats.pendingReservations}\n" +
                          $"已确认: {stats.confirmedReservations}\n" +
                          $"已过期: {stats.expiredReservations}\n" +
                          $"已取消: {stats.cancelledReservations}";
            
            EditorUtility.DisplayDialog("预占位系统报告", report, "确定");
        }
    }
    
    /// <summary>
    /// 预占位系统菜单项
    /// </summary>
    public static class ReservationSystemMenuItems
    {
        [MenuItem("TD-RTS/预占位系统/清理过期预占位")]
        public static void ClearExpiredReservations()
        {
            var system = ReservationSystem.Instance;
            if (system != null)
            {
                // 这里需要添加公共接口
                EditorUtility.DisplayDialog("提示", "清理过期预占位功能需要添加公共接口。", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "预占位系统未找到。", "确定");
            }
        }
        
        [MenuItem("TD-RTS/预占位系统/清除所有预占位")]
        public static void ClearAllReservations()
        {
            var system = ReservationSystem.Instance;
            if (system != null)
            {
                if (EditorUtility.DisplayDialog("确认", "确定要清除所有预占位吗？", "确定", "取消"))
                {
                    system.ClearAllReservations();
                    EditorUtility.DisplayDialog("完成", "所有预占位已清除。", "确定");
                }
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "预占位系统未找到。", "确定");
            }
        }
        
        [MenuItem("TD-RTS/预占位系统/显示统计信息")]
        public static void ShowStats()
        {
            var system = ReservationSystem.Instance;
            if (system != null)
            {
                var stats = system.GetStats();
                string message = $"总预占位数: {stats.totalReservations}\n" +
                               $"待确认: {stats.pendingReservations}\n" +
                               $"已确认: {stats.confirmedReservations}\n" +
                               $"已过期: {stats.expiredReservations}\n" +
                               $"已取消: {stats.cancelledReservations}";
                
                EditorUtility.DisplayDialog("预占位系统统计", message, "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("错误", "预占位系统未找到。", "确定");
            }
        }
    }
}

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using System.Linq;
using Game.Combat;

public class BatchConfigureUnitPrefabs
{
    [MenuItem("Tools/Batch Configure Unit Prefabs (Add NavMeshAgent)")]
    public static void RunBatchConfigure()
    {
        // Find all prefabs in Assets
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        int processed = 0;
        int changed = 0;

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null) continue;

            // Load contents for editing to support nested prefabs
            GameObject editable = PrefabUtility.LoadPrefabContents(path);
            bool prefabChanged = false;

            // find Unit components in the prefab (including children)
            var units = editable.GetComponentsInChildren<Unit>(true);
            if (units != null && units.Length > 0)
            {
                processed++;
                foreach (var unit in units)
                {
                    var go = unit.gameObject;
                    var agent = go.GetComponent<NavMeshAgent>();
                    if (agent == null)
                    {
                        // 添加 NavMeshAgent 以便运行时使用导航组件移动单位（批量自动化步骤）
                        agent = go.AddComponent<NavMeshAgent>();
                        prefabChanged = true;
                    }

                    // Set reasonable defaults from Unit properties
                    try
                    {
                        // 将 Unit 的 moveSpeed 映射为 NavMeshAgent.speed；若没有则使用默认值
                        agent.speed = unit.moveSpeed > 0 ? unit.moveSpeed : 3f;
                    }
                    catch
                    {
                        agent.speed = 3f;
                    }

                    // stopping distance near attack range
                    float stopping = 0.1f;
                    try { stopping = Mathf.Max(0.1f, unit.attackRange * 0.9f); } catch { stopping = 0.1f; }
                    agent.stoppingDistance = stopping;

                    // reasonable defaults
                    // 注：这些默认值可根据单位大小/玩法需求调整，目的在于快速为大量预制体配置可用的导航参数
                    agent.acceleration = Mathf.Max(8f, agent.speed * 4f);
                    agent.angularSpeed = 120f;
                    agent.radius = 0.3f;
                    agent.height = 1.6f;
                    agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQuality;
                    agent.avoidancePriority = 50;

                    // Ensure agent update flags
                    agent.updateRotation = true;
                    agent.updateUpAxis = true;
                    agent.updatePosition = true;
                }
            }

            if (prefabChanged)
            {
                PrefabUtility.SaveAsPrefabAsset(editable, path);
                changed++;
            }

            PrefabUtility.UnloadPrefabContents(editable);
        }

        Debug.Log($"Batch Configure Units: processed {processed} prefabs, modified {changed} prefabs.");
    }

    [MenuItem("Tools/Batch Configure Unit Prefabs (Add NavMeshAgent)", true)]
    public static bool RunBatchConfigure_Validate()
    {
        // always enabled
        return true;
    }
}
#endif

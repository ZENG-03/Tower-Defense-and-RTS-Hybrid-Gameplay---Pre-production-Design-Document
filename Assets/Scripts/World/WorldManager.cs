using System.IO;
using UnityEngine;

// 简单的 World 加载器示例：从 Resources/world_example_descriptor.json 加载并在场景中可视化 POI（Gizmos）
public class WorldManager : MonoBehaviour
{
    public string resourcePath = "world_example_descriptor"; // 资源位于 Resources/world_example_descriptor.json（不含扩展名）
    public WorldDescriptor world;

    void Start()
    {
        LoadWorld();
    }

    public void LoadWorld()
    {
        TextAsset ta = Resources.Load<TextAsset>(resourcePath);
        if (ta == null)
        {
            Debug.LogWarning("Resources 中未找到 world_example_descriptor.json");
            return;
        }

        world = JsonUtility.FromJson<WorldDescriptor>(ta.text);
        Debug.Log($"已加载地图: {world.worldName}，区域数量: {world.regions?.Count ?? 0}");
    }

    void OnDrawGizmos()
    {
        if (world == null || world.regions == null) return;
        Gizmos.color = Color.cyan;
        foreach (var r in world.regions)
        {
            if (r.nodes == null) continue;
            foreach (var n in r.nodes)
            {
                Vector3 pos = new Vector3(n.x, 0f, n.y);
                Gizmos.DrawSphere(pos, 0.3f);
                #if UNITY_EDITOR
                UnityEditor.Handles.Label(pos + Vector3.up*0.4f, n.name);
                #endif
            }
        }
    }
}

using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 地形管理器
    /// 负责地形效果和单位移动修正
    /// </summary>
    public class TerrainManager : MonoBehaviour
    {
        [Header("地形配置")]
        public float defaultTerrainModifier = 1.0f;
        public float forestModifier = 0.8f;
        public float waterModifier = 0.6f;
        public float mountainModifier = 0.7f;

        [Header("Terrain sampling settings")]
        public float waterHeightThreshold = 0.5f; // world-space height below which considered water (fallback)
        public float mountainSteepnessThreshold = 30f; // degrees
        public float treeSearchRadius = 3f; // meters to look for nearby trees

        // 单例
        public static TerrainManager Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 获取指定位置的地形修正值
        /// 优先使用场景中的 Terrain（如果存在），否则回退到简单的坐标判定
        /// </summary>
        /// <param name="position">世界坐标位置</param>
        /// <param name="unitClass">单位类型</param>
        /// <returns>地形修正倍数</returns>
        public float GetTerrainModifier(Vector3 position, Unit.UnitClass unitClass)
        {
            var terrain = Terrain.activeTerrain;
            if (terrain != null && terrain.terrainData != null)
            {
                var data = terrain.terrainData;
                // convert world pos to normalized terrain coords
                Vector3 terrainPos = position - terrain.GetPosition();
                float normX = Mathf.InverseLerp(0f, data.size.x, terrainPos.x);
                float normZ = Mathf.InverseLerp(0f, data.size.z, terrainPos.z);

                // clamp to valid range
                normX = Mathf.Clamp01(normX);
                normZ = Mathf.Clamp01(normZ);

                // sample height
                float height = terrain.SampleHeight(position) + terrain.GetPosition().y;

                // sample steepness
                float steepness = data.GetSteepness(normX, normZ);

                // check tree instances nearby (considered forest)
                bool nearTree = false;
                var trees = data.treeInstances;
                if (trees != null && trees.Length > 0)
                {
                    // convert tree positions to world and check distance
                    for (int i = 0; i < trees.Length; i++)
                    {
                        var ti = trees[i];
                        Vector3 treeWorld = new Vector3(
                            terrain.GetPosition().x + ti.position.x * data.size.x,
                            terrain.GetPosition().y + ti.position.y * data.size.y,
                            terrain.GetPosition().z + ti.position.z * data.size.z
                        );
                        if (Vector3.Distance(treeWorld, position) <= treeSearchRadius)
                        {
                            nearTree = true;
                            break;
                        }
                    }
                }

                // classification: water (by low height) -> forest (near tree) -> mountain (steep) -> default
                if (height <= terrain.GetPosition().y + waterHeightThreshold)
                {
                    return waterModifier;
                }
                else if (nearTree)
                {
                    return forestModifier;
                }
                else if (steepness >= mountainSteepnessThreshold)
                {
                    return mountainModifier;
                }
                else
                {
                    return defaultTerrainModifier;
                }
            }
            else
            {
                // 备选：根据世界坐标做简单判断（原有行为）
                float x = position.x;
                float z = position.z;

                if (Mathf.Abs(x) < 5f && Mathf.Abs(z) < 5f)
                {
                    // 中心区域 - 平原
                    return defaultTerrainModifier;
                }
                else if (x > 10f || z > 10f)
                {
                    // 边缘区域 - 森林
                    return forestModifier;
                }
                else if (x < -10f || z < -10f)
                {
                    // 另一侧边缘 - 山地
                    return mountainModifier;
                }
                else
                {
                    // 其他区域 - 默认
                    return defaultTerrainModifier;
                }
            }
        }
        
        /// <summary>
        /// 检查位置是否可通行
        /// </summary>
        /// <param name="position">世界坐标位置</param>
        /// <param name="unitClass">单位类型</param>
        /// <returns>是否可通行</returns>
        public bool IsPositionWalkable(Vector3 position, Unit.UnitClass unitClass)
        {
            // 简化实现：所有位置都可通行
            // 在实际项目中，这里应该检查地形类型、障碍物等
            return true;
        }
        
        /// <summary>
        /// 检查位置是否可建造
        /// </summary>
        /// <param name="position">世界坐标位置</param>
        /// <returns>是否可建造</returns>
        public bool IsPositionBuildable(Vector3 position)
        {
            // 简化实现：所有位置都可建造
            // 在实际项目中，这里应该检查地形类型、已有建筑等
            return true;
        }
    }
}

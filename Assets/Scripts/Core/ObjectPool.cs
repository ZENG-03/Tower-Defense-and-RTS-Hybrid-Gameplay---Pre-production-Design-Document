using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    // 对象池：减少频繁 Instantiate/Destroy 带来的性能开销
    // 说明：此实现以 prefab 对象为 key，将回收实例保存在队列中。
    // 注意：该池为简单实现，未限制最大池容量，未自动清理不可达对象，且非线程安全（仅主线程使用）。
    public class ObjectPool : MonoBehaviour
    {
        public static ObjectPool Instance { get; private set; }

        // 以 prefab 为键，队列保存回收的实例
        private readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();

        private void Awake()
        {
            // 单例，场景中只应存在一个 ObjectPool
            if (Instance == null) Instance = this; else Destroy(gameObject);
        }

        /// <summary>
        /// 从对象池取出实例（或实例化新对象）
        /// prefab: 源预制体，用于寻找对应的池
        /// pos/rot: 放置位置与旋转
        /// 返回：激活且设置好位置的 GameObject 实例，或者当 prefab 为 null 时返回 null
        /// </summary>
        public GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            if (prefab == null) return null;

            if (!pools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>();
                pools[prefab] = q;
            }

            GameObject go = null;
            while (q.Count > 0)
            {
                var candidate = q.Dequeue();
                if (candidate != null)
                {
                    go = candidate;
                    break;
                }
            }

            if (go == null)
            {
                // 池中没有可用实例，实例化新对象
                go = Instantiate(prefab, pos, rot);
            }
            else
            {
                // 复用对象：重设变换并激活
                go.transform.position = pos;
                go.transform.rotation = rot;
                go.SetActive(true);
            }

            return go;
        }

        /// <summary>
        /// 判断对象池是否可以为指定 prefab 提供一个实例（非严格检查，仅用于提前判断）。
        /// 说明：该方法返回 true 表示传入的 prefab 非空；Spawn 本身在池为空时会实例化新对象，因此 CanSpawn 主要做调用侧的快速检查。
        /// </summary>
        public bool CanSpawn(GameObject prefab)
        {
            return prefab != null;
        }

        /// <summary>
        /// 回收实例到池中
        /// prefab: 对应的预制体 key（应与 Spawn 中使用一致）
        /// instance: 需要回收的实例
        /// </summary>
        public void Despawn(GameObject prefab, GameObject instance)
        {
            if (prefab == null || instance == null) return;
            instance.SetActive(false);
            if (!pools.TryGetValue(prefab, out var q))
            {
                q = new Queue<GameObject>();
                pools[prefab] = q;
            }
            q.Enqueue(instance);
        }
    }
}

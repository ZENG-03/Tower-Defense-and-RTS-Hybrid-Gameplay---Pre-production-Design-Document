using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 简单的对象池：用于池化投射物与特效，减少高频 Instantiate/Destroy
    /// 使用方式：ProjectilePool.Instance.SpawnProjectile(...) / SpawnVFX(...)
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        public static ProjectilePool Instance { get; private set; }

        // 池容器
        private readonly Queue<GameObject> projectilePool = new Queue<GameObject>();
        private readonly Queue<GameObject> vfxPool = new Queue<GameObject>();

        // 预制体引用（优先从 Resources 加载）
        public GameObject projectilePrefab;
        public GameObject explosionPrefab;

        // 可配置参数：预热数量与 VFX 自动回收时间
        [Header("池参数")]
        [Tooltip("启动时预先创建的投射物数量，可减少运行时首次分配开销，设为0可禁用预热")]
        public int prewarmProjectileCount = 10;

        [Tooltip("生成一次性 VFX 后自动回收的秒数")]
        public float vfxAutoReleaseTime = 0.7f;

        // 容器物体，方便场景整理
        private Transform poolRoot;

        void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(this.gameObject);

            poolRoot = new GameObject("_ProjectilePool").transform;
            poolRoot.SetParent(transform, false);

            // 尝试加载默认预制体
            if (projectilePrefab == null)
            {
                projectilePrefab = Resources.Load<GameObject>("Prefabs/Projectile");
            }
            if (explosionPrefab == null)
            {
                explosionPrefab = Resources.Load<GameObject>("Prefabs/Effects/Explosion");
            }

            // 预热投射物对象（如果配置了数量）
            if (prewarmProjectileCount > 0)
            {
                for (int i = 0; i < prewarmProjectileCount; i++)
                {
                    GameObject go = null;
                    if (projectilePrefab != null)
                    {
                        go = Instantiate(projectilePrefab, poolRoot);
                    }
                    else
                    {
                        go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        var col = go.GetComponent<Collider>(); if (col != null) col.isTrigger = true;
                        go.transform.SetParent(poolRoot, true);
                    }

                    go.SetActive(false);
                    projectilePool.Enqueue(go);
                }
            }
        }

        /// <summary>
        /// 从池中弹出或创建投射物并初始化
        /// </summary>
        public GameObject SpawnProjectile(Vector3 position, Transform target, int damage, float speed, float lifetime, Unit owner,
            bool homing = true, bool area = false, float areaR = 0f, int penetration = 0, float falloff = 1f, float retargetR = 0f)
        {
            GameObject go = null;
            if (projectilePool.Count > 0)
            {
                go = projectilePool.Dequeue();
                go.SetActive(true);
            }
            else if (projectilePrefab != null)
            {
                go = Instantiate(projectilePrefab, position, Quaternion.identity);
            }
            else
            {
                // 最后回退：简单球体
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.position = position;
                var col = go.GetComponent<Collider>(); if (col != null) col.isTrigger = true;
            }

            go.transform.position = position;
            go.transform.SetParent(poolRoot, true);

            var proj = go.GetComponent<Projectile>();
            if (proj == null) proj = go.AddComponent<Projectile>();
            proj.Initialize(target, damage, speed, lifetime, owner, true, homing, area, areaR, penetration, falloff, retargetR);

            return go;
        }

        /// <summary>
        /// 生成一次性视觉特效（池化）
        /// </summary>
        public GameObject SpawnVFX(Vector3 position)
        {
            GameObject go = null;
            if (vfxPool.Count > 0)
            {
                go = vfxPool.Dequeue();
                go.SetActive(true);
            }
            else if (explosionPrefab != null)
            {
                go = Instantiate(explosionPrefab, position, Quaternion.identity);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.localScale = Vector3.one * 0.5f;
                var rend = go.GetComponent<Renderer>(); if (rend != null) rend.material.color = Color.yellow;
            }

            go.transform.position = position;
            go.transform.SetParent(poolRoot, true);

            // 自动回收（使用可配置的回收时间）
            StartCoroutine(AutoReleaseAfter(go, vfxAutoReleaseTime));
            return go;
        }

        System.Collections.IEnumerator AutoReleaseAfter(GameObject go, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Release(go);
        }

        /// <summary>
        /// 回收对象到对应池
        /// </summary>
        public void Release(GameObject go)
        {
            if (go == null) return;

            // 尝试识别是不是投射物（有 Projectile 组件）
            if (go.GetComponent<Projectile>() != null)
            {
                go.SetActive(false);
                projectilePool.Enqueue(go);
            }
            else
            {
                // 视为 VFX
                go.SetActive(false);
                vfxPool.Enqueue(go);
            }
        }
    }
}

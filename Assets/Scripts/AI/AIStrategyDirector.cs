// 新增文件: Assets/Scripts/AI/AIStrategyDirector.cs
// 说明: AI 主循环示例，每隔一段时间扫描场景中的 CapturePointComponent 并通过 AIStrategyManager 做出决策

using System.Collections.Generic;
using UnityEngine;

namespace TD_RTS.AI
{
    public class AIStrategyDirector : MonoBehaviour
    {
        [Tooltip("评估间隔（秒）")]
        public float evaluationInterval = 5f;

        public AIStrategyManager manager;

        // 可选的 transport 原型（用于估算燃料等），测试/示例用途
        public Unit transportPrototype;

        private float timer = 0f;

        void Start()
        {
            if (manager == null)
            {
                manager = GetComponent<AIStrategyManager>();
                if (manager == null)
                    manager = gameObject.AddComponent<AIStrategyManager>();
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer >= evaluationInterval)
            {
                EvaluateAllNow(transportPrototype);
                timer = 0f;
            }
        }

        /// <summary>
        /// 立即评估场景中所有 CapturePointComponent 并返回每个点的建议行动（测试友好）
        /// </summary>
        public Dictionary<CapturePointComponent, CaptureAction> EvaluateAllNow(Unit transport)
        {
            var result = new Dictionary<CapturePointComponent, CaptureAction>();
            var points = FindObjectsOfType<CapturePointComponent>();
            if (points == null || points.Length == 0) return result;

            // 创建一个 MapGrid 示例（理想情况下使用场景中的 MapGrid 实例；这里为了简单测试使用新建）
            var grid = new MapGrid(64);

            foreach (var cp in points)
            {
                var p = cp.ToCapturePoint();
                var action = manager.EvaluateAndDecide(grid, p, transport);
                Debug.LogFormat("AIStrategyDirector: 占领点 {0} 建议动作 -> {1}", cp.tilePosition, action);
                result[cp] = action;
            }

            return result;
        }
    }
}

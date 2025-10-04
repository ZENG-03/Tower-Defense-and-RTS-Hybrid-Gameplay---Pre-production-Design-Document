using UnityEngine;
using UnityEngine.UI;
using System;

namespace TD_RTS.Core
{
    // 生产器列表项的 UI 表示（基于 prefab，可由设计师自定义）
    // 说明（契约）：
    // - 输入：调用者通过 Bind(Building) 绑定一个建筑实例
    // - 输出：在 UI 上展示建筑的 id、生产队列数量及每个队列项（可选）
    // - 错误模式：当绑定的 Building 为 null 或未包含 SimpleProducer 组件时，显示为空或队列为 0
    // - 注意：此类仅负责视图更新，不直接修改生产器的核心逻辑（仅在取消按钮回调时调用 producer 方法）
    public class ProducerItemView : MonoBehaviour
    {
        public Text titleText;
        public Text queueCountText;
        public Button selectButton;
        public RectTransform queueItemsContainer; // 可选：用于列出队列中每一项
        public GameObject queueItemPrefab; // 小型预制体，显示名称 + 预计时间 + 取消按钮

        private Building boundBuilding;
        private SimpleProducer boundProducer;

        // 绑定一个建筑并刷新视图
        public void Bind(Building b)
        {
            boundBuilding = b;
            boundProducer = b != null ? b.GetComponent<SimpleProducer>() : null;
            Refresh();

            if (selectButton != null)
            {
                selectButton.onClick.RemoveAllListeners();
                // 点击时平滑聚焦到目标建筑（优先使用 CameraSmooth，如不可用则直接设置主相机位置）
                selectButton.onClick.AddListener(() => {
                    // 使用 CameraSmooth 平滑聚焦到建筑
                    if (boundBuilding != null)
                    {
                        var cs = Object.FindObjectOfType<CameraSmooth>();
                        if (cs != null)
                        {
                            // CameraSmooth.Focus(transform, distance, height, duration)
                            cs.Focus(boundBuilding.transform, 8f, 8f, 0.6f);
                        }
                        else if (Camera.main != null)
                        {
                            // 作为回退方案：直接设置主相机位置并 LookAt 建筑
                            var cam = Camera.main.transform;
                            cam.position = boundBuilding.transform.position + new Vector3(0f, 8f, -8f);
                            cam.LookAt(boundBuilding.transform);
                        }
                    }
                });
            }
        }

        // 刷新视图内容（可安全被外部反复调用）
        public void Refresh()
        {
            if (titleText != null)
            {
                // 显示绑定的建筑 id，如果未绑定则显示 (none)
                titleText.text = boundBuilding != null ? boundBuilding.entityId : "(none)";
            }

            if (queueCountText != null)
            {
                // 显示队列长度，若未绑定 producer 则显示 0
                queueCountText.text = boundProducer != null ? $"Q:{boundProducer.GetQueueCount()}" : "Q:0";
            }

            // 可选：列出每个队列项
            if (queueItemsContainer != null && queueItemPrefab != null && boundProducer != null)
            {
                // 清理容器下的所有子项（在 UI 更新时重建列表）
                // 注意：这里使用 Destroy 在运行时移除 UI 元素是常见做法；若在编辑器频繁调用，可能影响性能，可考虑对象池优化
                foreach (Transform t in queueItemsContainer) Destroy(t.gameObject);

                var items = boundProducer.GetQueueItems();
                for (int i = 0; i < items.Length; i++)
                {
                    var go = Instantiate(queueItemPrefab, queueItemsContainer);
                    var qView = go.GetComponent<QueueItemView>();
                    if (qView != null)
                    {
                        // 如果预制体包含专门的 QueueItemView，则使用它的绑定方法
                        qView.Bind(boundProducer, i, items[i]);
                    }
                    else
                    {
                        // 否则尝试读取子 Text/Button 并手动填充
                        var txt = go.GetComponentInChildren<Text>();
                        if (txt != null)
                        {
                            // items[i] 可能包含 displayNameKey 或 id，优先显示 displayNameKey
                            string name = items[i].displayNameKey ?? items[i].id;
                            float eta = boundProducer.GetETAForIndex(i);
                            txt.text = $"{name} ({eta:0.0}s)";
                        }

                        var btn = go.GetComponentInChildren<Button>();
                        // 注意闭包捕获：必须把索引拷贝到局部变量中，否则所有回调会捕获到循环结束后的 i 值
                        int idx = i;
                        if (btn != null)
                            btn.onClick.AddListener(() => { boundProducer.CancelAtIndex(idx, true); Refresh(); });
                    }
                }
            }
        }
    }
}

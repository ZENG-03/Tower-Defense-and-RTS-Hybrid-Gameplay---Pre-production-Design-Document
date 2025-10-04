using UnityEngine;
using UnityEngine.UI;

namespace TD_RTS.Core
{
    // 生产面板视图（供设计师在编辑器中布局，脚本暴露用于绑定 UI 元素）
    public class ProductionHUDView : MonoBehaviour
    {
        [Header("Top")]
        public Text selectedNameText;

        [Header("Producers list")]
        public RectTransform producersContainer;
        public GameObject producerItemPrefab; // item with ProducerItemView

        [Header("Detail")]
        public Text queueText;
        public Slider progressSlider;
        public Text progressText;

        [Header("Buttons")]
        public Button cancelButton;
        public Button cancelAllButton;
        public Button refreshButton;

        private void Awake()
        {
            // 此脚本主要作为 UI 合约使用，运行时不需要额外初始化
        }
    }
}

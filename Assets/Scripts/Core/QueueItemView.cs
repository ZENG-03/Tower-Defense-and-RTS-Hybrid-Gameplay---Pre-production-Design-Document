using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TD_RTS.Core
{
    // 表示生产队列中的单个项的视图
    // 支持显示名称 + ETA，并支持拖拽重排（通过 UI 调用 SimpleProducer.MoveItem）
    public class QueueItemView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Text labelText;
        public Button cancelButton;

        // 可选的圆形进度图（fillAmount）和数值 ETA 文本，便于设计师友好显示
        public Image progressRing; // 应使用 Fill Method = Radial 360
        public Text etaText; // 显示剩余秒数的辅助文本

        private SimpleProducer producer;
        private int index; // bind 时在 producer 队列中的索引
        private Canvas parentCanvas;
        private RectTransform rect;
        private Vector2 originalPos;
        private Transform originalParent;
        private ScrollRect parentScrollRect;
        private GameObject placeholder;
        private int originalSiblingIndex;
        
        // 增强的拖拽指示器
        private GameObject dropIndicator;
        private Image dropIndicatorImage;
        private bool isDragging = false;
        
        // 自动滚动配置
        private bool enableAutoScroll = true;
        private float autoScrollSpeed = 500f;
        private float autoScrollZone = 50f;
        
        // 拖拽稳定性配置
        private float dragStabilityThreshold = 10f;
        private Vector2 lastDragPosition;
        private float dragStartTime;
        
        // 占位指示器配置
        private Color placeholderColor = new Color(1f, 0.8f, 0.2f, 0.3f);
        private float placeholderScale = 1.05f;

        // 动画平滑
        private float displayedETA = 0f;
        private float displayedProgress = 0f;
        private float targetETA = 0f;
        private float targetProgress = 0f;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            parentCanvas = GetComponentInParent<Canvas>();
            parentScrollRect = GetComponentInParent<ScrollRect>();
        }

        public void Bind(SimpleProducer producer, int index, EntityStatsSO stats)
        {
            this.producer = producer;
            this.index = index;
            if (rect == null) rect = GetComponent<RectTransform>();
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
            if (parentScrollRect == null) parentScrollRect = GetComponentInParent<ScrollRect>();

            UpdateDisplayImmediate(stats);
        }

        private void UpdateDisplayImmediate(EntityStatsSO stats)
        {
            string name = stats != null ? (stats.displayNameKey ?? stats.id) : "(item)";
            float eta = producer != null ? producer.GetETAForIndex(index) : 0f;
            targetETA = eta;
            targetProgress = 0f;
            if (producer != null)
            {
                // 计算相对于 ETA 的进度：如果 ETA 为零，则进度为 1
                targetProgress = targetETA > 0f ? Mathf.Clamp01(1f - (producer.GetETAForIndex(index) / Mathf.Max(0.001f, producer.GetETAForIndex(index)))) : 1f;
            }

            if (labelText != null)
            {
                labelText.text = name; // 保持 ETA 分开（动画处理）
            }

            if (etaText != null)
            {
                etaText.text = $"{eta:0.0}s";
                displayedETA = eta; // 初始化显示值
            }

            if (progressRing != null)
            {
                progressRing.fillAmount = 0f;
                displayedProgress = 0f;
            }
        }

        private void Update()
        {
            // 平滑地动画 ETA 和圆形进度
            if (producer != null)
            {
                float realETA = producer.GetETAForIndex(index);
                targetETA = realETA;
                // 仅对队列头部（index==0）显示进度
                if (index == 0)
                {
                    // SimpleProducer 通过事件公开 GetCurrentProgress；如果可用，使用其方法
                    targetProgress = Mathf.Clamp01(producer.GetCurrentProgress());
                }
                else
                {
                    targetProgress = 0f;
                }
            }

            // 简单平滑处理
            displayedETA = Mathf.MoveTowards(displayedETA, targetETA, Time.deltaTime * 4f);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.deltaTime * 3f);

            if (etaText != null)
            {
                etaText.text = $"{displayedETA:0.0}s";
            }
            if (progressRing != null)
            {
                progressRing.fillAmount = Mathf.Clamp01(displayedProgress);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            isDragging = true;
            originalParent = transform.parent;
            if (rect == null) rect = GetComponent<RectTransform>();
            originalPos = rect.anchoredPosition;
            originalSiblingIndex = transform.GetSiblingIndex();

            // 记录拖拽开始信息
            lastDragPosition = eventData.position;
            dragStartTime = Time.time;

            // 创建增强的占位符
            CreatePlaceholder();
            
            // 创建拖拽指示器
            CreateDropIndicator();

            // 移动到顶层画布以便自由拖动
            if (parentCanvas != null)
            {
                transform.SetParent(parentCanvas.transform, true);
            }
            var cg = gameObject.GetComponent<CanvasGroup>(); 
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.8f; // 半透明效果
        }
        
        private void CreatePlaceholder()
        {
            placeholder = new GameObject("Placeholder");
            var le = placeholder.AddComponent<LayoutElement>();
            var thisRt = GetComponent<RectTransform>();
            
            // 保留原始大小
            le.preferredHeight = thisRt.rect.height;
            le.preferredWidth = thisRt.rect.width;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 0f;
            
            // 添加视觉指示
            var placeholderImage = placeholder.AddComponent<Image>();
            placeholderImage.color = placeholderColor;
            
            // 添加缩放效果
            placeholder.transform.localScale = Vector3.one * placeholderScale;
            
            placeholder.transform.SetParent(originalParent, false);
            placeholder.transform.SetSiblingIndex(originalSiblingIndex);
        }
        
        /// <summary>
        /// 检查拖拽是否稳定
        /// </summary>
        private bool IsDragStable(PointerEventData eventData)
        {
            // 检查拖拽距离是否超过阈值
            float dragDistance = Vector2.Distance(eventData.position, lastDragPosition);
            if (dragDistance < dragStabilityThreshold)
            {
                return false;
            }
            
            // 检查拖拽时间是否足够
            float dragDuration = Time.time - dragStartTime;
            if (dragDuration < 0.1f) // 100ms 最小拖拽时间
            {
                return false;
            }
            
            return true;
        }
        
        private void CreateDropIndicator()
        {
            if (originalParent == null) return;
            
            dropIndicator = new GameObject("DropIndicator");
            var indicatorRt = dropIndicator.AddComponent<RectTransform>();
            dropIndicatorImage = dropIndicator.AddComponent<Image>();
            
            // 设置指示器样式
            dropIndicatorImage.color = new Color(1f, 0.8f, 0.2f, 0.8f); // 橙色
            dropIndicatorImage.sprite = CreateIndicatorSprite();
            
            // 设置大小
            var thisRt = GetComponent<RectTransform>();
            indicatorRt.sizeDelta = new Vector2(thisRt.rect.width, 4f); // 细线指示器
            
            dropIndicator.transform.SetParent(originalParent, false);
            dropIndicator.SetActive(false);
        }
        
        private Sprite CreateIndicatorSprite()
        {
            // 创建一个渐变纹理作为指示器，与背景匹配但有区别
            int width = 64;
            int height = 4;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            
            // 创建渐变效果：中心亮，边缘暗
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float centerX = width * 0.5f;
                    float distance = Mathf.Abs(x - centerX) / centerX;
                    float alpha = Mathf.Lerp(1f, 0.3f, distance);
                    
                    // 使用橙色渐变，与UI主题匹配
                    Color color = new Color(1f, 0.8f, 0.2f, alpha);
                    texture.SetPixel(x, y, color);
                }
            }
            
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (rect == null || parentCanvas == null || !isDragging) return;
            
            // 拖拽稳定性检查
            if (IsDragStable(eventData))
            {
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parentCanvas.transform as RectTransform, eventData.position, eventData.pressEventCamera, out localPoint);
                rect.anchoredPosition = localPoint;

                // 增强的自动滚动
                HandleAutoScroll(eventData);
                
                // 更新拖拽指示器位置
                UpdateDropIndicator(eventData);
            }
            
            lastDragPosition = eventData.position;
        }
        
        private void HandleAutoScroll(PointerEventData eventData)
        {
            if (parentScrollRect == null || parentScrollRect.viewport == null || parentScrollRect.content == null) return;
            
            RectTransform viewport = parentScrollRect.viewport;
            Vector2 viewportLocal;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, eventData.pressEventCamera, out viewportLocal);
            
            float vHeight = viewport.rect.height;
            float edgeZone = vHeight * 0.2f; // 增加边缘区域
            float scrollSpeed = 0f;
            
            // 计算滚动速度
            float y = viewportLocal.y;
            float half = vHeight * 0.5f;
            
            if (y > half - edgeZone)
            {
                float t = (y - (half - edgeZone)) / edgeZone;
                scrollSpeed = Mathf.Lerp(0f, 0.05f, t * t); // 使用平方加速
            }
            else if (y < -half + edgeZone)
            {
                float t = ((-half + edgeZone) - y) / edgeZone;
                scrollSpeed = -Mathf.Lerp(0f, 0.05f, t * t);
            }

            if (Mathf.Abs(scrollSpeed) > 0.0001f)
            {
                parentScrollRect.verticalNormalizedPosition = Mathf.Clamp01(parentScrollRect.verticalNormalizedPosition + scrollSpeed);
            }
        }
        
        private void UpdateDropIndicator(PointerEventData eventData)
        {
            if (dropIndicator == null || originalParent == null) return;
            
            int newIndex = ComputePlaceholderIndexInContent(eventData);
            if (newIndex >= 0)
            {
                // 更新占位符位置
                if (placeholder != null && placeholder.transform.GetSiblingIndex() != newIndex)
                {
                    placeholder.transform.SetSiblingIndex(newIndex);
                }
                
                // 显示拖拽指示器
                dropIndicator.SetActive(true);
                dropIndicator.transform.SetSiblingIndex(newIndex);
                
                // 计算指示器位置
                var content = originalParent as RectTransform;
                if (content != null && content.childCount > newIndex)
                {
                    var targetChild = content.GetChild(newIndex) as RectTransform;
                    if (targetChild != null)
                    {
                        var indicatorRt = dropIndicator.GetComponent<RectTransform>();
                        indicatorRt.anchoredPosition = new Vector2(0, targetChild.anchoredPosition.y - targetChild.rect.height * 0.5f);
                    }
                }
            }
            else
            {
                dropIndicator.SetActive(false);
            }
        }

        private int ComputePlaceholderIndexInContent(PointerEventData eventData)
        {
            if (originalParent == null) return -1;
            var content = originalParent as RectTransform;
            // 将指针位置转换为内容本地位置
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, eventData.position, eventData.pressEventCamera, out localPoint);

            // 子对象在垂直布局组中是从上到下排序的；比较本地空间中的 y 值
            for (int i = 0; i < content.childCount; i++)
            {
                var child = content.GetChild(i) as RectTransform;
                if (child == null || child.gameObject == placeholder) continue;
                // 获取子对象中心的本地 y 坐标
                Vector3 childLocalPos = child.localPosition;
                float childY = childLocalPos.y;
                // 如果指针在子对象中心的上方，则插入到其前面
                if (localPoint.y > childY) return i;
            }

            // 否则，放在最后
            return content.childCount - 1;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            isDragging = false;
            
            // 根据占位符确定最终索引
            int targetIndex = -1;
            if (originalParent != null && placeholder != null)
            {
                targetIndex = placeholder.transform.GetSiblingIndex();
            }

            // 清理UI元素
            CleanupDragElements();

            // 恢复父级和状态
            transform.SetParent(originalParent, false);
            if (rect != null) rect.anchoredPosition = originalPos;
            
            var cg = gameObject.GetComponent<CanvasGroup>(); 
            if (cg != null)
            {
                cg.blocksRaycasts = true;
                cg.alpha = 1f; // 恢复不透明
            }

            // 执行移动操作
            if (producer != null && index >= 0 && targetIndex >= 0)
            {
                if (!producer.MoveItem(index, targetIndex))
                {
                    // 回退方案：不做任何处理
                    Debug.LogWarning($"QueueItemView: 无法移动项目从索引 {index} 到 {targetIndex}");
                }
                else
                {
                    // 通知父级 ProducerItemView 刷新其列表视图
                    var producerItem = GetComponentInParent<ProducerItemView>();
                    if (producerItem != null)
                    {
                        producerItem.Refresh();
                    }
                }
            }
        }
        
        private void CleanupDragElements()
        {
            // 清理占位符
            if (placeholder != null) 
            {
                Destroy(placeholder);
                placeholder = null;
            }
            
            // 清理拖拽指示器
            if (dropIndicator != null) 
            {
                Destroy(dropIndicator);
                dropIndicator = null;
                dropIndicatorImage = null;
            }
        }
        
        private void OnDestroy()
        {
            // 确保清理资源
            CleanupDragElements();
        }
    }
}

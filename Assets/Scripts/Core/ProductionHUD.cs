using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace TD_RTS.Core
{
    // 运行时自动创建一个简单的生产 HUD（队列数、进度条、取消当前按钮）
    [DefaultExecutionOrder(1000)]
    public class ProductionHUD : MonoBehaviour
    {
        private GameObject canvasGO;
        private Text queueText;
        private Text progressText;
        private Slider progressSlider;
        private Button cancelButton;
        private Text selectedNameText;

        private RectTransform producersContainer;

        private SimpleProducer currentProducerComp;

        private ProductionHUDView viewPrefabInstance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            var existing = Object.FindObjectOfType<ProductionHUD>();
            if (existing != null) return;
            var go = new GameObject("ProductionHUD");
            go.hideFlags = HideFlags.DontSave;
            go.AddComponent<ProductionHUD>();
        }

        private void Awake()
        {
            // 尝试先从 Resources 加载设计器 prefab
            var prefab = Resources.Load<GameObject>("ProductionHUD");
            if (prefab != null)
            {
                var go = Instantiate(prefab);
                go.name = "ProductionHUD_PrefabInstance";
                viewPrefabInstance = go.GetComponent<ProductionHUDView>();
                if (viewPrefabInstance != null)
                {
                    BindView(viewPrefabInstance);
                    return;
                }
                else
                {
                    Debug.LogWarning("ProductionHUD prefab found but does not contain ProductionHUDView. Falling back to runtime UI.");
                    Destroy(go);
                }
            }

            CreateUI();
        }

        private void BindView(ProductionHUDView view)
        {
            // 绑定字段
            selectedNameText = view.selectedNameText;
            producersContainer = view.producersContainer;
            queueText = view.queueText;
            progressSlider = view.progressSlider;
            progressText = view.progressText;
            cancelButton = view.cancelButton;

            if (cancelButton != null) cancelButton.onClick.AddListener(OnCancelClicked);
            if (view.cancelAllButton != null) view.cancelAllButton.onClick.AddListener(OnCancelAllClicked);
            if (view.refreshButton != null) view.refreshButton.onClick.AddListener(RefreshProducerList);

            // 使用视图中的 producerItemPrefab 进行初始填充
            RefreshProducerList();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ProductionStatusUpdated>(OnProductionStatusUpdated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ProductionStatusUpdated>(OnProductionStatusUpdated);
        }

        private void CreateUI()
        {
            // 确保 EventSystem 存在
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
                es.hideFlags = HideFlags.DontSave;
            }

            // 画布（Canvas）
            canvasGO = new GameObject("ProductionHUD_Canvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();
            canvasGO.hideFlags = HideFlags.DontSave;

            // 面板
            var panel = new GameObject("Panel");
            panel.transform.SetParent(canvasGO.transform, false);
            var img = panel.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.6f);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.01f, 0.6f);
            rect.anchorMax = new Vector2(0.30f, 0.98f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // 已选择名称文本
            var sgo = new GameObject("SelectedNameText");
            sgo.transform.SetParent(panel.transform, false);
            selectedNameText = sgo.AddComponent<Text>();
            selectedNameText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            selectedNameText.fontSize = 16;
            selectedNameText.alignment = TextAnchor.UpperLeft;
            selectedNameText.text = "已选择: 无";
            var srt = sgo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.05f, 0.9f);
            srt.anchorMax = new Vector2(0.95f, 0.98f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            // 生产者容器标签
            var label = new GameObject("ProducersLabel"); label.transform.SetParent(panel.transform, false);
            var ltxt = label.AddComponent<Text>(); ltxt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); ltxt.fontSize = 14; ltxt.alignment = TextAnchor.UpperLeft; ltxt.text = "生产者:";
            var lrt = label.GetComponent<RectTransform>(); lrt.anchorMin = new Vector2(0.05f, 0.75f); lrt.anchorMax = new Vector2(0.95f, 0.88f); lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

            // 生产者列表容器
            var container = new GameObject("ProducersContainer"); container.transform.SetParent(panel.transform, false);
            producersContainer = container.AddComponent<RectTransform>();
            producersContainer.anchorMin = new Vector2(0.05f, 0.45f); producersContainer.anchorMax = new Vector2(0.95f, 0.73f);
            producersContainer.offsetMin = Vector2.zero; producersContainer.offsetMax = Vector2.zero;

            // 队列文本
            var qgo = new GameObject("QueueText");
            qgo.transform.SetParent(panel.transform, false);
            queueText = qgo.AddComponent<Text>();
            queueText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            queueText.fontSize = 14;
            queueText.alignment = TextAnchor.UpperLeft;
            var qrt = qgo.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.05f, 0.32f);
            qrt.anchorMax = new Vector2(0.95f, 0.44f);
            qrt.offsetMin = Vector2.zero;
            qrt.offsetMax = Vector2.zero;

            // 进度滑动条
            var sgo2 = new GameObject("ProgressSlider");
            sgo2.transform.SetParent(panel.transform, false);
            progressSlider = sgo2.AddComponent<Slider>();
            var srt2 = sgo2.GetComponent<RectTransform>();
            srt2.anchorMin = new Vector2(0.05f, 0.18f);
            srt2.anchorMax = new Vector2(0.95f, 0.30f);
            srt2.offsetMin = Vector2.zero;
            srt2.offsetMax = Vector2.zero;
            var bg = new GameObject("Background"); bg.transform.SetParent(sgo2.transform, false);
            var bgImg = bg.AddComponent<Image>(); bgImg.color = Color.gray;
            var bgRt = bg.GetComponent<RectTransform>(); bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            progressSlider.targetGraphic = bgImg;
            var fill = new GameObject("Fill"); fill.transform.SetParent(sgo2.transform, false);
            var fillImg = fill.AddComponent<Image>(); fillImg.color = Color.green;
            var fillRt = fill.GetComponent<RectTransform>(); fillRt.anchorMin = new Vector2(0f, 0f); fillRt.anchorMax = new Vector2(1f, 1f); fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            progressSlider.fillRect = fillRt;
            progressSlider.minValue = 0; progressSlider.maxValue = 1; progressSlider.value = 0;

            // 进度文本
            var pgo = new GameObject("ProgressText");
            pgo.transform.SetParent(panel.transform, false);
            progressText = pgo.AddComponent<Text>();
            progressText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            progressText.fontSize = 12;
            progressText.alignment = TextAnchor.MiddleCenter;
            var prt = pgo.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.05f, 0.08f);
            prt.anchorMax = new Vector2(0.6f, 0.18f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            // 取消按钮
            var bgo = new GameObject("CancelButton");
            bgo.transform.SetParent(panel.transform, false);
            cancelButton = bgo.AddComponent<Button>();
            var bimg = bgo.AddComponent<Image>(); bimg.color = new Color(0.8f, 0.2f, 0.2f, 1f);
            var brt = bgo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.65f, 0.05f);
            brt.anchorMax = new Vector2(0.83f, 0.17f);
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            var btxtGO = new GameObject("Text"); btxtGO.transform.SetParent(bgo.transform, false);
            var btxt = btxtGO.AddComponent<Text>();
            btxt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); btxt.text = "取消"; btxt.alignment = TextAnchor.MiddleCenter; btxt.color = Color.white;
            var btt = btxtGO.GetComponent<RectTransform>(); btt.anchorMin = Vector2.zero; btt.anchorMax = Vector2.one; btt.offsetMin = Vector2.zero; btt.offsetMax = Vector2.zero;

            cancelButton.onClick.AddListener(OnCancelClicked);

            // 全部取消按钮
            var allBtn = new GameObject("CancelAllButton"); allBtn.transform.SetParent(panel.transform, false);
            var allButton = allBtn.AddComponent<Button>(); var allImg = allBtn.AddComponent<Image>(); allImg.color = new Color(0.6f, 0.2f, 0.2f, 1f);
            var art = allBtn.GetComponent<RectTransform>(); art.anchorMin = new Vector2(0.86f, 0.05f); art.anchorMax = new Vector2(0.98f, 0.17f); art.offsetMin = Vector2.zero; art.offsetMax = Vector2.zero;
            var allTextGO = new GameObject("Text"); allTextGO.transform.SetParent(allBtn.transform, false); var allText = allTextGO.AddComponent<Text>(); allText.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); allText.text = "全部"; allText.alignment = TextAnchor.MiddleCenter; allText.color = Color.white;
            allButton.onClick.AddListener(OnCancelAllClicked);

            // 刷新生产者列表按钮
            var refBtn = new GameObject("RefreshButton"); refBtn.transform.SetParent(panel.transform, false);
            var refButton = refBtn.AddComponent<Button>(); var refImg = refBtn.AddComponent<Image>(); refImg.color = new Color(0.2f, 0.6f, 0.2f, 1f);
            var rrt = refBtn.GetComponent<RectTransform>(); rrt.anchorMin = new Vector2(0.65f, 0.18f); rrt.anchorMax = new Vector2(0.98f, 0.29f); rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var rtxtGO = new GameObject("Text"); rtxtGO.transform.SetParent(refBtn.transform, false); var rtxt = rtxtGO.AddComponent<Text>(); rtxt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); rtxt.text = "刷新"; rtxt.alignment = TextAnchor.MiddleCenter; rtxt.color = Color.white;
            refButton.onClick.AddListener(RefreshProducerList);

            // 初始填充
            RefreshProducerList();
        }

        private void Update()
        {
            // 点击以选择建筑/生产者
            if (Input.GetMouseButtonDown(0))
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                    if (Physics.Raycast(ray, out var hit, 100f))
                    {
                        var b = hit.collider.gameObject.GetComponentInParent<Building>();
                        if (b != null)
                        {
                            // 查找该建筑上的生产组件
                            var sp = b.GetComponent<SimpleProducer>();
                            if (sp != null)
                            {
                                currentProducerComp = sp;
                                if (selectedNameText != null) selectedNameText.text = $"已选择: {b.entityId}";
                            }
                        }
                    }
                }
            }
        }

        private void RefreshProducerList()
        {
            // 清除子对象
            foreach (Transform t in producersContainer)
            {
                if (Application.isPlaying) Destroy(t.gameObject); else DestroyImmediate(t.gameObject);
            }

            // 查找所有带 SimpleProducer 的建筑
            var allBuildings = FindObjectsOfType<Building>();
            List<Building> producers = new List<Building>();
            foreach (var b in allBuildings)
            {
                if (b == null) continue;
                var sp = b.GetComponent<SimpleProducer>();
                if (sp != null) producers.Add(b);
            }

            float y = 0f; int idx = 0;
            foreach (var b in producers)
            {
                if (viewPrefabInstance != null && viewPrefabInstance.producerItemPrefab != null)
                {
                    var itemGO = Instantiate(viewPrefabInstance.producerItemPrefab, producersContainer);
                    var itemView = itemGO.GetComponent<ProducerItemView>();
                    if (itemView != null)
                    {
                        itemView.Bind(b);
                    }
                    else
                    {
                        // 回退方案：若存在 Text 组件则设置文本
                        var txt = itemGO.GetComponentInChildren<Text>();
                        var spComp = b.GetComponent<SimpleProducer>();
                        string protoName = spComp != null && spComp.prototype != null ? spComp.prototype.displayNameKey ?? spComp.prototype.id : "(无原型)";
                        if (txt != null) txt.text = $"{b.entityId} - {protoName} - Q:{(spComp!=null?spComp.GetQueueCount():0)}";
                     }
                 }
                 else
                 {
                    var btnGO = new GameObject("ProducerBtn_" + idx);
                    btnGO.transform.SetParent(producersContainer, false);
                    var btn = btnGO.AddComponent<Button>();
                    var img = btnGO.AddComponent<Image>(); img.color = new Color(0.15f, 0.15f, 0.2f, 1f);
                    var rt = btnGO.GetComponent<RectTransform>(); rt.anchorMin = new Vector2(0f, 1f - (idx+1)*0.14f); rt.anchorMax = new Vector2(1f, 1f - idx*0.14f); rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

                    var textGO = new GameObject("Text"); textGO.transform.SetParent(btnGO.transform, false);
                    var txt = textGO.AddComponent<Text>(); txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); txt.fontSize = 12; txt.alignment = TextAnchor.MiddleLeft; txt.color = Color.white;
                    var spComp = b.GetComponent<SimpleProducer>();
                    string protoName = spComp != null && spComp.prototype != null ? spComp.prototype.displayNameKey ?? spComp.prototype.id : "(无原型)";
                    txt.text = $"{b.entityId} - {protoName} - Q:{(spComp!=null?spComp.GetQueueCount():0)}";
                    var trt = textGO.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(6,0); trt.offsetMax = new Vector2(-6,0);

                    int capturedIndex = idx; Building capturedBuilding = b; SimpleProducer capturedSp = spComp;
                    btn.onClick.AddListener(() => {
                        currentProducerComp = capturedSp;
                        if (selectedNameText != null) selectedNameText.text = $"已选择: {capturedBuilding.entityId}";
                    });
                }
                idx++;
            }
        }

        private void OnProductionStatusUpdated(ProductionStatusUpdated evt)
        {
            // 如果当前没有明确的选择，则跟随最近的事件选择（优先建筑->Producer）
            if (currentProducerComp == null)
            {
                SimpleProducer sp = null;
                if (evt.building != null) sp = evt.building.GetComponent<SimpleProducer>();
                if (sp == null && evt.Producer != null) sp = evt.Producer.GetComponent<SimpleProducer>();
                currentProducerComp = sp;
                if (selectedNameText != null)
                {
                    selectedNameText.text = evt.building != null ? $"已选择: {evt.building.entityId}" : (evt.Producer != null ? $"已选择: {evt.Producer.gameObject.name}" : "已选择: 无");
                }
            }

            if (queueText != null)
                queueText.text = $"队列: {evt.queueCount}";
            if (progressText != null)
                progressText.text = $"{Mathf.Clamp01(evt.progress) * 100f:0}%";
            if (progressSlider != null)
                progressSlider.value = Mathf.Clamp01(evt.progress);
        }

        private void OnCancelClicked()
        {
            if (currentProducerComp != null)
            {
                currentProducerComp.CancelNext(true);
            }
        }

        private void OnCancelAllClicked()
        {
            if (currentProducerComp != null)
            {
                // 取消直到队列为空
                while (currentProducerComp.GetQueueCount() > 0)
                {
                    currentProducerComp.CancelNext(true);
                }
            }
        }
    }
}

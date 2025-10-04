// 文件: Assets/Editor/CreateProductionHUDPrefab.cs
// 说明: 编辑器辅助脚本，用于在项目中快速创建 Production HUD 的预制体（Resources 下），便于设计与调试 UI。
// 注意: 仅在编辑器中运行；生成的预制体为占位结构，UI 细节应由美术/设计在编辑器中调整。

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using TD_RTS.Core;
using System.IO;

public static class CreateProductionHUDPrefab
{
    [MenuItem("TD_RTS/Create/ProductionHUD Prefab (Resources)")]
    public static void CreatePrefab()
    {
        string resourcesPath = "Assets/Resources";
        if (!Directory.Exists(resourcesPath)) Directory.CreateDirectory(resourcesPath);

        // Create root GO
        var root = new GameObject("ProductionHUD_Prefab");
        var view = root.AddComponent<ProductionHUDView>();

        // Create UI hierarchy under root (simple layout) - these are placeholders designer can adjust
        var canvasGO = new GameObject("Canvas"); canvasGO.transform.SetParent(root.transform, false);
        var canvas = canvasGO.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>(); canvasGO.AddComponent<GraphicRaycaster>();

        var panel = new GameObject("Panel"); panel.transform.SetParent(canvasGO.transform, false);
        var img = panel.AddComponent<UnityEngine.UI.Image>(); img.color = new Color(0f,0f,0f,0.6f);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = new Vector2(0.01f,0.6f); rect.anchorMax = new Vector2(0.30f,0.98f); rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;

        // SelectedNameText
        var selected = new GameObject("SelectedNameText"); selected.transform.SetParent(panel.transform, false);
        view.selectedNameText = selected.AddComponent<UnityEngine.UI.Text>(); view.selectedNameText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var srt = selected.GetComponent<RectTransform>(); srt.anchorMin = new Vector2(0.05f,0.9f); srt.anchorMax = new Vector2(0.95f,0.98f);

        // Producers container
        var producersLabel = new GameObject("ProducersLabel"); producersLabel.transform.SetParent(panel.transform,false);
        var pltxt = producersLabel.AddComponent<UnityEngine.UI.Text>(); pltxt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); pltxt.text = "Producers:"; var plrt = producersLabel.GetComponent<RectTransform>(); plrt.anchorMin = new Vector2(0.05f,0.75f); plrt.anchorMax = new Vector2(0.95f,0.88f);

        var producersContainer = new GameObject("ProducersContainer"); producersContainer.transform.SetParent(panel.transform,false);
        view.producersContainer = producersContainer.AddComponent<RectTransform>(); view.producersContainer.anchorMin = new Vector2(0.05f,0.45f); view.producersContainer.anchorMax = new Vector2(0.95f,0.73f);

        // QueueText
        var qgo = new GameObject("QueueText"); qgo.transform.SetParent(panel.transform,false);
        view.queueText = qgo.AddComponent<UnityEngine.UI.Text>(); view.queueText.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); var qrt = qgo.GetComponent<RectTransform>(); qrt.anchorMin = new Vector2(0.05f,0.32f); qrt.anchorMax = new Vector2(0.95f,0.44f);

        // Progress
        var pgo = new GameObject("Progress"); pgo.transform.SetParent(panel.transform,false);
        view.progressSlider = pgo.AddComponent<UnityEngine.UI.Slider>(); var psrt = pgo.GetComponent<RectTransform>(); psrt.anchorMin = new Vector2(0.05f,0.18f); psrt.anchorMax = new Vector2(0.95f,0.30f);
        view.progressText = pgo.AddComponent<UnityEngine.UI.Text>(); view.progressText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Buttons
        var cancelBtn = new GameObject("CancelButton"); cancelBtn.transform.SetParent(panel.transform,false);
        view.cancelButton = cancelBtn.AddComponent<UnityEngine.UI.Button>(); var cimg = cancelBtn.AddComponent<UnityEngine.UI.Image>(); cimg.color = new Color(0.8f,0.2f,0.2f,1f);

        var cancelAllBtn = new GameObject("CancelAllButton"); cancelAllBtn.transform.SetParent(panel.transform,false);
        view.cancelAllButton = cancelAllBtn.AddComponent<UnityEngine.UI.Button>(); var caimg = cancelAllBtn.AddComponent<UnityEngine.UI.Image>(); caimg.color = new Color(0.6f,0.2f,0.2f,1f);

        var refreshBtn = new GameObject("RefreshButton"); refreshBtn.transform.SetParent(panel.transform,false);
        view.refreshButton = refreshBtn.AddComponent<UnityEngine.UI.Button>(); var rimg = refreshBtn.AddComponent<UnityEngine.UI.Image>(); rimg.color = new Color(0.2f,0.6f,0.2f,1f);

        // Producer item prefab
        var itemPrefab = new GameObject("ProducerItemPrefab");
        var itemView = itemPrefab.AddComponent<ProducerItemView>();
        var title = new GameObject("Title"); title.transform.SetParent(itemPrefab.transform,false); itemView.titleText = title.AddComponent<UnityEngine.UI.Text>(); itemView.titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var qtxt = new GameObject("QueueCount"); qtxt.transform.SetParent(itemPrefab.transform,false); itemView.queueCountText = qtxt.AddComponent<UnityEngine.UI.Text>(); itemView.queueCountText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var selBtn = itemPrefab.AddComponent<UnityEngine.UI.Button>(); itemView.selectButton = selBtn;

        // queue item prefab inside producer (small)
        var queueItemPrefab = new GameObject("QueueItemPrefab");
        var qtxt2 = queueItemPrefab.AddComponent<UnityEngine.UI.Text>(); qtxt2.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        var qbtn = queueItemPrefab.AddComponent<UnityEngine.UI.Button>();

        // assign to view
        view.producerItemPrefab = itemPrefab;
        // ensure the ProducerItemView references the queue item prefab
        itemView.queueItemPrefab = queueItemPrefab;

        // ensure Resources path
        string prefabPath = Path.Combine("Assets/Resources", "ProductionHUD.prefab");
        prefabPath = AssetDatabase.GenerateUniqueAssetPath(prefabPath);

        // create temporary root for prefab content
        var tempRoot = new GameObject("_Temp_ProductionHUDRoot");
        var instantiated = Object.Instantiate(root, tempRoot.transform);
        // pack prefab
        var prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(instantiated, prefabPath, InteractionMode.UserAction);

        // cleanup
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(tempRoot);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"ProductionHUD prefab created at {prefabPath}");
    }
}
#endif

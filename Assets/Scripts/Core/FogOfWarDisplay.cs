using UnityEngine;
#if UNITY_UI
using UnityEngine.UI;
#endif

namespace TD_RTS.Core
{
    /// <summary>
    /// 将 FogOfWarSystem 的贴图实时绑定到一个 Renderer (Mesh/Quad) 或（可选）UI RawImage。
    /// 简化演示用，不处理多材质/批次合并。
    /// </summary>
    public class FogOfWarDisplay : MonoBehaviour
    {
        [Header("绑定目标")]
        public Renderer targetRenderer;
#if UNITY_UI
        public RawImage targetRawImage;
#endif
        [Header("自动材质")]
        public bool autoAssignMaterial = true;
        public Shader unlitShader;
        public Color tint = Color.white;
        [Header("更新设置")] public float refreshInterval = 0.2f; private float timer;

        private Material runtimeMat;

        void Awake()
        {
            if(targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            if(unlitShader == null)
            {
                unlitShader = Shader.Find("Unlit/Texture");
            }
            if(autoAssignMaterial && targetRenderer != null && unlitShader != null)
            {
                runtimeMat = new Material(unlitShader){ name = "FOW_Display_Mat" };
                runtimeMat.color = tint;
                targetRenderer.sharedMaterial = runtimeMat;
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            if(timer >= refreshInterval)
            {
                timer = 0f;
                ApplyTexture();
            }
        }

        void ApplyTexture()
        {
            if(FogOfWarSystem.Instance == null) return;
            var tex = FogOfWarSystem.Instance.GetFOWTexture();
            if(tex == null) return;
            if(targetRenderer != null)
            {
                var mat = targetRenderer.sharedMaterial;
                if(mat == null){ if(runtimeMat != null) mat = runtimeMat; }
                if(mat != null) mat.mainTexture = tex;
            }
#if UNITY_UI
            if(targetRawImage != null)
            {
                targetRawImage.texture = tex;
            }
#endif
        }
    }
}


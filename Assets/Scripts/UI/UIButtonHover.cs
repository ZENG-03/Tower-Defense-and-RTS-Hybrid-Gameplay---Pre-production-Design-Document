using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

namespace TD_RTS.UI
{
    [RequireComponent(typeof(Image))]
    /// <summary>
    /// 按钮悬停 / 按下 动画组件
    /// - 提供悬停放大、按下缩小、颜色变化等交互反馈
    /// - 新增可选阴影（Shadow）和可配置的缓动曲线
    /// </summary>
    public class UIButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.06f;
        public float pressedScale = 0.98f;
        public float animDuration = 0.12f;
        public Color normalColor = new Color(0.2f,0.2f,0.2f,0.95f);
        public Color hoverColor = new Color(0.26f,0.26f,0.26f,0.98f);
        public Color pressedColor = new Color(0.18f,0.18f,0.18f,1f);

        // 新增：是否在按键上显示阴影（可在编辑器预览）
        public bool useShadow = false;
        public Vector2 shadowDistance = new Vector2(2f, -2f);
        public Color shadowColor = new Color(0f,0f,0f,0.5f);

        // 新增：自定义缓动曲线（可在 Inspector 调整）
        public AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        Image targetImage;
        RectTransform rt;
        Coroutine anim;
        UnityEngine.UI.Shadow shadowComp;

        void Awake()
        {
            targetImage = GetComponent<Image>();
            rt = GetComponent<RectTransform>();
            if (targetImage != null) targetImage.color = normalColor;
            if (useShadow)
            {
                shadowComp = GetComponent<UnityEngine.UI.Shadow>();
                if (shadowComp == null) shadowComp = gameObject.AddComponent<UnityEngine.UI.Shadow>();
                shadowComp.effectDistance = shadowDistance;
                shadowComp.effectColor = shadowColor;
            }
        }

        void OnValidate()
        {
            // 编辑器中也能看到效果
            if (!Application.isPlaying)
            {
                targetImage = GetComponent<Image>();
                rt = GetComponent<RectTransform>();
                if (targetImage != null) targetImage.color = normalColor;
                if (useShadow)
                {
                    shadowComp = GetComponent<UnityEngine.UI.Shadow>();
                    if (shadowComp == null) shadowComp = gameObject.AddComponent<UnityEngine.UI.Shadow>();
                    shadowComp.effectDistance = shadowDistance;
                    shadowComp.effectColor = shadowColor;
                }
                else
                {
                    var s = GetComponent<UnityEngine.UI.Shadow>(); if (s != null) DestroyImmediate(s);
                }
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            StartAnim(hoverScale, hoverColor);
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            StartAnim(1f, normalColor);
        }
        public void OnPointerDown(PointerEventData eventData)
        {
            StartAnim(pressedScale, pressedColor);
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            StartAnim(hoverScale, hoverColor);
        }

        void StartAnim(float targetScale, Color targetColor)
        {
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(AnimateTo(targetScale, targetColor));
        }

        IEnumerator AnimateTo(float targetScale, Color targetColor)
        {
            float t = 0f;
            Vector3 startScale = rt.localScale;
            Vector3 endScale = Vector3.one * targetScale;
            Color startColor = targetImage != null ? targetImage.color : Color.white;
            while (t < animDuration)
            {
                t += Time.unscaledDeltaTime;
                float f = Mathf.Clamp01(t / animDuration);
                // 使用自定义缓动曲线
                float ev = ease.Evaluate(f);
                rt.localScale = Vector3.Lerp(startScale, endScale, ev);
                if (targetImage != null) targetImage.color = Color.Lerp(startColor, targetColor, ev);
                yield return null;
            }
            rt.localScale = endScale;
            if (targetImage != null) targetImage.color = targetColor;
            anim = null;
        }
    }
}

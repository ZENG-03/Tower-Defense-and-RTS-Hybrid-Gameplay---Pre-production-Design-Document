using UnityEngine;
using System.Collections;

namespace TD_RTS.Core
{
    // 简单的相机平滑助手：将相机平滑移动到目标 Transform（支持高度与后退偏移和持续时间）
    public class CameraSmooth : MonoBehaviour
    {
        public static CameraSmooth Instance { get; private set; }

        private Coroutine currentRoutine;

        private void Awake()
        {
            if (Instance == null) Instance = this; else Destroy(gameObject);
        }

        // 聚焦相机到目标 Transform，带高度和后退偏移与持续时间
        public void Focus(Transform target, float height = 8f, float back = 8f, float duration = 0.6f)
        {
            if (target == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            Vector3 desiredPos = target.position + (Vector3.up * height) + (-target.forward * back);
            if (currentRoutine != null) StopCoroutine(currentRoutine);
            currentRoutine = StartCoroutine(SmoothMoveAndLook(cam.transform, desiredPos, target, duration));
        }

        private IEnumerator SmoothMoveAndLook(Transform camTransform, Vector3 targetPos, Transform lookAt, float duration)
        {
            Vector3 startPos = camTransform.position;
            Quaternion startRot = camTransform.rotation;
            Quaternion endRot = Quaternion.LookRotation(lookAt.position - targetPos, Vector3.up);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                camTransform.position = Vector3.Lerp(startPos, targetPos, k);
                camTransform.rotation = Quaternion.Slerp(startRot, endRot, k);
                yield return null;
            }
            camTransform.position = targetPos;
            camTransform.rotation = endRot;
            currentRoutine = null;
        }
    }
}

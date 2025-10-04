using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class HealthBar : MonoBehaviour
{
    public Transform target; // 跟随的世界坐标目标
    public Vector3 offset = new Vector3(0, 1.8f, 0);
    public Slider slider;

    void LateUpdate()
    {
        if (target == null) return;
        transform.position = Camera.main.WorldToScreenPoint(target.position + offset);
    }

    public void SetValue(float current, float max)
    {
        if (slider != null)
        {
            slider.maxValue = max;
            slider.value = Mathf.Clamp(current, 0, max);
        }
    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "TransportInterceptConfig", menuName = "Game/Transport Intercept Config", order = 10)]
public class TransportInterceptConfig : ScriptableObject
{
    [Tooltip("将 tileRisk(0..1) 映射到拦截概率 (0..1) 的曲线。横轴为 tileRisk，纵轴为概率。")]
    public AnimationCurve probabilityCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Tooltip("整体概率乘数（可用于调节全局拦截强度）")]
    public float multiplier = 1f;

    public float EvaluateProbability(float tileRisk)
    {
        float p = probabilityCurve.Evaluate(Mathf.Clamp01(tileRisk)) * multiplier;
        return Mathf.Clamp01(p);
    }
}


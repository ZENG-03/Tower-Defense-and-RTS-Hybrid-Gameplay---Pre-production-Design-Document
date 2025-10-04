using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class HUDManager : MonoBehaviour
{
    public Text statusText;
    public ExpeditionUI expeditionUI;
    public Text impactText; // 可选的小型覆盖层，用于显示命中提示信息

    // 简单的本地化表（可替换为真正的本地化系统）
    private Dictionary<string, string> local = new Dictionary<string, string>()
    {
        { "impact_default", "命中!" },
        { "impact_critical", "暴击命中!" }
    };

    void Start()
    {
        if (statusText != null) statusText.text = "Ready";
        if (impactText != null) impactText.text = "";
    }

    public void ShowStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
    }

    public void ShowImpactMessage(string key)
    {
        string msg = key;
        if (local.ContainsKey(key)) msg = local[key];
        if (impactText != null)
        {
            StopAllCoroutines();
            impactText.text = msg;
            StartCoroutine(ClearImpactAfter(1.2f));
        }
    }

    private System.Collections.IEnumerator ClearImpactAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (impactText != null) impactText.text = "";
    }

    public void StartExpeditionCountdown(System.TimeSpan duration, int expeditionId, ExpeditionClient client)
    {
        if (expeditionUI != null)
        {
            expeditionUI.StartCountdown(duration, expeditionId, client);
        }
    }
}

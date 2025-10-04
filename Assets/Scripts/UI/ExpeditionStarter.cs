using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ExpeditionStarter : MonoBehaviour
{
    public ExpeditionClient expeditionClient;
    public HUDManager hudManager;
    public string userId = "u_test";
    public string nodeId = "n1";
    public int durationSeconds = 30;

    Button btn;

    void Awake()
    {
        btn = GetComponent<Button>();
        btn.onClick.AddListener(OnClickStart);
    }

    void OnClickStart()
    {
        if (expeditionClient == null || hudManager == null)
        {
            Debug.LogError("ExpeditionClient 或 HUDManager 未赋值");
            return;
        }
        StartCoroutine(StartExpeditionRoutine());
    }

    IEnumerator StartExpeditionRoutine()
    {
        bool done = false;
        int expeditionId = -1;
        string error = null;
        yield return StartCoroutine(expeditionClient.CreateExpedition(userId, nodeId, durationSeconds, (id) => { expeditionId = id; done = true; }, (err) => { error = err; done = true; }));
        if (!string.IsNullOrEmpty(error))
        {
            hudManager.ShowStatus("创建远征失败: " + error);
            yield break;
        }
        hudManager.ShowStatus("远征创建: ID=" + expeditionId);
        hudManager.StartExpeditionCountdown(System.TimeSpan.FromSeconds(durationSeconds), expeditionId, expeditionClient);
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ExpeditionUI : MonoBehaviour
{
    public Text titleText;
    public Text countdownText;
    public Button startButton;
    public Button completeButton;
    public Button cancelButton;

    private float remainingSeconds;
    private int expeditionId;
    private ExpeditionClient client;
    private Coroutine countdownCoroutine;
    private Coroutine pollingCoroutine;

    public void Configure(ExpeditionClient client)
    {
        this.client = client;
    }

    public void StartCountdown(TimeSpan duration, int expeditionId, ExpeditionClient client)
    {
        this.expeditionId = expeditionId;
        this.client = client ?? this.client;
        remainingSeconds = (float)duration.TotalSeconds;
        if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
        countdownCoroutine = StartCoroutine(CountdownCoroutine());

        // 开始轮询状态变化，作为更可靠的替代方案（用于在客户端倒计时有误差或网络事件丢失时校正状态）
        if (pollingCoroutine != null) StopCoroutine(pollingCoroutine);
        pollingCoroutine = StartCoroutine(PollingCoroutine(5f, 600f));

        if (startButton != null) startButton.interactable = false;
        if (completeButton != null) completeButton.interactable = true;
        if (cancelButton != null) cancelButton.interactable = true;
    }

    IEnumerator CountdownCoroutine()
    {
        while (remainingSeconds > 0)
        {
            UpdateUI();
            yield return new WaitForSeconds(1f);
            remainingSeconds -= 1f;
        }
        UpdateUI();
        // 自动完成：调用后端完成远征
        if (client != null)
        {
            yield return client.StartCoroutine(client.CompleteExpedition(expeditionId, OnCompleteResponse, OnError));
        }
    }

    IEnumerator PollingCoroutine(float interval, float timeout)
    {
        if (client == null) yield break;
        float elapsed = 0f;
        while (elapsed < timeout)
        {
            bool done = false;
            ExpeditionClient.ExpeditionRecord rec = null;
            string err = null;
            yield return client.StartCoroutine(client.GetExpedition(expeditionId, r => { rec = r; done = true; }, e => { err = e; done = true; }));
            if (err != null)
            {
                OnError(err);
                yield break;
            }
            if (rec != null)
            {
                if (rec.status != null && rec.status.ToLower() != "running")
                {
                    // 如果已完成状态，触发 Complete 的响应处理以获取奖励并显示
                    if (rec.status.ToLower() == "completed")
                    {
                        // 调用完成端点以检索奖励并展示
                        yield return client.StartCoroutine(client.CompleteExpedition(expeditionId, OnCompleteResponse, OnError));
                    }
                    else
                    {
                        // 已取消
                        OnCancelled();
                    }
                    yield break;
                }
            }
            yield return new WaitForSeconds(interval);
            elapsed += interval;
        }
        // 超时
        OnError("Expedition polling timed out");
    }

    void UpdateUI()
    {
        if (countdownText != null)
        {
            TimeSpan t = TimeSpan.FromSeconds(Mathf.Max(0, remainingSeconds));
            countdownText.text = string.Format("倒计时: {0:D2}:{1:D2}", t.Minutes, t.Seconds);
        }
    }

    public void OnCompleteResponse(ExpeditionClient.CompleteResponse resp)
    {
        if (resp == null) return;
        if (titleText != null)
        {
            string rewards = "";
            if (resp.reward != null)
            {
                rewards += $"金币 {resp.reward.gold} 科技 {resp.reward.tech}";
                if (resp.reward.items != null && resp.reward.items.Length > 0)
                {
                    rewards += " 物品:";
                    foreach (var it in resp.reward.items)
                    {
                        rewards += $" {it.id}x{it.count}";
                    }
                }
            }
            titleText.text = $"完成: {rewards}";
        }
        if (completeButton != null) completeButton.interactable = false;
        if (cancelButton != null) cancelButton.interactable = false;
        if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
        if (pollingCoroutine != null) StopCoroutine(pollingCoroutine);
    }

    public void OnCancelled()
    {
        if (titleText != null) titleText.text = "已取消";
        if (completeButton != null) completeButton.interactable = false;
        if (cancelButton != null) cancelButton.interactable = false;
        if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
        if (pollingCoroutine != null) StopCoroutine(pollingCoroutine);
    }

    public void OnError(string err)
    {
        if (titleText != null) titleText.text = "网络错误: " + err;
    }

    // 手动完成按钮（可在 UI 上提供给用户的备用操作）
    public void ManualComplete()
    {
        if (client != null)
        {
            StartCoroutine(client.CompleteExpedition(expeditionId, OnCompleteResponse, OnError));
        }
    }

    public void ManualCancel()
    {
        if (client != null)
        {
            StartCoroutine(client.CancelExpedition(expeditionId, success => { if (success) OnCancelled(); }, OnError));
        }
    }
}

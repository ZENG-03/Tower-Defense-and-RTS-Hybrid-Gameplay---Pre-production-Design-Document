using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using System;

public class ExpeditionClient : MonoBehaviour
{
    public string backendBase = "http://localhost:5001";

    public IEnumerator CreateExpedition(string userId, string nodeId, int durationSeconds, Action<int> onCreated, Action<string> onError)
    {
        var payload = JsonUtility.ToJson(new CreateRequest { userId = userId, nodeId = nodeId, durationSeconds = durationSeconds });
        var req = new UnityWebRequest(backendBase + "/expeditions", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(payload);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            onError?.Invoke(req.error);
        }
        else
        {
            try
            {
                var resp = JsonUtility.FromJson<CreateResponse>(req.downloadHandler.text);
                onCreated?.Invoke(resp.expeditionId);
            }
            catch (Exception e)
            {
                onError?.Invoke(e.Message);
            }
        }
    }

    public IEnumerator GetExpedition(int id, Action<ExpeditionRecord> onResult, Action<string> onError)
    {
        var req = UnityWebRequest.Get(backendBase + $"/expeditions/{id}");
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success)
        {
            onError?.Invoke(req.error);
        }
        else
        {
            try
            {
                var rec = JsonUtility.FromJson<ExpeditionRecord>(req.downloadHandler.text);
                onResult?.Invoke(rec);
            }
            catch (Exception e)
            {
                onError?.Invoke(e.Message);
            }
        }
    }

    public IEnumerator CompleteExpedition(int id, Action<CompleteResponse> onCompleted, Action<string> onError)
    {
        var req = UnityWebRequest.Post(backendBase + $"/expeditions/{id}/complete", "");
        req.downloadHandler = new DownloadHandlerBuffer();
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success)
        {
            onError?.Invoke(req.error);
        }
        else
        {
            try
            {
                var resp = JsonUtility.FromJson<CompleteResponse>(req.downloadHandler.text);
                onCompleted?.Invoke(resp);
            }
            catch (Exception e)
            {
                onError?.Invoke(e.Message);
            }
        }
    }

    public IEnumerator CancelExpedition(int id, Action<bool> onDone, Action<string> onError)
    {
        var req = UnityWebRequest.Post(backendBase + $"/expeditions/{id}/cancel", "");
        req.downloadHandler = new DownloadHandlerBuffer();
        yield return req.SendWebRequest();
        if (req.result != UnityWebRequest.Result.Success)
        {
            onError?.Invoke(req.error);
        }
        else
        {
            onDone?.Invoke(true);
        }
    }

    // 轮询远征状态，直到状态不为 running；当状态变化或超时则通过回调返回最新记录或错误
    public IEnumerator PollExpedition(int id, float pollIntervalSeconds, float timeoutSeconds, Action<ExpeditionRecord> onUpdate, Action<string> onError)
    {
        float elapsed = 0f;
        while (elapsed < timeoutSeconds)
        {
            bool done = false;
            ExpeditionRecord rec = null;
            string err = null;
            yield return GetExpedition(id, r => { rec = r; done = true; }, e => { err = e; done = true; });
            if (err != null)
            {
                onError?.Invoke(err);
                yield break;
            }
            if (rec != null)
            {
                onUpdate?.Invoke(rec);
                if (rec != null && rec.status != null && rec.status.ToLower() != "running")
                {
                    yield break; // 已完成或已取消
                }
            }
            yield return new WaitForSeconds(pollIntervalSeconds);
            elapsed += pollIntervalSeconds;
        }
        onError?.Invoke("Polling timeout");
    }

    [Serializable]
    private class CreateRequest { public string userId; public string nodeId; public int durationSeconds; }
    [Serializable]
    private class CreateResponse { public int expeditionId; public string status; }
    [Serializable]
    public class ExpeditionRecord { public int id; public string user_id; public string node_id; public int duration_seconds; public string status; public string created_at; }
    [Serializable]
    public class CompleteResponse { public int expeditionId; public string status; public Reward reward; }
    [Serializable]
    public class Reward { public int gold; public int tech; public Item[] items; }
    [Serializable]
    public class Item { public string id; public int count; }
}

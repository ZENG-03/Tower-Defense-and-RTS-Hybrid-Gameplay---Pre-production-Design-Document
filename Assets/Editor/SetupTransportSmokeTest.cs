#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SetupTransportSmokeTest
{
    [MenuItem("Tools/Run Transport Smoke Test")]
    public static void RunSmokeTest()
    {
        // Create a persistent GameObject in the scene that will run the SmokeTestRunner when play starts
        GameObject existing = GameObject.Find("_SmokeTestStarter");
        if (existing == null)
        {
            existing = new GameObject("_SmokeTestStarter");
            existing.hideFlags = HideFlags.DontSave;
            existing.AddComponent<SmokeTestStarterMarker>();
        }

        // If Editor is not playing, start play mode
        if (!EditorApplication.isPlaying)
        {
            Debug.Log("SetupTransportSmokeTest: Starting Play Mode to run smoke test...");
            EditorApplication.isPlaying = true;
        }
        else
        {
            // If already playing, spawn runner immediately
            SpawnRunnerInPlayMode();
        }
    }

    // This helper will be called when editor enters play mode automatically (see SmokeTestStarterMarker)
    public static void SpawnRunnerInPlayMode()
    {
        // Create a GameObject that will run the SmokeTestRunner
        var go = new GameObject("SmokeTestRunnerHost");
        go.AddComponent<SmokeTestRunner>();
        Debug.Log("SetupTransportSmokeTest: SmokeTestRunner spawned in Play mode.");
    }
}

// Marker component used to detect entering play-mode and then spawn runner
public class SmokeTestStarterMarker : MonoBehaviour
{
    void Awake()
    {
        // Remove marker on awake in play mode and spawn runner
        if (Application.isPlaying)
        {
            // spawn SmokeTestRunner
            SetupTransportSmokeTest.SpawnRunnerInPlayMode();
            // destroy marker so it doesn't persist
            Destroy(this.gameObject);
        }
    }
}
#endif

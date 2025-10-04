#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.IO;

/// <summary>
/// Editor utility used by CI to perform lightweight pre-test cleanup.
/// Call via -executeMethod ClearReservations.Clear
/// </summary>
public static class ClearReservations
{
    [MenuItem("Tools/Clear Reservations and Test Artifacts")]
    public static void Clear()
    {
        Debug.Log("ClearReservations: Starting pre-test cleanup...");

        try
        {
            // Clear PlayerPrefs
            PlayerPrefs.DeleteAll();
            Debug.Log("ClearReservations: PlayerPrefs cleared.");

            // Remove TestResults folder at project root if present
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string testResults = Path.Combine(projectRoot, "TestResults");
            if (Directory.Exists(testResults))
            {
                Directory.Delete(testResults, true);
                Debug.Log("ClearReservations: Deleted TestResults folder.");
            }

            // Clean Temp directory inside project (safe for CI)
            string tempDir = Path.Combine(projectRoot, "Temp");
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
                Debug.Log("ClearReservations: Deleted Temp folder.");
            }

            // Remove any Reservations folder if project uses it
            string reservations = Path.Combine(projectRoot, "Reservations");
            if (Directory.Exists(reservations))
            {
                Directory.Delete(reservations, true);
                Debug.Log("ClearReservations: Deleted Reservations folder.");
            }

            AssetDatabase.Refresh();
            Debug.Log("ClearReservations: Completed pre-test cleanup.");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("ClearReservations: Exception during cleanup: " + ex.Message + "\n" + ex.StackTrace);
        }
    }
}
#endif


using UnityEngine;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

// 运行时演示：如何直接调用 StandaloneFileBrowser（如果已集成并定义 SFB_AVAILABLE）
// 或者如何使用 SimpleFileBrowser 的回调式接口（如果定义 SIMPLE_FILEBROWSER_AVAILABLE）
// 把此脚本挂到场景中的 GameObject 上，然后在 Inspector 中按按钮测试
public class FileBrowserIntegration : MonoBehaviour
{
    public string defaultFileName = "test_output.txt";

    // 在运行时直接打开保存对话并在回调中写入示例文本
    public void SaveTextExample()
    {
#if UNITY_EDITOR
        string path = UnityEditor.EditorUtility.SaveFilePanel("Save Demo", Application.dataPath, defaultFileName, "txt");
        if (!string.IsNullOrEmpty(path)) System.IO.File.WriteAllText(path, "Demo saved at " + DateTime.Now);
        Debug.Log("Saved (editor): " + path);
        return;
#endif
#if SFB_AVAILABLE
        try
        {
            // StandaloneFileBrowser 同步 API
            string path = SFB.StandaloneFileBrowser.SaveFilePanel("Save Demo", Application.persistentDataPath, defaultFileName, "txt");
            if (!string.IsNullOrEmpty(path)) System.IO.File.WriteAllText(path, "Demo saved at " + DateTime.Now);
            Debug.Log("Saved (SFB): " + path);
            return;
        }
        catch (Exception ex) { Debug.LogWarning("SFB call failed: " + ex.Message); }
#endif
#if SIMPLE_FILEBROWSER_AVAILABLE
        try
        {
            // SimpleFileBrowser 回调式
            SimpleFileBrowser.FileBrowser.ShowSaveDialog((path) => {
                if (!string.IsNullOrEmpty(path)) System.IO.File.WriteAllText(path, "Demo saved at " + DateTime.Now);
                Debug.Log("Saved (SimpleFB): " + path);
            }, () => { Debug.Log("Save cancelled"); }, Application.persistentDataPath, "Save Demo", defaultFileName);
            return;
        }
        catch (Exception ex) { Debug.LogWarning("SimpleFileBrowser call failed: " + ex.Message); }
#endif
        // 回退到 persistent path
        var fallback = System.IO.Path.Combine(Application.persistentDataPath, defaultFileName);
        System.IO.File.WriteAllText(fallback, "Demo saved at " + DateTime.Now);
        Debug.Log("Saved (fallback): " + fallback);
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(FileBrowserIntegration))]
    public class FileBrowserIntegrationEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var t = (FileBrowserIntegration)target;
            if (GUILayout.Button("Save Example")) t.SaveTextExample();
        }
    }
#endif
}


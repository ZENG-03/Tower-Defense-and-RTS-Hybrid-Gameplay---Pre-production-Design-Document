#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Editor helpers: 在菜单中快速开启/关闭 SFB / SimpleFileBrowser 的编译符号
public static class FileBrowserDefines
{
    const string SFB = "SFB_AVAILABLE";
    const string SIMPLE = "SIMPLE_FILEBROWSER_AVAILABLE";

    [MenuItem("TD_RTS/Defines/Enable SFB (StandaloneFileBrowser)")]
    public static void EnableSFB() { AddDefine(SFB); }
    [MenuItem("TD_RTS/Defines/Disable SFB (StandaloneFileBrowser)")]
    public static void DisableSFB() { RemoveDefine(SFB); }
    [MenuItem("TD_RTS/Defines/Enable SimpleFileBrowser")]
    public static void EnableSimple() { AddDefine(SIMPLE); }
    [MenuItem("TD_RTS/Defines/Disable SimpleFileBrowser")]
    public static void DisableSimple() { RemoveDefine(SIMPLE); }

    static void AddDefine(string def)
    {
        var group = EditorUserBuildSettings.selectedBuildTargetGroup;
        var s = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
        if (!s.Contains(def)) { s = string.IsNullOrEmpty(s) ? def : (s + ";" + def); PlayerSettings.SetScriptingDefineSymbolsForGroup(group, s); Debug.Log($"Added define {def} for {group}"); }
        else Debug.Log($"Define {def} already present");
    }
    static void RemoveDefine(string def)
    {
        var group = EditorUserBuildSettings.selectedBuildTargetGroup;
        var s = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
        if (s.Contains(def)) { var arr = new System.Collections.Generic.List<string>(s.Split(';')); arr.RemoveAll(x=>x==def); PlayerSettings.SetScriptingDefineSymbolsForGroup(group, string.Join(";", arr.ToArray())); Debug.Log($"Removed define {def} for {group}"); }
        else Debug.Log($"Define {def} not present");
    }
}
#endif

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 提供菜单项以在当前 Build Target Group 中添加或移除 ADDRESSABLES_PRESENT 脚本定义符号，
/// 便于在项目中启用编译期 Addressables API 实现（更可靠）。
/// 该操作会修改 PlayerSettings 并触发重新编译，请由项目负责人确认后使用。
/// </summary>
static class AddressablesDefineHelper
{
    const string Define = "ADDRESSABLES_PRESENT";

    [MenuItem("Tools/HUD/Enable Addressables Compile Support (add ADDRESSABLES_PRESENT)")]
    public static void AddDefine()
    {
        var group = EditorUserBuildSettings.selectedBuildTargetGroup;
        string defs = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
        if (!defs.Contains(Define))
        {
            if (string.IsNullOrEmpty(defs)) defs = Define;
            else defs = defs + ";" + Define;
            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, defs);
            EditorUtility.DisplayDialog("Added", $"Added {Define} to scripting define symbols for {group}.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Already Present", $"{Define} is already present for {group}.", "OK");
        }
    }

    [MenuItem("Tools/HUD/Disable Addressables Compile Support (remove ADDRESSABLES_PRESENT)")]
    public static void RemoveDefine()
    {
        var group = EditorUserBuildSettings.selectedBuildTargetGroup;
        string defs = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
        if (defs.Contains(Define))
        {
            var parts = defs.Split(new char[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
            System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>(parts);
            list.RemoveAll(s => s == Define);
            string newDefs = string.Join(";", list.ToArray());
            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, newDefs);
            EditorUtility.DisplayDialog("Removed", $"Removed {Define} from scripting define symbols for {group}.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Not Present", $"{Define} not present for {group}.", "OK");
        }
    }
}
#endif


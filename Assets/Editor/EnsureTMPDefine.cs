#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class EnsureTMPDefine
{
    const string PREF_KEY = "HUD_TMP_PromptHandled";

    static EnsureTMPDefine()
    {
        // 检查 TextMeshPro 类型是否存在
        var tmptype = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        if (tmptype != null)
        {
            // 仅在未处理过提示时询问，避免每次启动打扰
            if (!EditorPrefs.GetBool(PREF_KEY, false))
            {
                // 只提示用户并提供如何启用的说明，不自动修改 PlayerSettings
                int choice = EditorUtility.DisplayDialogComplex("检测到 TextMeshPro", "检测到项目中安装了 TextMeshPro。要在 HUD 工具中启用对 TMP 的强类型支持，请通过菜单 Tools -> HUD -> Enable TMP Strong Typing 手动添加脚本定义符号 TMP_PRESENT，或在 Player Settings 中手动添加。是否查看说明？",
                    "显示说明", "稍后再说", "始终不再提示");
                // 0 = 显示说明，1 = 取消/稍后，2 = 始终不再提示
                if (choice == 0)
                {
                    EditorUtility.DisplayDialog("启用说明", "打开菜单 Tools -> HUD -> Enable TMP Strong Typing 可为当前 Build Target Group 添加脚本定义 TMP_PRESENT，从而启用对 TextMeshPro 的强类型支持。若你更愿意手动管理 define，也可在 PlayerSettings -> Other Settings -> Scripting Define Symbols 中添加 TMP_PRESENT。", "OK");
                    EditorPrefs.SetBool(PREF_KEY, true);
                }
                else if (choice == 2)
                {
                    EditorPrefs.SetBool(PREF_KEY, true);
                }
            }
        }
    }
}
#endif

using UnityEditor;
using UnityEngine;

public static class AddressablesBuilder
{
    [MenuItem("Tools/Addressables/Build (Placeholder)")]
    public static void BuildAddressablesPlaceholder()
    {
        Debug.Log("[AddressablesBuilder] Placeholder: run your Addressables build here.");
       // 实际实现应调用可寻址资源 API，例如 AddressableAssetSettings.BuildPlayerContent()
    }
}

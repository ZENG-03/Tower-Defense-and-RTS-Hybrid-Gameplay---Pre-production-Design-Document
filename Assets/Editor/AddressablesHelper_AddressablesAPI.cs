#if UNITY_EDITOR && ADDRESSABLES_PRESENT
using System;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;

// 编译时使用的 Addressables API 帮助类（当且仅当定义了 ADDRESSABLES_PRESENT 时编译）
// 使用 UnityEditor.AddressableAssets.Settings 的编辑器 API 将资源加入到指定的 Addressables 组，设置 address 和 labels。
// 该文件在有 Addressables 包并启用编译符时生效，提供比反射路径更可靠的实现。
public static class AddressablesHelper_AddressablesAPI
{
    // 将资源（通过 assetPath）加入到 Addressables：
    // - groupName：目标组名（为空则使用默认组）
    // - labels：逗号分隔的 label 列表
    // - address：为该 entry 设置的 address 字符串
    // - settingsAssetPath：可选的 AddressableAssetSettings 资源路径（若为空则使用默认 Settings 对象）
    // 返回：如果添加成功或条目已存在则返回 true。
    public static bool AddAssetToAddressables(string assetPath, string groupName, string labels, string address, string settingsAssetPath = null)
    {
        try
        {
            AddressableAssetSettings settings = null;
            if (!string.IsNullOrEmpty(settingsAssetPath))
            {
                settings = AssetDatabase.LoadAssetAtPath<AddressableAssetSettings>(settingsAssetPath);
            }
            if (settings == null)
            {
                settings = AddressableAssetSettingsDefaultObject.Settings;
            }
            if (settings == null) return false;

            AddressableAssetGroup targetGroup = null;
            if (!string.IsNullOrEmpty(groupName))
            {
                foreach (var g in settings.groups)
                {
                    if (g != null && g.Name == groupName)
                    {
                        targetGroup = g; break;
                    }
                }
            }
            if (targetGroup == null) targetGroup = settings.DefaultGroup;

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return false;

            var entry = settings.FindAssetEntry(guid);
            if (entry != null)
            {
                if (!string.IsNullOrEmpty(address)) entry.SetAddress(address);
                if (!string.IsNullOrEmpty(labels))
                {
                    var labs = labels.Split(new char[]{','}, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var lab in labs)
                    {
                        var l = lab.Trim();
                        settings.AddLabel(l, false);
                        entry.SetLabel(l, true, false, true);
                    }
                }
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, true);
                AssetDatabase.SaveAssets();
                return true;
            }

            var newEntry = settings.CreateOrMoveEntry(guid, targetGroup);
            if (newEntry != null)
            {
                if (!string.IsNullOrEmpty(address)) newEntry.SetAddress(address);
                if (!string.IsNullOrEmpty(labels))
                {
                    var labs = labels.Split(new char[]{','}, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var lab in labs)
                    {
                        var l = lab.Trim();
                        settings.AddLabel(l, false);
                        newEntry.SetLabel(l, true, false, true);
                    }
                }
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, newEntry, true);
                AssetDatabase.SaveAssets();
                return true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Addressables API add failed: " + ex);
        }
        return false;
    }
}
#endif

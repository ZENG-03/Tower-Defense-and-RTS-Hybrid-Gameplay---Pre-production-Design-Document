#if UNITY_EDITOR
using System;
using UnityEngine;

/// <summary>
/// Addressables 辅助类（使用反射的回退实现）。
/// 提供 AddAssetToAddressables 方法：尝试通过反射将导入的资源添加到 Addressables 的某个组中并设置 address 与 labels。
/// 如果项目安装了 Addressables 且启用了编译期实现（定义了 ADDRESSABLES_PRESENT），将使用编译期实现以获得更可靠的行为。
/// </summary>
public static class AddressablesHelper
{
    /// <summary>
    /// 将指定路径的资源加入 Addressables：
    /// - assetPath：资源相对于项目的路径（如 Assets/..）
    /// - groupName：目标组名（为空则使用默认组）
    /// - labels：逗号分隔的 label 列表（可为空）
    /// - address：为该条目设置的 address 字符串（可为空）
    /// - settingsAssetPath：可选的 AddressableAssetSettings 资源路径（为空则使用默认 Settings 对象）
    /// 返回：若成功添加或条目已存在则返回 true，否则返回 false。
    /// </summary>
    public static bool AddAssetToAddressables(string assetPath, string groupName, string labels, string address, string settingsAssetPath = null)
    {
#if ADDRESSABLES_PRESENT
        // 如果在编译期有 Addressables 实现，则调用编译期的 API 实现文件。
        return AddressablesHelper_AddressablesAPI.AddAssetToAddressables(assetPath, groupName, labels, address, settingsAssetPath);
#else
        try
        {
            // 反射路径：尝试定位 AddressableAssetSettingsDefaultObject 与 AddressableAssetSettings 类型
            var defaultObjType = Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettingsDefaultObject, Unity.Addressables.Editor");
            var settingsType = Type.GetType("UnityEditor.AddressableAssets.Settings.AddressableAssetSettings, Unity.Addressables.Editor");
            if (defaultObjType == null || settingsType == null)
            {
                Debug.LogWarning("项目中未检测到 Addressables 编辑器 API（反射）。跳过将资源加入 Addressables 的操作。");
                return false;
            }

            object settings = null;
            if (!string.IsNullOrEmpty(settingsAssetPath))
            {
                // 如果传入了 settings 资源路径，尝试从该路径加载并使用它
                var settingsObj = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(settingsAssetPath);
                if (settingsObj != null && settingsType.IsInstanceOfType(settingsObj)) settings = settingsObj;
            }

            if (settings == null)
            {
                var settingsProp = defaultObjType.GetProperty("Settings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
                settings = settingsProp.GetValue(null, null);
            }

            if (settings == null) return false;

            var settingsTypeInst = settings.GetType();
            // 获取 groups 列表
            var groupsProp = settingsTypeInst.GetProperty("groups", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            var groups = groupsProp.GetValue(settings, null) as System.Collections.IEnumerable;

            object targetGroup = null;
            if (!string.IsNullOrEmpty(groupName))
            {
                foreach (var g in groups)
                {
                    var nameProp = g.GetType().GetProperty("Name") ?? g.GetType().GetProperty("name");
                    string gname = nameProp != null ? (string)nameProp.GetValue(g, null) : g.ToString();
                    if (gname == groupName) { targetGroup = g; break; }
                }
            }

            // 如果没找到目标组，则回退到默认组
            if (targetGroup == null)
            {
                var defaultGroupProp = settingsTypeInst.GetProperty("DefaultGroup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                if (defaultGroupProp != null) targetGroup = defaultGroupProp.GetValue(settings, null);
            }

            // 获取资源 GUID
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return false;

            // 检查条目是否已存在（尝试调用 FindAssetEntry）
            var findMethod = settingsTypeInst.GetMethod("FindAssetEntry", new Type[] { typeof(string) });
            if (findMethod != null)
            {
                var existing = findMethod.Invoke(settings, new object[] { guid });
                if (existing != null)
                {
                    // 若存在，尝试设置 address 与 labels
                    var entryType = existing.GetType();
                    var addressProp = entryType.GetProperty("address");
                    if (addressProp != null && !string.IsNullOrEmpty(address)) addressProp.SetValue(existing, address, null);
                    if (!string.IsNullOrEmpty(labels))
                    {
                        var addLabelMethod = settingsTypeInst.GetMethod("AddLabel");
                        var setLabelMethod = entryType.GetMethod("SetLabel", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                        if (addLabelMethod != null && setLabelMethod != null)
                        {
                            string[] labs = labels.Split(new char[]{','}, StringSplitOptions.RemoveEmptyEntries);
                            foreach(var lab in labs)
                            {
                                string L = lab.Trim();
                                try { addLabelMethod.Invoke(settings, new object[]{ L }); } catch {};
                                try { setLabelMethod.Invoke(existing, new object[]{ L, true }); } catch {};
                            }
                        }
                    }
                    // 标记 settings 为已更改
                    var setDirtyMethod = settingsTypeInst.GetMethod("SetDirty", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                    if (setDirtyMethod != null) setDirtyMethod.Invoke(settings, null);
                    return true;
                }
            }

            // 若不存在条目，则尝试创建新条目
            var createMethod = settingsTypeInst.GetMethod("CreateOrMoveEntry", new Type[] { typeof(string), targetGroup != null ? targetGroup.GetType() : typeof(object) });
            if (createMethod != null)
            {
                var entry = createMethod.Invoke(settings, new object[] { guid, targetGroup });
                if (entry != null)
                {
                    var entryType = entry.GetType();
                    var addressProp = entryType.GetProperty("address");
                    if (addressProp != null && !string.IsNullOrEmpty(address)) addressProp.SetValue(entry, address, null);
                    // 设置 labels
                    if (!string.IsNullOrEmpty(labels))
                    {
                        var addLabelMethod = settingsTypeInst.GetMethod("AddLabel");
                        var setLabelMethod = entryType.GetMethod("SetLabel", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                        string[] labs = labels.Split(new char[]{','}, StringSplitOptions.RemoveEmptyEntries);
                        foreach(var lab in labs)
                        {
                            string L = lab.Trim();
                            try { addLabelMethod?.Invoke(settings, new object[]{ L }); } catch {};
                            try { setLabelMethod?.Invoke(entry, new object[]{ L, true }); } catch {};
                        }
                    }
                    var setDirtyMethod = settingsTypeInst.GetMethod("SetDirty", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                    if (setDirtyMethod != null) setDirtyMethod.Invoke(settings, null);
                    return true;
                }
            }
        }
        catch(Exception ex)
        {
            Debug.LogWarning("Addressables reflection integration failed: " + ex.Message);
        }
        return false;
#endif
    }
}
#endif

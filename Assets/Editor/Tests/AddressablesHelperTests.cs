#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using System.IO;

// EditMode 测试：覆盖 AddressablesHelper 的安全性（确保在有或无 Addressables 的环境下不会抛异常）
public class AddressablesHelperTests
{
    string folder = "Assets/Editor/HUDTests";
    string assetPath;

    [SetUp]
    public void SetUp()
    {
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Editor", "HUDTests");
        assetPath = Path.Combine(folder, "temp_test.png").Replace("\\", "/");
        Texture2D tex = new Texture2D(8, 8);
        for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) tex.SetPixel(x, y, Color.magenta);
        tex.Apply();
        File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
    }

    [TearDown]
    public void TearDown()
    {
        if (!string.IsNullOrEmpty(assetPath))
        {
            AssetDatabase.DeleteAsset(assetPath);
        }
        if (AssetDatabase.IsValidFolder(folder))
        {
            // 尝试删除空文件夹
            AssetDatabase.DeleteAsset(folder);
        }
        AssetDatabase.Refresh();
    }

    [Test]
    public void AddAssetToAddressables_DoesNotThrow()
    {
        // 该测试只验证调用不抛异常；具体是否成功加入 Addressables 依赖项目环境（包/编译符）
        Assert.DoesNotThrow(() =>
        {
            bool added = AddressablesHelper.AddAssetToAddressables(assetPath, "", "test_label", Path.GetFileNameWithoutExtension(assetPath), null);
            Debug.Log("AddressablesHelper returned: " + added);
        });
    }
}
#endif


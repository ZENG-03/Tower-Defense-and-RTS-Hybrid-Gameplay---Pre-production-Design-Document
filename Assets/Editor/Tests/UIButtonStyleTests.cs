#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.IO;
using TD_RTS.UI;

public class UIButtonStyleTests
{
    GameObject go;
    string testFolder = "Assets/Editor/Tests/Temp";

    [SetUp]
    public void SetUp()
    {
        // 创建干净的临时对象
        go = new GameObject("UIButtonStyleTest_GO");
        if (!AssetDatabase.IsValidFolder("Assets/Editor/Tests"))
            AssetDatabase.CreateFolder("Assets/Editor", "Tests");
        if (!AssetDatabase.IsValidFolder(testFolder))
            AssetDatabase.CreateFolder("Assets/Editor/Tests", "Temp");
    }

    [TearDown]
    public void TearDown()
    {
        if (go != null)
            Object.DestroyImmediate(go);

        // 清理测试文件夹下的资产
        if (AssetDatabase.IsValidFolder(testFolder))
        {
            // 删除所有文件在该目录
            string[] assets = AssetDatabase.FindAssets("", new[] { testFolder });
            foreach (var a in assets)
            {
                string path = AssetDatabase.GUIDToAssetPath(a);
                if (!string.IsNullOrEmpty(path)) AssetDatabase.DeleteAsset(path);
            }
            // 删除目录（Unity 不直接删除空文件夹，这一步可留空）
            AssetDatabase.Refresh();
        }
    }

    [Test]
    public void TestApplyStyle_GeneratesSprite()
    {
        var img = go.AddComponent<Image>();
        var style = go.AddComponent<UIButtonStyle>();
        style.background = img;
        style.topColor = Color.red;
        style.bottomColor = Color.blue;
        style.texWidth = 64;
        style.texHeight = 32;
        style.cornerRadius = 6;

        style.ApplyStyle();

        Assert.IsNotNull(img.sprite, "ApplyStyle 应该为背景生成或分配一个 Sprite");
        Assert.AreEqual(Image.Type.Sliced, img.type, "生成的 Sprite 应被设置为 Sliced 类型以支持九宫格");
    }

    [Test]
    public void TestSaveGeneratedSpriteToAsset_WritesFile()
    {
        var img = go.AddComponent<Image>();
        var style = go.AddComponent<UIButtonStyle>();
        style.background = img;
        style.topColor = Color.green;
        style.bottomColor = Color.black;
        style.texWidth = 32;
        style.texHeight = 16;
        style.cornerRadius = 4;

        // 生成运行时贴图并保存为 asset
        string fileName = "unittest_btn.png";
        string path = style.SaveGeneratedSpriteToAsset(testFolder, fileName);

        // 刷新并检查 asset 是否存在
        AssetDatabase.Refresh();
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        Assert.IsNotNull(sp, "Saved sprite asset 应存在于磁盘并可被加载");
    }
}
#endif


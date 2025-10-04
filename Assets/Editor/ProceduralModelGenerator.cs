using UnityEditor;
using UnityEngine;

// 简单的 Unity 编辑器工具：生成低多边形占位模型并保存为 Prefab。
// 这些模型使用内置基本体（primitive），因此无需外部模型文件即可工作。
public static class ProceduralModelGenerator
{
    [MenuItem("Tools/Generate/LowPoly Tower")]
    public static void GenerateTower()
    {
        // 根对象
        var root = new GameObject("Procedural_Tower");

        // 底座（圆柱）
        var baseObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseObj.name = "Base";
        baseObj.transform.SetParent(root.transform, false);
        baseObj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        baseObj.transform.localScale = new Vector3(2.0f, 1.0f, 2.0f);

        // 城垛（在顶部周围放置 6 个立方体）
        int count = 6;
        float radius = 1.6f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Battlement_" + i;
            cube.transform.SetParent(root.transform, false);
            cube.transform.localScale = new Vector3(0.4f, 0.6f, 0.4f);
            cube.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 1.1f, Mathf.Sin(angle) * radius);
        }

        // 屋顶（球体缩放近似圆顶）
        var roof = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        roof.name = "Roof";
        roof.transform.SetParent(root.transform, false);
        roof.transform.localScale = new Vector3(1.8f, 1.0f, 1.8f);
        roof.transform.localPosition = new Vector3(0f, 1.8f, 0f);

        // 简单的颜色材质（使用 sharedMaterial 避免编辑器泄漏）
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.8f, 0.7f, 0.6f);
        AssignMaterialRecursive(root, mat);

        // 确保输出文件夹存在
        string outputPath = "Assets/ProceduralPrefabs";
        if (!AssetDatabase.IsValidFolder(outputPath))
        {
            AssetDatabase.CreateFolder("Assets", "ProceduralPrefabs");
        }

        // 保存为 prefab
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(outputPath + "/Procedural_Tower.prefab");
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        // 清理场景中的临时对象
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Procedural tower prefab created at: " + prefabPath);
    }

    [MenuItem("Tools/Generate/LowPoly Unit")]
    public static void GenerateUnit()
    {
        var root = new GameObject("Procedural_Unit");

        // 身体（胶囊体）
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.6f, 0.8f, 0.6f);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);

        // 头部（球体）
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform, false);
        head.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
        head.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        // 简单武器（立方体）
        var weapon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        weapon.name = "Weapon";
        weapon.transform.SetParent(root.transform, false);
        weapon.transform.localScale = new Vector3(0.1f, 0.1f, 0.8f);
        weapon.transform.localPosition = new Vector3(0.4f, 1.0f, 0f);

        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.4f, 0.6f, 0.9f);
        AssignMaterialRecursive(root, mat);

        // 保存为 prefab
        string outputPath = "Assets/ProceduralPrefabs";
        if (!AssetDatabase.IsValidFolder(outputPath))
        {
            AssetDatabase.CreateFolder("Assets", "ProceduralPrefabs");
        }

        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(outputPath + "/Procedural_Unit.prefab");
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Procedural unit prefab created at: " + prefabPath);
    }

    // 生成塔的多个变体并批量保存
    [MenuItem("Tools/Generate/Batch Generate Tower Variants")]
    public static void GenerateTowerVariants()
    {
        int variants = 6; // 默认生成数量
        for (int i = 0; i < variants; i++)
        {
            GenerateTowerVariant(i);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Generated {variants} tower variants.");
    }

    private static void GenerateTowerVariant(int index)
    {
        var root = new GameObject($"Procedural_Tower_Var_{index}");

        // 随机化底座大小
        float baseScale = Random.Range(1.2f, 2.4f);
        var baseObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseObj.name = "Base";
        baseObj.transform.SetParent(root.transform, false);
        baseObj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        baseObj.transform.localScale = new Vector3(baseScale, 1.0f, baseScale);

        // 随机化城垛数量与半径
        int count = Random.Range(4, 9);
        float radius = baseScale * 0.8f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Battlement_" + i;
            cube.transform.SetParent(root.transform, false);
            cube.transform.localScale = new Vector3(0.3f + Random.Range(0f, 0.3f), 0.4f + Random.Range(0f, 0.4f), 0.3f);
            cube.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, 1.0f + Random.Range(-0.1f, 0.2f), Mathf.Sin(angle) * radius);
        }

        // 屋顶
        var roof = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        roof.name = "Roof";
        roof.transform.SetParent(root.transform, false);
        roof.transform.localScale = new Vector3(baseScale * 0.9f, 0.8f, baseScale * 0.9f);
        roof.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        // 随机材质颜色
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(Random.Range(0.3f, 0.9f), Random.Range(0.3f, 0.9f), Random.Range(0.3f, 0.9f));
        AssignMaterialRecursive(root, mat);

        string outputPath = "Assets/ProceduralPrefabs";
        if (!AssetDatabase.IsValidFolder(outputPath))
        {
            AssetDatabase.CreateFolder("Assets", "ProceduralPrefabs");
        }
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(outputPath + $"/Procedural_Tower_Var_{index}.prefab");
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
    }

    // 生成单位的多个变体并批量保存
    [MenuItem("Tools/Generate/Batch Generate Unit Variants")]
    public static void GenerateUnitVariants()
    {
        int variants = 8; // 默认生成数量
        for (int i = 0; i < variants; i++)
        {
            GenerateUnitVariant(i);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Generated {variants} unit variants.");
    }

    private static void GenerateUnitVariant(int index)
    {
        var root = new GameObject($"Procedural_Unit_Var_{index}");

        // 身体随机化
        float bodyHeight = Random.Range(0.7f, 1.2f);
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.5f + Random.Range(0f, 0.3f), bodyHeight, 0.5f + Random.Range(0f, 0.3f));
        body.transform.localPosition = new Vector3(0f, bodyHeight, 0f);

        // 头部
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform, false);
        head.transform.localScale = new Vector3(0.3f + Random.Range(0f, 0.3f), 0.3f + Random.Range(0f, 0.3f), 0.3f + Random.Range(0f, 0.3f));
        head.transform.localPosition = new Vector3(0f, bodyHeight + 0.5f, 0f);

        // 武器长度随机化
        var weapon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        weapon.name = "Weapon";
        weapon.transform.SetParent(root.transform, false);
        float weaponLen = Random.Range(0.4f, 1.2f);
        weapon.transform.localScale = new Vector3(0.08f, 0.08f, weaponLen);
        weapon.transform.localPosition = new Vector3(0.4f, bodyHeight * 0.9f, 0f);

        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(Random.Range(0.2f, 0.9f), Random.Range(0.2f, 0.9f), Random.Range(0.2f, 0.9f));
        AssignMaterialRecursive(root, mat);

        string outputPath = "Assets/ProceduralPrefabs";
        if (!AssetDatabase.IsValidFolder(outputPath))
        {
            AssetDatabase.CreateFolder("Assets", "ProceduralPrefabs");
        }
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(outputPath + $"/Procedural_Unit_Var_{index}.prefab");
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
    }

    // 快速批量生成示例（塔 + 单位）
    [MenuItem("Tools/Generate/Batch Generate Mixed Prefabs")]
    public static void BatchGenerateMixed()
    {
        GenerateTowerVariants();
        GenerateUnitVariants();
        Debug.Log("Batch generate mixed prefabs completed.");
    }

    private static void AssignMaterialRecursive(GameObject go, Material mat)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            r.sharedMaterial = mat;
        }
    }
}

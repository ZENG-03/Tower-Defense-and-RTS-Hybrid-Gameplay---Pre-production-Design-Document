#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TD_RTS.Core.EditorTools
{
    public static class CreateFOWMaterial
    {
        private const string MENU_PATH = "Tools/FOW/创建示例FOW材质";
        [MenuItem(MENU_PATH)]
        public static void Create()
        {
            string matPath = "Assets/Materials";
            if(!System.IO.Directory.Exists(matPath)) System.IO.Directory.CreateDirectory(matPath);
            string full = matPath + "/FOWOverlay.mat";
            var shader = Shader.Find("Custom/UnlitFOWAlpha");
            if(shader == null){ Debug.LogError("未找到 Shader Custom/UnlitFOWAlpha，请确认已导入。"); return; }
            var mat = new Material(shader){ name = "FOWOverlay" };
            mat.SetColor("_Tint", Color.white);
            AssetDatabase.CreateAsset(mat, full);
            AssetDatabase.SaveAssets();
            Selection.activeObject = mat;
            Debug.Log("[CreateFOWMaterial] 已创建材质: " + full);
        }
    }
}
#endif


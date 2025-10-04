using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TD_RTS.Editor
{
    /// <summary>
    /// 占位资源替换工具 - 帮助识别和替换项目中的占位资源
    /// </summary>
    public class PlaceholderResourceReplacer : EditorWindow
    {
        [Header("搜索配置")]
        public string[] placeholderKeywords = { "placeholder", "temp", "dummy", "test", "占位", "临时" };
        public string[] searchPaths = { "Assets/", "Assets/Art/", "Assets/Audio/", "Assets/UI/" };
        
        [Header("资源类型")]
        public bool searchModels = true;
        public bool searchTextures = true;
        public bool searchAudio = true;
        public bool searchPrefabs = true;
        public bool searchMaterials = true;
        
        [Header("替换配置")]
        public string replacementPath = "Assets/Art/Replacements/";
        public bool createBackup = true;
        public bool showPreview = true;
        
        // 搜索结果
        private List<PlaceholderResource> foundResources = new List<PlaceholderResource>();
        private Vector2 scrollPosition;
        private bool showSearchResults = false;
        
        [MenuItem("TD-RTS/占位资源替换工具")]
        public static void ShowWindow()
        {
            GetWindow<PlaceholderResourceReplacer>("占位资源替换工具");
        }
        
        private void OnGUI()
        {
            EditorGUILayout.LabelField("占位资源替换工具", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            DrawSearchConfiguration();
            EditorGUILayout.Space();
            
            DrawSearchButtons();
            EditorGUILayout.Space();
            
            if (showSearchResults)
            {
                DrawSearchResults();
            }
            
            EditorGUILayout.Space();
            DrawReplacementConfiguration();
        }
        
        private void DrawSearchConfiguration()
        {
            EditorGUILayout.LabelField("搜索配置", EditorStyles.boldLabel);
            
            EditorGUILayout.LabelField("占位关键词:");
            for (int i = 0; i < placeholderKeywords.Length; i++)
            {
                placeholderKeywords[i] = EditorGUILayout.TextField($"关键词 {i + 1}:", placeholderKeywords[i]);
            }
            
            if (GUILayout.Button("添加关键词"))
            {
                System.Array.Resize(ref placeholderKeywords, placeholderKeywords.Length + 1);
                placeholderKeywords[placeholderKeywords.Length - 1] = "";
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("搜索路径:");
            for (int i = 0; i < searchPaths.Length; i++)
            {
                searchPaths[i] = EditorGUILayout.TextField($"路径 {i + 1}:", searchPaths[i]);
            }
            
            if (GUILayout.Button("添加搜索路径"))
            {
                System.Array.Resize(ref searchPaths, searchPaths.Length + 1);
                searchPaths[searchPaths.Length - 1] = "Assets/";
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("资源类型:");
            searchModels = EditorGUILayout.Toggle("模型 (.fbx, .obj)", searchModels);
            searchTextures = EditorGUILayout.Toggle("纹理 (.png, .jpg, .tga)", searchTextures);
            searchAudio = EditorGUILayout.Toggle("音频 (.wav, .mp3, .ogg)", searchAudio);
            searchPrefabs = EditorGUILayout.Toggle("预制体 (.prefab)", searchPrefabs);
            searchMaterials = EditorGUILayout.Toggle("材质 (.mat)", searchMaterials);
        }
        
        private void DrawSearchButtons()
        {
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("搜索占位资源"))
            {
                SearchPlaceholderResources();
            }
            
            if (GUILayout.Button("清除结果"))
            {
                foundResources.Clear();
                showSearchResults = false;
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        private void DrawSearchResults()
        {
            EditorGUILayout.LabelField($"搜索结果 ({foundResources.Count} 个)", EditorStyles.boldLabel);
            
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            
            foreach (var resource in foundResources)
            {
                EditorGUILayout.BeginVertical("box");
                
                EditorGUILayout.BeginHorizontal();
                
                // 资源图标
                EditorGUILayout.LabelField(AssetDatabase.GetCachedIcon(resource.assetPath), GUILayout.Width(20), GUILayout.Height(20));
                
                // 资源信息
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField($"名称: {resource.assetName}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"路径: {resource.assetPath}");
                EditorGUILayout.LabelField($"类型: {resource.assetType}");
                EditorGUILayout.LabelField($"匹配关键词: {string.Join(", ", resource.matchedKeywords)}");
                EditorGUILayout.EndVertical();
                
                EditorGUILayout.EndHorizontal();
                
                // 操作按钮
                EditorGUILayout.BeginHorizontal();
                
                if (GUILayout.Button("选择"))
                {
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(resource.assetPath);
                    EditorGUIUtility.PingObject(Selection.activeObject);
                }
                
                if (GUILayout.Button("替换"))
                {
                    ReplaceResource(resource);
                }
                
                if (GUILayout.Button("删除"))
                {
                    if (EditorUtility.DisplayDialog("确认删除", $"确定要删除资源 {resource.assetName} 吗？", "确定", "取消"))
                    {
                        DeleteResource(resource);
                    }
                }
                
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawReplacementConfiguration()
        {
            EditorGUILayout.LabelField("替换配置", EditorStyles.boldLabel);
            
            replacementPath = EditorGUILayout.TextField("替换资源路径:", replacementPath);
            createBackup = EditorGUILayout.Toggle("创建备份", createBackup);
            showPreview = EditorGUILayout.Toggle("显示预览", showPreview);
            
            EditorGUILayout.Space();
            
            if (GUILayout.Button("生成替换报告"))
            {
                GenerateReplacementReport();
            }
        }
        
        private void SearchPlaceholderResources()
        {
            foundResources.Clear();
            
            foreach (string searchPath in searchPaths)
            {
                if (!Directory.Exists(searchPath))
                {
                    Debug.LogWarning($"搜索路径不存在: {searchPath}");
                    continue;
                }
                
                SearchInDirectory(searchPath);
            }
            
            showSearchResults = true;
            Debug.Log($"搜索完成，找到 {foundResources.Count} 个占位资源");
        }
        
        private void SearchInDirectory(string directory)
        {
            string[] files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
            
            foreach (string file in files)
            {
                if (IsValidAssetFile(file))
                {
                    string assetPath = file.Replace("\\", "/");
                    string fileName = Path.GetFileNameWithoutExtension(assetPath);
                    
                    // 检查文件名是否包含占位关键词
                    List<string> matchedKeywords = new List<string>();
                    foreach (string keyword in placeholderKeywords)
                    {
                        if (!string.IsNullOrEmpty(keyword) && fileName.ToLower().Contains(keyword.ToLower()))
                        {
                            matchedKeywords.Add(keyword);
                        }
                    }
                    
                    if (matchedKeywords.Count > 0)
                    {
                        var resource = new PlaceholderResource
                        {
                            assetPath = assetPath,
                            assetName = fileName,
                            assetType = GetAssetType(assetPath),
                            matchedKeywords = matchedKeywords.ToArray()
                        };
                        
                        foundResources.Add(resource);
                    }
                }
            }
        }
        
        private bool IsValidAssetFile(string filePath)
        {
            string extension = Path.GetExtension(filePath).ToLower();
            
            if (searchModels && (extension == ".fbx" || extension == ".obj" || extension == ".blend"))
                return true;
            if (searchTextures && (extension == ".png" || extension == ".jpg" || extension == ".jpeg" || extension == ".tga" || extension == ".psd"))
                return true;
            if (searchAudio && (extension == ".wav" || extension == ".mp3" || extension == ".ogg"))
                return true;
            if (searchPrefabs && extension == ".prefab")
                return true;
            if (searchMaterials && extension == ".mat")
                return true;
            
            return false;
        }
        
        private string GetAssetType(string assetPath)
        {
            string extension = Path.GetExtension(assetPath).ToLower();
            
            switch (extension)
            {
                case ".fbx":
                case ".obj":
                case ".blend":
                    return "模型";
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".tga":
                case ".psd":
                    return "纹理";
                case ".wav":
                case ".mp3":
                case ".ogg":
                    return "音频";
                case ".prefab":
                    return "预制体";
                case ".mat":
                    return "材质";
                default:
                    return "未知";
            }
        }
        
        private void ReplaceResource(PlaceholderResource resource)
        {
            string replacementFile = EditorUtility.OpenFilePanel("选择替换资源", replacementPath, GetFileExtension(resource.assetType));
            
            if (!string.IsNullOrEmpty(replacementFile))
            {
                if (createBackup)
                {
                    CreateBackup(resource.assetPath);
                }
                
                // 复制替换文件
                string newAssetPath = resource.assetPath;
                File.Copy(replacementFile, newAssetPath, true);
                AssetDatabase.Refresh();
                
                Debug.Log($"已替换资源: {resource.assetName}");
            }
        }
        
        private void DeleteResource(PlaceholderResource resource)
        {
            if (createBackup)
            {
                CreateBackup(resource.assetPath);
            }
            
            AssetDatabase.DeleteAsset(resource.assetPath);
            foundResources.Remove(resource);
            
            Debug.Log($"已删除资源: {resource.assetName}");
        }
        
        private void CreateBackup(string assetPath)
        {
            string backupPath = assetPath.Replace("Assets/", "Assets/Backups/");
            string backupDir = Path.GetDirectoryName(backupPath);
            
            if (!Directory.Exists(backupDir))
            {
                Directory.CreateDirectory(backupDir);
            }
            
            File.Copy(assetPath, backupPath, true);
        }
        
        private string GetFileExtension(string assetType)
        {
            switch (assetType)
            {
                case "模型":
                    return "fbx";
                case "纹理":
                    return "png";
                case "音频":
                    return "wav";
                case "预制体":
                    return "prefab";
                case "材质":
                    return "mat";
                default:
                    return "";
            }
        }
        
        private void GenerateReplacementReport()
        {
            string reportPath = "Assets/占位资源替换报告.txt";
            using (StreamWriter writer = new StreamWriter(reportPath))
            {
                writer.WriteLine("占位资源替换报告");
                writer.WriteLine($"生成时间: {System.DateTime.Now}");
                writer.WriteLine($"搜索关键词: {string.Join(", ", placeholderKeywords)}");
                writer.WriteLine($"搜索路径: {string.Join(", ", searchPaths)}");
                writer.WriteLine();
                writer.WriteLine($"找到 {foundResources.Count} 个占位资源:");
                writer.WriteLine();
                
                foreach (var resource in foundResources)
                {
                    writer.WriteLine($"名称: {resource.assetName}");
                    writer.WriteLine($"路径: {resource.assetPath}");
                    writer.WriteLine($"类型: {resource.assetType}");
                    writer.WriteLine($"匹配关键词: {string.Join(", ", resource.matchedKeywords)}");
                    writer.WriteLine();
                }
            }
            
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("报告生成完成", $"报告已保存到: {reportPath}", "确定");
        }
    }
    
    /// <summary>
    /// 占位资源数据结构
    /// </summary>
    [System.Serializable]
    public class PlaceholderResource
    {
        public string assetPath;
        public string assetName;
        public string assetType;
        public string[] matchedKeywords;
    }
}

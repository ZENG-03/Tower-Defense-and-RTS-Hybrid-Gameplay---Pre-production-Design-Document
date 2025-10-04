// 新增文件: Assets/Editor/MapDesignerWindow.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Globalization;
using System.Linq;

public class MapDesignerWindow : EditorWindow
{
    private int mapSize = 20;
    private float cellSize = 1f;
    private Vector2 scroll;
    private MapGrid tempGrid;
    private string exportPath = "Assets/Configs/map_descriptor_export.json";

    [MenuItem("Tools/Map Designer Window")]
    public static void ShowWindow()
    {
        var w = GetWindow<MapDesignerWindow>("Map Designer");
        w.minSize = new Vector2(400,300);
    }

    private void OnEnable()
    {
        EnsureGrid();
    }

    private void EnsureGrid()
    {
        if (tempGrid == null || tempGrid.mapSize != mapSize)
        {
            tempGrid = new MapGrid(mapSize);
        }
    }

    private void OnGUI()
    {
        GUILayout.Label("地图编辑器 (简化版)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        mapSize = EditorGUILayout.IntField("Map Size", mapSize);
        cellSize = EditorGUILayout.FloatField("Cell Size", cellSize);
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("重置网格"))
        {
            tempGrid = new MapGrid(mapSize);
        }

        EditorGUILayout.Space();
        GUILayout.Label("格子: 左键切换 Unbuildable, 右键切换 airPassable", EditorStyles.helpBox);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        EnsureGrid();
        int drawSize = Mathf.Min(40, mapSize);
        float displayCell = 16f;
        Rect gridRect = GUILayoutUtility.GetRect(drawSize * displayCell, drawSize * displayCell);

        // draw
        for (int x = 0; x < drawSize; x++)
        {
            for (int y = 0; y < drawSize; y++)
            {
                Rect r = new Rect(gridRect.x + x * displayCell, gridRect.y + y * displayCell, displayCell - 1, displayCell - 1);
                var tile = tempGrid.GetTile(x,y);
                Color col = Color.white;
                if (tile.tileType == MapGrid.TileType.Unbuildable) col = Color.gray;
                else if (tile.tileType == MapGrid.TileType.Base) col = Color.yellow;
                else col = Color.green * 0.8f;
                EditorGUI.DrawRect(r, col);
                if (tile.airPassable) EditorGUI.DrawRect(new Rect(r.x+2, r.y+2, r.width-4, r.height-4), new Color(0.2f,0.6f,1f,0.4f));

                // handle mouse
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    if (Event.current.button == 0)
                    {
                        // toggle Unbuildable
                        if (tile.tileType == MapGrid.TileType.Unbuildable) tempGrid.SetBuilding(x,y, MapGrid.TileType.Empty, null);
                        else tempGrid.SetUnbuildable(x,y, flightCost:1.0f, airPassable: tile.airPassable, noLanding: tile.noLanding);
                        Event.current.Use();
                    }
                    else if (Event.current.button == 1)
                    {
                        // toggle airPassable
                        tile.airPassable = !tile.airPassable;
                        Event.current.Use();
                    }
                }
            }
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        GUILayout.Label("导出/保存", EditorStyles.boldLabel);
        exportPath = EditorGUILayout.TextField("Export Path", exportPath);
        if (GUILayout.Button("导出为 MapDescriptor JSON"))
        {
            ExportToJson(exportPath);
            AssetDatabase.Refresh();
            Debug.Log("地图导出到: " + exportPath);
        }
    }

    /// <summary>
    /// 将当前临时网格导出为严格的 MapDescriptor JSON
    /// 特性/保证:
    /// - 使用 InvariantCulture 输出数值，避免本地化导致的小数分隔符问题
    /// - 按 x,y 顺序输出 tiles 数组，保证可重复导出顺序一致
    /// - 明确输出所有字段（即使为 null）以满足后端/schema 校验
    /// - 使用 UTF8 编码写入文件
    /// </summary>
    private void ExportToJson(string path)
    {
        if (tempGrid == null)
        {
            Debug.LogError("ExportToJson: tempGrid 为空，无法导出。请先生成或编辑网格。");
            return;
        }

        // Ensure extension
        if (!path.EndsWith(".json")) path = path + ".json";

        // Build JSON using StringBuilder for deterministic formatting
        var sb = new StringBuilder();
        var ci = CultureInfo.InvariantCulture;

        sb.AppendLine("{");
        sb.AppendFormat(ci, "  \"mapSize\": {0},\n", tempGrid.mapSize);
        sb.AppendFormat(ci, "  \"buildableMargin\": {0},\n", 1);
        sb.AppendFormat(ci, "  \"seed\": {0},\n", 0);
        sb.AppendLine("  \"parameters\": {\"neutralStructureCount\":0},");
        sb.AppendLine("  \"tiles\": [");

        bool first = true;

        // Collect tile entries and sort by x then y to ensure stable order
        var entries = new List<System.Tuple<int,int,MapGrid.Tile>>();
        for (int x = 0; x < tempGrid.mapSize; x++)
        {
            for (int y = 0; y < tempGrid.mapSize; y++)
            {
                entries.Add(System.Tuple.Create(x, y, tempGrid.GetTile(x, y)));
            }
        }
        var ordered = entries.OrderBy(e => e.Item1).ThenBy(e => e.Item2);

        foreach (var e in ordered)
        {
            int x = e.Item1; int y = e.Item2; var t = e.Item3;
            if (!first) sb.AppendLine(",");
            first = false;

            sb.Append("    {");
            sb.AppendFormat(ci, "\"x\":{0}, \"y\":{1}, \"tileType\":\"{2}\", \"isOccupied\":{3}, \"airPassable\":{4}, \"flightCostMultiplier\":{5}, \"noLanding\":{6}", x, y, t.tileType.ToString(), t.isOccupied.ToString().ToLower(), t.airPassable.ToString().ToLower(), t.flightCostMultiplier.ToString(ci), t.noLanding.ToString().ToLower());

            if (t.building != null)
            {
                sb.AppendFormat(ci, ", \"building\": {{ \"id\": \"{0}\", \"type\": \"{1}\", \"owner\": \"{2}\", \"hp\": {3}, \"allowAirCapture\": {4} }}", EscapeJsonString(t.building.id), EscapeJsonString(t.building.type), EscapeJsonString(t.building.owner), t.building.hp, t.building.allowAirCapture.ToString().ToLower());
            }
            else
            {
                sb.Append(", \"building\": null");
            }

            sb.Append(" }");
        }

        sb.AppendLine();
        sb.AppendLine("  ]");
        sb.AppendLine("}");

        // ensure directory exists
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private string EscapeJsonString(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    [System.Serializable]
    private class MapDescriptorExportFull
    {
        public int mapSize;
        public int buildableMargin;
        public int seed;
        public List<MapTileEntry> tiles;
        public Dictionary<string, object> parameters;
    }

    [System.Serializable]
    private class MapTileEntry
    {
        public int x;
        public int y;
        public string tileType;
        public bool isOccupied;
        public bool airPassable;
        public float flightCostMultiplier;
        public bool noLanding;
        public MapBuildingEntry building;
    }

    [System.Serializable]
    private class MapBuildingEntry
    {
        public string id;
        public string type;
        public string owner;
        public int hp;
        public bool allowAirCapture;
    }

    // JsonUtility cannot serialize top-level generic dictionaries; use wrapper to ensure valid JSON structure
    [System.Serializable]
    private class SerializationWrapper<T>
    {
        public T data;
        public SerializationWrapper(T d) { data = d; }
    }
}
#endif

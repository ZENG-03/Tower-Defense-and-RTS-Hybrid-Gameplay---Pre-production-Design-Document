using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    /// <summary>
    /// 基础 Fog of War 系统（CPU 网格版）
    /// 目标：
    /// 1. 维护两个布尔网格：当前可见 (visible) 与 已探索 (explored)
    /// 2. 使用 VisionSystem 的玩家可见单位对网格打光（圆形刷）
    /// 3. 可选：生成一张灰度贴图 (0=黑未探索, 0.5=已探索不可见, 1=当前可见) 供美术/调试
    /// 4. 提供 API: IsVisible, IsExplored, GetFOWTexture
    /// 5. Debug 模式下绘制简易 Gizmos
    /// （后续可用 Compute / Shader Graph 优化, 这里保持最小可用实现）
    /// </summary>
    public class FogOfWarSystem : MonoBehaviour
    {
        [Header("网格设置")] public int width = 128; public int height = 128; public float cellSize = 1f;
        [Tooltip("世界坐标左下角原点（网格 (0,0) 对应世界位置）")] public Vector3 worldOrigin = Vector3.zero;
        [Header("刷新设置")] public float updateInterval = 0.25f; public bool liveUpdate = true;
        [Header("可见刷半径采样步长(越小越圆滑) ")] public float revealStep = 0.5f;
        [Header("调试")] public bool generateTexture = true; public bool drawGizmos = false; public Gradient debugGradient;

        private float timer;
        private bool[,] visible;
        private bool[,] explored;
        private Texture2D fowTexture; // 0=黑,0.5=灰(已探索),1=白(当前可见)
        private Color[] buffer;

        private int lastVisibleCount = 0; private int lastExploredCount = 0;

        public static FogOfWarSystem Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this; else Destroy(gameObject);
            visible = new bool[width, height]; explored = new bool[width, height];
            if (generateTexture)
            {
                fowTexture = new Texture2D(width, height, TextureFormat.R8, false, true);
                fowTexture.name = "FOW_Runtime";
                buffer = new Color[width * height];
                ClearTexture();
            }
            if (debugGradient == null)
            {
                debugGradient = new Gradient();
                debugGradient.colorKeys = new[]{ new GradientColorKey(Color.black,0), new GradientColorKey(Color.gray,0.5f), new GradientColorKey(Color.white,1)};
            }
        }

        private void Update()
        {
            if(!liveUpdate) return;
            timer += Time.deltaTime;
            if(timer >= updateInterval)
            {
                timer = 0f;
                RebuildVisibility();
            }
        }

        public void ForceRebuild(){ RebuildVisibility(); }

        void RebuildVisibility()
        {
            // 清空 visible
            System.Array.Clear(visible, 0, visible.Length);
            lastVisibleCount = 0; // reset counters
            // 获取玩家单位可见集合
            if (VisionSystem.Instance == null)
                return;
            var units = VisionSystem.Instance.GetVisibleUnits(GameEntity.Owner.Player);
            foreach(var unit in units)
            {
                if(unit == null) continue;
                StampCircle(unit.worldPosition, unit.visionRange);
            }
            // 更新 explored & Texture
            if (generateTexture)
            {
                int idx = 0;
                lastExploredCount = 0;
                for(int y=0;y<height;y++)
                {
                    for(int x=0;x<width;x++)
                    {
                        bool v = visible[x,y];
                        if (v) { explored[x,y] = true; lastVisibleCount++; }
                        if (explored[x,y]) lastExploredCount++;
                        float val = v ? 1f : (explored[x,y] ? 0.5f : 0f);
                        buffer[idx++] = new Color(val,val,val,1f);
                    }
                }
                fowTexture.SetPixels(buffer); fowTexture.Apply(false);
            }
        }

        void StampCircle(Vector3 worldPos, float radius)
        {
            Vector2 gridPosF = WorldToGridFloat(worldPos);
            int minX = Mathf.Clamp(Mathf.FloorToInt((gridPosF.x - radius) / cellSize), 0, width-1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((gridPosF.x + radius) / cellSize), 0, width-1);
            int minY = Mathf.Clamp(Mathf.FloorToInt((gridPosF.y - radius) / cellSize), 0, height-1);
            int maxY = Mathf.Clamp(Mathf.CeilToInt((gridPosF.y + radius) / cellSize), 0, height-1);
            float rSqr = radius * radius;
            for(int y=minY; y<=maxY; y++)
            {
                for(int x=minX; x<=maxX; x++)
                {
                    Vector3 cellWorld = GridToWorldCenter(x,y);
                    Vector3 diff = cellWorld - worldPos; diff.y = 0f;
                    if(diff.sqrMagnitude <= rSqr)
                    {
                        visible[x,y] = true;
                    }
                }
            }
        }

        Vector2 WorldToGridFloat(Vector3 w)
        {
            Vector3 local = w - worldOrigin;
            return new Vector2(local.x, local.z);
        }
        public bool IsVisibleWorld(Vector3 w)
        {
            GridFromWorld(w, out int gx, out int gy);
            if(gx<0||gy<0||gx>=width||gy>=height) return false; return visible[gx,gy];
        }
        public bool IsExploredWorld(Vector3 w)
        {
            GridFromWorld(w, out int gx, out int gy);
            if(gx<0||gy<0||gx>=width||gy>=height) return false; return explored[gx,gy];
        }
        void GridFromWorld(Vector3 w, out int gx, out int gy)
        {
            Vector3 local = w - worldOrigin; gx = Mathf.FloorToInt(local.x / cellSize); gy = Mathf.FloorToInt(local.z / cellSize);
        }
        Vector3 GridToWorldCenter(int gx,int gy){ return worldOrigin + new Vector3((gx+0.5f)*cellSize, 0f, (gy+0.5f)*cellSize); }

        void ClearTexture(){ if(fowTexture==null) return; for(int i=0;i<buffer.Length;i++) buffer[i]=Color.black; fowTexture.SetPixels(buffer); fowTexture.Apply(false); }
        public Texture2D GetFOWTexture()=> fowTexture;
        public float GetVisibleRatio(){ int total = width*height; if(total<=0) return 0f; return (float)lastVisibleCount / total; }
        public float GetExploredRatio(){ int total = width*height; if(total<=0) return 0f; return (float)lastExploredCount / total; }

        private void OnDrawGizmos(){ if(!drawGizmos || visible==null) return; Gizmos.color = Color.white; float half = cellSize*0.5f; for(int y=0;y<height;y++){ for(int x=0;x<width;x++){ if(!explored[x,y] && !visible[x,y]) continue; float val = visible[x,y]?1f:(explored[x,y]?0.5f:0f); Color c = debugGradient!=null? debugGradient.Evaluate(val): new Color(val,val,val,0.6f); Gizmos.color = c; Vector3 center = GridToWorldCenter(x,y); Gizmos.DrawCube(center + Vector3.up*0.05f, new Vector3(cellSize,0.02f,cellSize)); } } }
    }
}

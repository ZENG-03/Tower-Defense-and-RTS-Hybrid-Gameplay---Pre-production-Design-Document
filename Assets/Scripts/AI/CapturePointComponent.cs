// 新增文件: Assets/Scripts/AI/CapturePointComponent.cs
// 说明: 可挂在场景对象上的中立点数据组件，用于 AIStrategyDirector 在运行时发现并评估

using UnityEngine;

namespace TD_RTS.AI
{
    public class CapturePointComponent : MonoBehaviour
    {
        [Tooltip("格子坐标（tile）")]
        public Vector2Int tilePosition = new Vector2Int(0, 0);
        public float resource = 0f;
        public float strategic = 0f;
        public float baseValue = 0f;
        public bool allowAirCapture = false;

        public CapturePoint ToCapturePoint()
        {
            return new CapturePoint
            {
                position = tilePosition,
                resource = resource,
                strategic = strategic,
                baseValue = baseValue,
                allowAirCapture = allowAirCapture
            };
        }
    }
}


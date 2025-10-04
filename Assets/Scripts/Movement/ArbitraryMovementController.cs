using UnityEngine;
using System.Collections.Generic;
using TD_RTS.Pathfinding;

namespace TD_RTS.Movement
{
    /// <summary>
    /// 任意方向移动控制器 - 控制单位沿任意方向路径移动
    /// </summary>
    public class ArbitraryMovementController : MonoBehaviour
    {
        [Header("移动配置")]
        public float moveSpeed = 5f;
        public float rotationSpeed = 180f;
        public float arrivalThreshold = 0.1f;
        public bool smoothRotation = true;
        public bool lookAtTarget = true;
        
        [Header("路径配置")]
        public bool autoFindPath = true;
        public float pathUpdateInterval = 0.5f;
        public bool enablePathPrediction = true;
        public float predictionDistance = 2f;
        
        [Header("调试配置")]
        public bool showPath = true;
        public bool showDebugInfo = false;
        public Color pathColor = Color.green;
        public Color currentTargetColor = Color.red;
        
        // 组件引用
        private Unit unit;
        private ArbitraryDirectionPathfinding pathfinding;
        private MapGrid mapGrid;
        
        // 移动状态
        private List<Vector3> currentPath = new List<Vector3>();
        private int currentPathIndex = 0;
        private Vector3 currentTarget;
        private bool isMoving = false;
        private bool hasReachedDestination = false;
        
        // 路径预测
        private Vector3 predictedPosition;
        private float lastPathUpdateTime;
        
        // 事件
        public System.Action<Vector3> OnReachedDestination;
        public System.Action<Vector3> OnPathBlocked;
        public System.Action<List<Vector3>> OnPathUpdated;
        
        private void Awake()
        {
            unit = GetComponent<Unit>();
            pathfinding = FindObjectOfType<ArbitraryDirectionPathfinding>();
            mapGrid = FindObjectOfType<MapGrid>();
            
            if (unit == null)
            {
                Debug.LogError("ArbitraryMovementController: 需要Unit组件");
            }
            
            if (pathfinding == null)
            {
                Debug.LogError("ArbitraryMovementController: 需要ArbitraryDirectionPathfinding组件");
            }
        }
        
        private void Start()
        {
            // 初始化移动速度
            if (unit != null && unit.moveSpeed > 0)
            {
                moveSpeed = unit.moveSpeed;
            }
        }
        
        private void Update()
        {
            if (!isMoving || hasReachedDestination) return;
            
            UpdateMovement();
            UpdatePathPrediction();
            
            if (showDebugInfo)
            {
                Debug.Log($"移动状态: 目标={currentTarget}, 距离={Vector3.Distance(transform.position, currentTarget):F2}");
            }
        }
        
        /// <summary>
        /// 移动到指定位置
        /// </summary>
        public void MoveTo(Vector3 destination)
        {
            if (pathfinding == null || mapGrid == null)
            {
                Debug.LogWarning("ArbitraryMovementController: 寻路系统或地图网格未初始化");
                return;
            }
            
            // 计算路径
            currentPath = pathfinding.FindArbitraryPath(transform.position, destination, unit, mapGrid);
            
            if (currentPath.Count == 0)
            {
                Debug.LogWarning("ArbitraryMovementController: 无法找到有效路径");
                OnPathBlocked?.Invoke(destination);
                return;
            }
            
            // 初始化移动状态
            currentPathIndex = 0;
            isMoving = true;
            hasReachedDestination = false;
            lastPathUpdateTime = Time.time;
            
            // 设置第一个目标点
            if (currentPath.Count > 1)
            {
                currentTarget = currentPath[1]; // 跳过起点
                currentPathIndex = 1;
            }
            else
            {
                currentTarget = destination;
                currentPathIndex = 0;
            }
            
            OnPathUpdated?.Invoke(new List<Vector3>(currentPath));
            
            if (showDebugInfo)
            {
                Debug.Log($"开始移动到 {destination}, 路径点数: {currentPath.Count}");
            }
        }
        
        /// <summary>
        /// 停止移动
        /// </summary>
        public void Stop()
        {
            isMoving = false;
            hasReachedDestination = true;
            currentPath.Clear();
            currentPathIndex = 0;
            
            if (showDebugInfo)
            {
                Debug.Log("停止移动");
            }
        }
        
        /// <summary>
        /// 更新移动逻辑
        /// </summary>
        private void UpdateMovement()
        {
            if (currentPathIndex >= currentPath.Count)
            {
                // 到达终点
                hasReachedDestination = true;
                isMoving = false;
                OnReachedDestination?.Invoke(currentPath[currentPath.Count - 1]);
                return;
            }
            
            currentTarget = currentPath[currentPathIndex];
            Vector3 direction = (currentTarget - transform.position).normalized;
            float distance = Vector3.Distance(transform.position, currentTarget);
            
            // 检查是否到达当前目标点
            if (distance <= arrivalThreshold)
            {
                currentPathIndex++;
                if (currentPathIndex < currentPath.Count)
                {
                    currentTarget = currentPath[currentPathIndex];
                }
                return;
            }
            
            // 移动
            Vector3 movement = direction * moveSpeed * Time.deltaTime;
            transform.position += movement;
            
            // 旋转
            if (lookAtTarget && direction != Vector3.zero)
            {
                UpdateRotation(direction);
            }
        }
        
        /// <summary>
        /// 更新旋转
        /// </summary>
        private void UpdateRotation(Vector3 direction)
        {
            if (smoothRotation)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, 
                    targetRotation, 
                    rotationSpeed * Time.deltaTime
                );
            }
            else
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }
        
        /// <summary>
        /// 更新路径预测
        /// </summary>
        private void UpdatePathPrediction()
        {
            if (!enablePathPrediction) return;
            
            // 预测未来位置
            Vector3 velocity = (currentTarget - transform.position).normalized * moveSpeed;
            predictedPosition = transform.position + velocity * predictionDistance;
            
            // 检查是否需要更新路径
            if (Time.time - lastPathUpdateTime >= pathUpdateInterval)
            {
                CheckPathValidity();
                lastPathUpdateTime = Time.time;
            }
        }
        
        /// <summary>
        /// 检查路径有效性
        /// </summary>
        private void CheckPathValidity()
        {
            if (currentPathIndex >= currentPath.Count) return;
            
            // 检查当前路径是否仍然有效
            for (int i = currentPathIndex; i < currentPath.Count; i++)
            {
                Vector3 pathPoint = currentPath[i];
                if (!IsPositionValid(pathPoint))
                {
                    // 路径被阻塞，重新计算
                    RecalculatePath();
                    break;
                }
            }
        }
        
        /// <summary>
        /// 检查位置是否有效
        /// </summary>
        private bool IsPositionValid(Vector3 position)
        {
            if (mapGrid == null) return true;
            
            Vector2Int gridPos = new Vector2Int(
                Mathf.RoundToInt(position.x),
                Mathf.RoundToInt(position.z)
            );
            
            var tile = mapGrid.GetTile(gridPos);
            if (tile == null) return false;
            
            // 根据单位类型检查
            if (unit.isFlying)
            {
                return tile.airPassable;
            }
            else
            {
                return tile.tileType != MapGrid.TileType.Obstacle && 
                       tile.tileType != MapGrid.TileType.Unbuildable &&
                       !tile.noLanding;
            }
        }
        
        /// <summary>
        /// 重新计算路径
        /// </summary>
        private void RecalculatePath()
        {
            if (currentPath.Count == 0) return;
            
            Vector3 destination = currentPath[currentPath.Count - 1];
            MoveTo(destination);
            
            if (showDebugInfo)
            {
                Debug.Log("重新计算路径");
            }
        }
        
        /// <summary>
        /// 获取当前移动状态
        /// </summary>
        public MovementState GetMovementState()
        {
            return new MovementState
            {
                isMoving = isMoving,
                hasReachedDestination = hasReachedDestination,
                currentTarget = currentTarget,
                pathProgress = currentPathIndex / (float)Mathf.Max(currentPath.Count, 1),
                remainingDistance = CalculateRemainingDistance()
            };
        }
        
        /// <summary>
        /// 计算剩余距离
        /// </summary>
        private float CalculateRemainingDistance()
        {
            if (currentPath.Count == 0) return 0f;
            
            float distance = 0f;
            Vector3 currentPos = transform.position;
            
            // 到当前目标点的距离
            if (currentPathIndex < currentPath.Count)
            {
                distance += Vector3.Distance(currentPos, currentPath[currentPathIndex]);
            }
            
            // 剩余路径点的距离
            for (int i = currentPathIndex + 1; i < currentPath.Count; i++)
            {
                distance += Vector3.Distance(currentPath[i - 1], currentPath[i]);
            }
            
            return distance;
        }
        
        /// <summary>
        /// 设置移动速度
        /// </summary>
        public void SetMoveSpeed(float speed)
        {
            moveSpeed = speed;
            if (unit != null)
            {
                unit.moveSpeed = speed;
            }
        }
        
        /// <summary>
        /// 获取移动速度
        /// </summary>
        public float GetMoveSpeed()
        {
            return moveSpeed;
        }
        
        /// <summary>
        /// 是否正在移动
        /// </summary>
        public bool IsMoving()
        {
            return isMoving && !hasReachedDestination;
        }
        
        /// <summary>
        /// 是否已到达目的地
        /// </summary>
        public bool HasReachedDestination()
        {
            return hasReachedDestination;
        }
        
        /// <summary>
        /// 获取当前路径
        /// </summary>
        public List<Vector3> GetCurrentPath()
        {
            return new List<Vector3>(currentPath);
        }
        
        /// <summary>
        /// 获取当前目标
        /// </summary>
        public Vector3 GetCurrentTarget()
        {
            return currentTarget;
        }
        
        private void OnDrawGizmos()
        {
            if (!showPath || currentPath.Count == 0) return;
            
            // 绘制路径
            Gizmos.color = pathColor;
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                Gizmos.DrawLine(currentPath[i], currentPath[i + 1]);
            }
            
            // 绘制当前目标
            if (currentPathIndex < currentPath.Count)
            {
                Gizmos.color = currentTargetColor;
                Gizmos.DrawWireSphere(currentPath[currentPathIndex], 0.5f);
            }
            
            // 绘制预测位置
            if (enablePathPrediction)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(predictedPosition, 0.3f);
            }
        }
    }
    
    /// <summary>
    /// 移动状态结构
    /// </summary>
    [System.Serializable]
    public struct MovementState
    {
        public bool isMoving;
        public bool hasReachedDestination;
        public Vector3 currentTarget;
        public float pathProgress;
        public float remainingDistance;
    }
}

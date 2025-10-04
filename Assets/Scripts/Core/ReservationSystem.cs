using UnityEngine;
using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;

namespace TD_RTS.Core
{
    /// <summary>
    /// 完善的预占位系统 - 支持生命周期管理、冲突解决、断线恢复
    /// </summary>
    public class ReservationSystem : MonoBehaviour
    {
        [Header("预占位配置")]
        public float defaultReservationDuration = 30f;
        public float maxReservationDuration = 300f;
        public float cleanupInterval = 5f;
        public bool enablePersistence = true;
        public bool enableConflictResolution = true;
        
        [Header("冲突解决配置")]
        public ConflictResolutionStrategy conflictStrategy = ConflictResolutionStrategy.Priority;
        public float priorityThreshold = 0.8f;
        public bool allowOverriding = true;
        
        [Header("断线恢复配置")]
        public float reconnectionTimeout = 60f;
        public bool autoRecoverOnReconnect = true;
        public float recoveryGracePeriod = 10f;
        
        [Header("调试配置")]
        public bool enableDebugLog = false;
        public bool showReservationGizmos = false;
        public Color reservationColor = Color.yellow;
        
        // 单例模式
        public static ReservationSystem Instance { get; private set; }
        
        // 预占位数据
        private Dictionary<string, Reservation> reservations = new Dictionary<string, Reservation>();
        private Dictionary<Vector2Int, List<string>> positionToReservations = new Dictionary<Vector2Int, List<string>>();
        private Dictionary<string, List<string>> ownerToReservations = new Dictionary<string, List<string>>();
        
        // 线程安全
        private readonly object reservationLock = new object();
        
        // 清理定时器
        private float lastCleanupTime;
        
        // 事件
        public event Action<Reservation> OnReservationCreated;
        public event Action<Reservation> OnReservationExpired;
        public event Action<Reservation> OnReservationConfirmed;
        public event Action<Reservation> OnReservationCancelled;
        public event Action<Reservation, Reservation> OnReservationConflict;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeSystem();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            if (enablePersistence)
            {
                LoadReservationsFromDisk();
            }
        }
        
        private void Update()
        {
            // 定期清理过期预占位
            if (Time.time - lastCleanupTime >= cleanupInterval)
            {
                CleanupExpiredReservations();
                lastCleanupTime = Time.time;
            }
        }
        
        /// <summary>
        /// 初始化系统
        /// </summary>
        private void InitializeSystem()
        {
            reservations.Clear();
            positionToReservations.Clear();
            ownerToReservations.Clear();
            
            if (enableDebugLog)
            {
                Debug.Log("ReservationSystem: 系统初始化完成");
            }
        }
        
        /// <summary>
        /// 创建预占位
        /// </summary>
        public string CreateReservation(Vector2Int position, string owner, string purpose, float duration = -1f, int priority = 0)
        {
            if (string.IsNullOrEmpty(owner))
            {
                Debug.LogWarning("ReservationSystem: 预占位所有者不能为空");
                return null;
            }
            
            if (duration <= 0)
            {
                duration = defaultReservationDuration;
            }
            
            duration = Mathf.Min(duration, maxReservationDuration);
            
            string reservationId = GenerateReservationId();
            var reservation = new Reservation
            {
                id = reservationId,
                position = position,
                owner = owner,
                purpose = purpose,
                priority = priority,
                createdAt = Time.time,
                expiresAt = Time.time + duration,
                status = ReservationStatus.Pending,
                confirmedAt = 0f,
                cancelledAt = 0f
            };
            
            lock (reservationLock)
            {
                // 检查冲突
                if (enableConflictResolution)
                {
                    var conflictResult = ResolveConflict(position, reservation);
                    if (conflictResult != ConflictResolutionResult.Success)
                    {
                        if (enableDebugLog)
                        {
                            Debug.Log($"ReservationSystem: 预占位冲突，结果: {conflictResult}");
                        }
                        return null;
                    }
                }
                
                // 添加预占位
                reservations[reservationId] = reservation;
                
                // 更新索引
                if (!positionToReservations.ContainsKey(position))
                {
                    positionToReservations[position] = new List<string>();
                }
                positionToReservations[position].Add(reservationId);
                
                if (!ownerToReservations.ContainsKey(owner))
                {
                    ownerToReservations[owner] = new List<string>();
                }
                ownerToReservations[owner].Add(reservationId);
                
                // 持久化
                if (enablePersistence)
                {
                    SaveReservationsToDisk();
                }
            }
            
            OnReservationCreated?.Invoke(reservation);
            
            if (enableDebugLog)
            {
                Debug.Log($"ReservationSystem: 创建预占位 {reservationId} 在位置 {position} 为 {owner}");
            }
            
            return reservationId;
        }
        
        /// <summary>
        /// 确认预占位
        /// </summary>
        public bool ConfirmReservation(string reservationId, string owner)
        {
            lock (reservationLock)
            {
                if (!reservations.TryGetValue(reservationId, out Reservation reservation))
                {
                    Debug.LogWarning($"ReservationSystem: 预占位 {reservationId} 不存在");
                    return false;
                }
                
                if (reservation.owner != owner)
                {
                    Debug.LogWarning($"ReservationSystem: 预占位 {reservationId} 不属于 {owner}");
                    return false;
                }
                
                if (reservation.status != ReservationStatus.Pending)
                {
                    Debug.LogWarning($"ReservationSystem: 预占位 {reservationId} 状态不是 Pending");
                    return false;
                }
                
                if (reservation.expiresAt <= Time.time)
                {
                    Debug.LogWarning($"ReservationSystem: 预占位 {reservationId} 已过期");
                    return false;
                }
                
                reservation.status = ReservationStatus.Confirmed;
                reservation.confirmedAt = Time.time;
                
                if (enablePersistence)
                {
                    SaveReservationsToDisk();
                }
            }
            
            OnReservationConfirmed?.Invoke(reservation);
            
            if (enableDebugLog)
            {
                Debug.Log($"ReservationSystem: 确认预占位 {reservationId}");
            }
            
            return true;
        }
        
        /// <summary>
        /// 取消预占位
        /// </summary>
        public bool CancelReservation(string reservationId, string owner)
        {
            lock (reservationLock)
            {
                if (!reservations.TryGetValue(reservationId, out Reservation reservation))
                {
                    return false;
                }
                
                if (reservation.owner != owner)
                {
                    return false;
                }
                
                reservation.status = ReservationStatus.Cancelled;
                reservation.cancelledAt = Time.time;
                
                // 从索引中移除
                RemoveFromIndexes(reservationId, reservation);
                
                if (enablePersistence)
                {
                    SaveReservationsToDisk();
                }
            }
            
            OnReservationCancelled?.Invoke(reservation);
            
            if (enableDebugLog)
            {
                Debug.Log($"ReservationSystem: 取消预占位 {reservationId}");
            }
            
            return true;
        }
        
        /// <summary>
        /// 检查位置是否被预占位
        /// </summary>
        public bool IsPositionReserved(Vector2Int position, string excludeOwner = null)
        {
            lock (reservationLock)
            {
                if (!positionToReservations.TryGetValue(position, out List<string> reservationIds))
                {
                    return false;
                }
                
                foreach (string reservationId in reservationIds)
                {
                    if (reservations.TryGetValue(reservationId, out Reservation reservation))
                    {
                        if (reservation.status == ReservationStatus.Pending || 
                            reservation.status == ReservationStatus.Confirmed)
                        {
                            if (excludeOwner == null || reservation.owner != excludeOwner)
                            {
                                if (reservation.expiresAt > Time.time)
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 获取位置的所有有效预占位
        /// </summary>
        public List<Reservation> GetReservationsAtPosition(Vector2Int position)
        {
            List<Reservation> result = new List<Reservation>();
            
            lock (reservationLock)
            {
                if (positionToReservations.TryGetValue(position, out List<string> reservationIds))
                {
                    foreach (string reservationId in reservationIds)
                    {
                        if (reservations.TryGetValue(reservationId, out Reservation reservation))
                        {
                            if (reservation.status == ReservationStatus.Pending || 
                                reservation.status == ReservationStatus.Confirmed)
                            {
                                if (reservation.expiresAt > Time.time)
                                {
                                    result.Add(reservation);
                                }
                            }
                        }
                    }
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 获取所有者的所有预占位
        /// </summary>
        public List<Reservation> GetReservationsByOwner(string owner)
        {
            List<Reservation> result = new List<Reservation>();
            
            lock (reservationLock)
            {
                if (ownerToReservations.TryGetValue(owner, out List<string> reservationIds))
                {
                    foreach (string reservationId in reservationIds)
                    {
                        if (reservations.TryGetValue(reservationId, out Reservation reservation))
                        {
                            if (reservation.expiresAt > Time.time)
                            {
                                result.Add(reservation);
                            }
                        }
                    }
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 清理过期预占位
        /// </summary>
        private void CleanupExpiredReservations()
        {
            List<string> expiredReservations = new List<string>();
            
            lock (reservationLock)
            {
                foreach (var kvp in reservations)
                {
                    if (kvp.Value.expiresAt <= Time.time)
                    {
                        expiredReservations.Add(kvp.Key);
                    }
                }
                
                foreach (string reservationId in expiredReservations)
                {
                    var reservation = reservations[reservationId];
                    reservation.status = ReservationStatus.Expired;
                    
                    RemoveFromIndexes(reservationId, reservation);
                    
                    OnReservationExpired?.Invoke(reservation);
                }
                
                if (expiredReservations.Count > 0 && enablePersistence)
                {
                    SaveReservationsToDisk();
                }
            }
            
            if (enableDebugLog && expiredReservations.Count > 0)
            {
                Debug.Log($"ReservationSystem: 清理了 {expiredReservations.Count} 个过期预占位");
            }
        }
        
        /// <summary>
        /// 解决冲突
        /// </summary>
        private ConflictResolutionResult ResolveConflict(Vector2Int position, Reservation newReservation)
        {
            var existingReservations = GetReservationsAtPosition(position);
            
            if (existingReservations.Count == 0)
            {
                return ConflictResolutionResult.Success;
            }
            
            foreach (var existing in existingReservations)
            {
                OnReservationConflict?.Invoke(existing, newReservation);
                
                switch (conflictStrategy)
                {
                    case ConflictResolutionStrategy.Priority:
                        if (newReservation.priority > existing.priority)
                        {
                            if (allowOverriding)
                            {
                                CancelReservation(existing.id, existing.owner);
                                return ConflictResolutionResult.Success;
                            }
                        }
                        else if (newReservation.priority < existing.priority)
                        {
                            return ConflictResolutionResult.Rejected;
                        }
                        break;
                        
                    case ConflictResolutionStrategy.FirstComeFirstServed:
                        return ConflictResolutionResult.Rejected;
                        
                    case ConflictResolutionStrategy.OwnerPriority:
                        if (newReservation.owner == existing.owner)
                        {
                            return ConflictResolutionResult.Success;
                        }
                        return ConflictResolutionResult.Rejected;
                }
            }
            
            return ConflictResolutionResult.Rejected;
        }
        
        /// <summary>
        /// 从索引中移除预占位
        /// </summary>
        private void RemoveFromIndexes(string reservationId, Reservation reservation)
        {
            // 从位置索引中移除
            if (positionToReservations.TryGetValue(reservation.position, out List<string> positionList))
            {
                positionList.Remove(reservationId);
                if (positionList.Count == 0)
                {
                    positionToReservations.Remove(reservation.position);
                }
            }
            
            // 从所有者索引中移除
            if (ownerToReservations.TryGetValue(reservation.owner, out List<string> ownerList))
            {
                ownerList.Remove(reservationId);
                if (ownerList.Count == 0)
                {
                    ownerToReservations.Remove(reservation.owner);
                }
            }
            
            // 从主字典中移除
            reservations.Remove(reservationId);
        }
        
        /// <summary>
        /// 生成预占位ID
        /// </summary>
        private string GenerateReservationId()
        {
            return $"reservation_{System.Guid.NewGuid().ToString("N")}";
        }
        
        /// <summary>
        /// 保存预占位到磁盘
        /// </summary>
        private void SaveReservationsToDisk()
        {
            try
            {
                var snapshot = new ReservationSnapshot
                {
                    reservations = new List<ReservationData>()
                };
                
                lock (reservationLock)
                {
                    foreach (var kvp in reservations)
                    {
                        var reservation = kvp.Value;
                        snapshot.reservations.Add(new ReservationData
                        {
                            id = reservation.id,
                            positionX = reservation.position.x,
                            positionY = reservation.position.y,
                            owner = reservation.owner,
                            purpose = reservation.purpose,
                            priority = reservation.priority,
                            createdAt = reservation.createdAt,
                            expiresAt = reservation.expiresAt,
                            status = (int)reservation.status,
                            confirmedAt = reservation.confirmedAt,
                            cancelledAt = reservation.cancelledAt
                        });
                    }
                }
                
                string json = JsonUtility.ToJson(snapshot, true);
                string filePath = GetReservationsFilePath();
                
                // 确保目录存在
                string directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                
                File.WriteAllText(filePath, json);
            }
            catch (Exception e)
            {
                Debug.LogError($"ReservationSystem: 保存预占位失败: {e.Message}");
            }
        }

        /// <summary>
        /// 公开方法：立即清理过期预占位（供编辑器或外部调用）
        /// </summary>
        public void CleanupExpiredReservationsNow()
        {
            CleanupExpiredReservations();
        }

        /// <summary>
        /// 公开方法：保存到磁盘（供编辑器或外部调用）
        /// </summary>
        public void SaveToDisk()
        {
            SaveReservationsToDisk();
        }

        /// <summary>
        /// 公开方法：从磁盘加载（供编辑器或外部调用）
        /// </summary>
        public void LoadFromDisk()
        {
            LoadReservationsFromDisk();
        }

        /// <summary>
        /// 公开方法：获取所有预占位
        /// </summary>
        public List<Reservation> GetAllReservations(bool includeExpired = false)
        {
            var list = new List<Reservation>();
            lock (reservationLock)
            {
                foreach (var r in reservations.Values)
                {
                    if (includeExpired || r.expiresAt > Time.time)
                    {
                        list.Add(r);
                    }
                }
            }
            return list;
        }

        /// <summary>
        /// 公开方法：数据完整性校验，返回问题列表（空列表表示通过）
        /// </summary>
        public List<string> ValidateDataIntegrity()
        {
            var issues = new List<string>();
            lock (reservationLock)
            {
                // 校验主字典与位置索引一致性
                foreach (var kv in positionToReservations)
                {
                    foreach (var id in kv.Value)
                    {
                        if (!reservations.ContainsKey(id))
                        {
                            issues.Add($"位置索引包含不存在的ID: {id} at {kv.Key}");
                        }
                    }
                }

                // 校验主字典与所有者索引一致性
                foreach (var kv in ownerToReservations)
                {
                    foreach (var id in kv.Value)
                    {
                        if (!reservations.ContainsKey(id))
                        {
                            issues.Add($"所有者索引包含不存在的ID: {id} for owner {kv.Key}");
                        }
                    }
                }

                // 校验过期状态与时间
                foreach (var r in reservations.Values)
                {
                    if (r.expiresAt <= Time.time && r.status != ReservationStatus.Expired)
                    {
                        issues.Add($"预占位 {r.id} 已过期但状态为 {r.status}");
                    }
                }
            }
            return issues;
        }

        /// <summary>
        /// 公开方法：生成系统报告
        /// </summary>
        public string GenerateReport()
        {
            var stats = GetStats();
            return $"预占位系统报告\n" +
                   $"生成时间: {System.DateTime.Now}\n" +
                   $"总预占位数: {stats.totalReservations}\n" +
                   $"待确认: {stats.pendingReservations}\n" +
                   $"已确认: {stats.confirmedReservations}\n" +
                   $"已过期: {stats.expiredReservations}\n" +
                   $"已取消: {stats.cancelledReservations}";
        }

        /// <summary>
        /// 公开方法：立即清理过期预占位（供编辑器或外部调用）
        /// </summary>
        public void CleanupExpiredReservationsNow()
        {
            CleanupExpiredReservations();
        }

        /// <summary>
        /// 公开方法：保存到磁盘（供编辑器或外部调用）
        /// </summary>
        public void SaveToDisk()
        {
            SaveReservationsToDisk();
        }

        /// <summary>
        /// 公开方法：从磁盘加载（供编辑器或外部调用）
        /// </summary>
        public void LoadFromDisk()
        {
            LoadReservationsFromDisk();
        }

        /// <summary>
        /// 公开方法：获取所有预占位
        /// </summary>
        public List<Reservation> GetAllReservations(bool includeExpired = false)
        {
            var list = new List<Reservation>();
            lock (reservationLock)
            {
                foreach (var r in reservations.Values)
                {
                    if (includeExpired || r.expiresAt > Time.time)
                    {
                        list.Add(r);
                    }
                }
            }
            return list;
        }

        /// <summary>
        /// 公开方法：数据完整性校验，返回问题列表（空列表表示通过）
        /// </summary>
        public List<string> ValidateDataIntegrity()
        {
            var issues = new List<string>();
            lock (reservationLock)
            {
                // 校验主字典与位置索引一致性
                foreach (var kv in positionToReservations)
                {
                    foreach (var id in kv.Value)
                    {
                        if (!reservations.ContainsKey(id))
                        {
                            issues.Add($"位置索引包含不存在的ID: {id} at {kv.Key}");
                        }
                    }
                }

                // 校验主字典与所有者索引一致性
                foreach (var kv in ownerToReservations)
                {
                    foreach (var id in kv.Value)
                    {
                        if (!reservations.ContainsKey(id))
                        {
                            issues.Add($"所有者索引包含不存在的ID: {id} for owner {kv.Key}");
                        }
                    }
                }

                // 校验过期状态与时间
                foreach (var r in reservations.Values)
                {
                    if (r.expiresAt <= Time.time && r.status != ReservationStatus.Expired)
                    {
                        issues.Add($"预占位 {r.id} 已过期但状态为 {r.status}");
                    }
                }
            }
            return issues;
        }

        /// <summary>
        /// 公开方法：生成系统报告
        /// </summary>
        public string GenerateReport()
        {
            var stats = GetStats();
            return $"预占位系统报告\n" +
                   $"生成时间: {System.DateTime.Now}\n" +
                   $"总预占位数: {stats.totalReservations}\n" +
                   $"待确认: {stats.pendingReservations}\n" +
                   $"已确认: {stats.confirmedReservations}\n" +
                   $"已过期: {stats.expiredReservations}\n" +
                   $"已取消: {stats.cancelledReservations}";
        }
        
        /// <summary>
        /// 从磁盘加载预占位
        /// </summary>
        private void LoadReservationsFromDisk()
        {
            try
            {
                string filePath = GetReservationsFilePath();
                if (!File.Exists(filePath))
                {
                    return;
                }
                
                string json = File.ReadAllText(filePath);
                var snapshot = JsonUtility.FromJson<ReservationSnapshot>(json);
                
                if (snapshot?.reservations == null)
                {
                    return;
                }
                
                lock (reservationLock)
                {
                    reservations.Clear();
                    positionToReservations.Clear();
                    ownerToReservations.Clear();
                    
                    foreach (var data in snapshot.reservations)
                    {
                        // 跳过过期的预占位
                        if (data.expiresAt <= Time.time)
                        {
                            continue;
                        }
                        
                        var reservation = new Reservation
                        {
                            id = data.id,
                            position = new Vector2Int(data.positionX, data.positionY),
                            owner = data.owner,
                            purpose = data.purpose,
                            priority = data.priority,
                            createdAt = data.createdAt,
                            expiresAt = data.expiresAt,
                            status = (ReservationStatus)data.status,
                            confirmedAt = data.confirmedAt,
                            cancelledAt = data.cancelledAt
                        };
                        
                        reservations[reservation.id] = reservation;
                        
                        // 重建索引
                        if (!positionToReservations.ContainsKey(reservation.position))
                        {
                            positionToReservations[reservation.position] = new List<string>();
                        }
                        positionToReservations[reservation.position].Add(reservation.id);
                        
                        if (!ownerToReservations.ContainsKey(reservation.owner))
                        {
                            ownerToReservations[reservation.owner] = new List<string>();
                        }
                        ownerToReservations[reservation.owner].Add(reservation.id);
                    }
                }
                
                if (enableDebugLog)
                {
                    Debug.Log($"ReservationSystem: 从磁盘加载了 {snapshot.reservations.Count} 个预占位");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"ReservationSystem: 加载预占位失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 获取预占位文件路径
        /// </summary>
        private string GetReservationsFilePath()
        {
            return Path.Combine(Application.persistentDataPath, "reservations.json");
        }
        
        /// <summary>
        /// 清除所有预占位
        /// </summary>
        public void ClearAllReservations()
        {
            lock (reservationLock)
            {
                reservations.Clear();
                positionToReservations.Clear();
                ownerToReservations.Clear();
                
                if (enablePersistence)
                {
                    SaveReservationsToDisk();
                }
            }
            
            if (enableDebugLog)
            {
                Debug.Log("ReservationSystem: 清除所有预占位");
            }
        }
        
        /// <summary>
        /// 获取系统统计信息
        /// </summary>
        public ReservationStats GetStats()
        {
            lock (reservationLock)
            {
                var stats = new ReservationStats
                {
                    totalReservations = reservations.Count,
                    pendingReservations = 0,
                    confirmedReservations = 0,
                    expiredReservations = 0,
                    cancelledReservations = 0
                };
                
                foreach (var reservation in reservations.Values)
                {
                    switch (reservation.status)
                    {
                        case ReservationStatus.Pending:
                            stats.pendingReservations++;
                            break;
                        case ReservationStatus.Confirmed:
                            stats.confirmedReservations++;
                            break;
                        case ReservationStatus.Expired:
                            stats.expiredReservations++;
                            break;
                        case ReservationStatus.Cancelled:
                            stats.cancelledReservations++;
                            break;
                    }
                }
                
                return stats;
            }
        }
        
        private void OnDrawGizmos()
        {
            if (!showReservationGizmos) return;
            
            lock (reservationLock)
            {
                foreach (var reservation in reservations.Values)
                {
                    if (reservation.status == ReservationStatus.Pending || 
                        reservation.status == ReservationStatus.Confirmed)
                    {
                        if (reservation.expiresAt > Time.time)
                        {
                            Gizmos.color = reservationColor;
                            Gizmos.DrawWireCube(
                                new Vector3(reservation.position.x, 0, reservation.position.y),
                                Vector3.one * 0.8f
                            );
                        }
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 预占位数据结构
    /// </summary>
    [System.Serializable]
    public class Reservation
    {
        public string id;
        public Vector2Int position;
        public string owner;
        public string purpose;
        public int priority;
        public float createdAt;
        public float expiresAt;
        public ReservationStatus status;
        public float confirmedAt;
        public float cancelledAt;
    }
    
    /// <summary>
    /// 预占位状态
    /// </summary>
    public enum ReservationStatus
    {
        Pending,    // 待确认
        Confirmed,  // 已确认
        Expired,    // 已过期
        Cancelled   // 已取消
    }
    
    /// <summary>
    /// 冲突解决策略
    /// </summary>
    public enum ConflictResolutionStrategy
    {
        Priority,              // 优先级
        FirstComeFirstServed,  // 先到先得
        OwnerPriority          // 所有者优先
    }
    
    /// <summary>
    /// 冲突解决结果
    /// </summary>
    public enum ConflictResolutionResult
    {
        Success,   // 成功
        Rejected   // 拒绝
    }
    
    /// <summary>
    /// 预占位统计信息
    /// </summary>
    [System.Serializable]
    public class ReservationStats
    {
        public int totalReservations;
        public int pendingReservations;
        public int confirmedReservations;
        public int expiredReservations;
        public int cancelledReservations;
    }
    
    /// <summary>
    /// 预占位数据序列化结构
    /// </summary>
    [System.Serializable]
    public class ReservationData
    {
        public string id;
        public int positionX;
        public int positionY;
        public string owner;
        public string purpose;
        public int priority;
        public float createdAt;
        public float expiresAt;
        public int status;
        public float confirmedAt;
        public float cancelledAt;
    }
    
    /// <summary>
    /// 预占位快照
    /// </summary>
    [System.Serializable]
    public class ReservationSnapshot
    {
        public List<ReservationData> reservations;
    }
}

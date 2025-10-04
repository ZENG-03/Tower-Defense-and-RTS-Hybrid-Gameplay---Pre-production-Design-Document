using UnityEngine;
using System.Collections.Generic;

namespace TD_RTS.Core
{
    public class Building : GameEntity
    {
        public enum BuildingType
        {
            Generic,
            ResourcePoint,
            Outpost,
            TechPointNode,
            Headquarters,
            Barracks,
            Factory,
            Airfield,
            CannonTower,
            AAGun
        }

        [Header("建筑")]
        public BuildingType buildingType = BuildingType.Generic;
        [Header("防御")]
        public float defenseMultiplier = 1.0f; // 当敌方攻击此建筑时的效果倍数（防御系数）
        
        [Header("建筑交互")]
        public BuildingInteractionSystem.BuildingHealthState healthState;
        public BuildingInteractionSystem.BuildingInteractionState interactionState;
        
        [Header("占领状态")]
        // 多单位协同占领
        public List<Unit> capturingUnits = new List<Unit>();
        public float captureProgress = 0f;
        public float captureTime = 10f;
        public float savedCaptureProgress = 0f; // 中断后保存的进度
        [Header("占领行为")]
        public float savedProgressDecayPerSecond = 0.1f; // 若长时间无人占领，保存进度会缓慢衰减

        // world-space progress visuals（简单实现：可替换为 prefab）
        [Header("世界空间进度显示")]
        public bool enableWorldProgress = true;
        public Transform captureBarRoot;
        private GameObject captureBarFill;
        private GameObject destroyBarFill;

        [Header("摧毁状态")]
        public bool isBeingDestroyed = false; // 新增：是否处于摧毁倒计时
        public float destroyProgress = 0f; // 0..1
        public float destroyTime = 2f; // 默认摧毁确认时间

        [Header("修复系统")]
        public bool needsRepair = false;
        public Unit repairingEngineer;
        public float repairCostPerHP = 0.5f;

        public override void Start()
        {
            base.Start();
            // 注册：若存在 BuildingManagerBehaviour 则使用其接口，否则使用静态注册表
            if (BuildingManagerBehaviour.Instance != null)
                BuildingManagerBehaviour.Instance.Register(this);
            else
                BuildingManager.RegisterBuilding(this);

            // 初始化占领时间
            captureTime = BuildingInteractionSystem.Instance != null ? BuildingInteractionSystem.Instance.captureTimeConfig[buildingType] : captureTime;

            // 创建简单世界空间进度条
            if (enableWorldProgress && captureBarRoot == null)
            {
                var root = new GameObject("WorldProgressRoot");
                root.transform.SetParent(transform, false);
                root.transform.localPosition = Vector3.up * 2.2f;
                captureBarRoot = root.transform;

                // 背景
                var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bg.name = "CaptureBar_BG";
                bg.transform.SetParent(captureBarRoot, false);
                bg.transform.localScale = new Vector3(1.2f, 0.06f, 0.06f);
                bg.transform.localPosition = Vector3.zero;
                var bgCol = bg.GetComponent<Collider>(); if (bgCol != null) Destroy(bgCol);

                // 填充
                captureBarFill = GameObject.CreatePrimitive(PrimitiveType.Cube);
                captureBarFill.name = "CaptureBar_Fill";
                captureBarFill.transform.SetParent(captureBarRoot, false);
                captureBarFill.transform.localScale = new Vector3(0f, 0.05f, 0.05f);
                captureBarFill.transform.localPosition = new Vector3(-0.6f, 0f, 0f);
                var fillR = captureBarFill.GetComponent<Renderer>(); if (fillR != null) fillR.material.color = Color.yellow;
                var fillCol = captureBarFill.GetComponent<Collider>(); if (fillCol != null) Destroy(fillCol);

                // Destroy bar (hidden by default)
                destroyBarFill = GameObject.CreatePrimitive(PrimitiveType.Cube);
                destroyBarFill.name = "DestroyBar_Fill";
                destroyBarFill.transform.SetParent(captureBarRoot, false);
                destroyBarFill.transform.localScale = new Vector3(0f, 0.05f, 0.05f);
                destroyBarFill.transform.localPosition = new Vector3(-0.6f, -0.12f, 0f);
                var dR = destroyBarFill.GetComponent<Renderer>(); if (dR != null) dR.material.color = Color.red;
                var dCol = destroyBarFill.GetComponent<Collider>(); if (dCol != null) Destroy(dCol);
                destroyBarFill.SetActive(false);
            }
        }

        public override void OnDestroy()
        {
            // 注销注册
            if (BuildingManagerBehaviour.Instance != null)
                BuildingManagerBehaviour.Instance.Unregister(this);
            else
                BuildingManager.UnregisterBuilding(this);

            base.OnDestroy();
        }

        private void Update()
        {
            UpdateHealthState();
            UpdateInteractionState();
            ProcessCapture();
            ProcessRepair();
            ProcessSaveDecay();
            UpdateWorldBars();
        }

        void UpdateWorldBars()
        {
            if (captureBarFill != null)
            {
                float val = (captureTime > 0f) ? Mathf.Clamp01(captureProgress / captureTime) : 0f;
                captureBarFill.transform.localScale = new Vector3(1.2f * val, 0.05f, 0.05f);
                captureBarFill.transform.localPosition = new Vector3(-0.6f + (0.6f * val), 0f, 0f);
                captureBarFill.SetActive(capturingUnits.Count > 0);
            }
            if (destroyBarFill != null)
            {
                destroyBarFill.transform.localScale = new Vector3(1.2f * destroyProgress, 0.05f, 0.05f);
                destroyBarFill.transform.localPosition = new Vector3(-0.6f + (0.6f * destroyProgress), -0.12f, 0f);
                destroyBarFill.SetActive(isBeingDestroyed);
            }
        }

        void ProcessSaveDecay()
        {
            // 当没有占领者且有保存的进度，缓慢衰减
            if (capturingUnits.Count == 0 && savedCaptureProgress > 0f)
            {
                savedCaptureProgress = Mathf.Max(0f, savedCaptureProgress - savedProgressDecayPerSecond * Time.deltaTime);
            }
        }
        
        void UpdateHealthState()
        {
            healthState = BuildingInteractionSystem.Instance.GetHealthState(currentHealth, maxHealth);
        }

        void UpdateInteractionState()
        {
            interactionState = BuildingInteractionSystem.Instance.GetInteractionState(this);
        }

        public bool CanBeInteracted()
        {
            return interactionState == BuildingInteractionSystem.BuildingInteractionState.CanCapture ||
                   interactionState == BuildingInteractionSystem.BuildingInteractionState.CanDestroy;
        }

        public void StartCapture(Unit unit)
        {
            if (unit == null) return;
            if (!CanStartCapture(unit)) return;

            if (!capturingUnits.Contains(unit)) capturingUnits.Add(unit);
            // restore captureTime from config if available
            captureTime = BuildingInteractionSystem.Instance != null ? BuildingInteractionSystem.Instance.captureTimeConfig[buildingType] : captureTime;
            // 如果之前有保存进度，恢复
            captureProgress = Mathf.Max(captureProgress, savedCaptureProgress);

            Debug.Log($"单位 {unit.entityId ?? unit.name} 开始/加入占领 建筑 {buildingType}");
        }

        public void InterruptCapture(Unit unit)
        {
            if (unit == null) return;
            if (!capturingUnits.Contains(unit)) return;

            capturingUnits.Remove(unit);

            Debug.Log($"单位 {unit.entityId ?? unit.name} 中断占领 建筑 {buildingType}");

            if (capturingUnits.Count == 0)
            {
                // 无占领者，保存部分进度
                savedCaptureProgress = captureProgress * 0.5f;
                Debug.Log($"占领被完全中断，保存进度: {savedCaptureProgress:F2}");
            }
        }

        void ProcessCapture()
        {
            if (capturingUnits.Count == 0) return;

            // 为每个正在占领的单位检查是否仍有效（活着且靠近）
            float totalSpeed = 0f;
            for (int i = capturingUnits.Count - 1; i >= 0; i--)
            {
                var u = capturingUnits[i];
                if (u == null || u.currentHealth <= 0 || Vector3.Distance(transform.position, u.transform.position) > 1.5f)
                {
                    capturingUnits.RemoveAt(i);
                    continue;
                }
                totalSpeed += Mathf.Max(0f, u.captureSpeed);
            }

            if (totalSpeed <= 0f)
            {
                // 没有人有效占领
                return;
            }

            // 占领进度 = 时间贡献 * 总速度；captureTime 定义总需要的“标准时间”
            captureProgress += Time.deltaTime * totalSpeed;

            if (captureProgress >= captureTime)
            {
                CompleteCapture();
            }
        }

        void CompleteCapture()
        {
            // 根据第一个占领单位的归属来决定新的所有者（也可以采用多数投票）
            var newOwner = capturingUnits.Count > 0 ? capturingUnits[0].owner : GameEntity.Owner.Neutral;
            owner = newOwner;

            // 清理占领状态
            capturingUnits.Clear();
            captureProgress = 0f;
            savedCaptureProgress = 0f;

            // 标记需要修复
            needsRepair = currentHealth < maxHealth;

            Debug.Log($"建筑 {buildingType} 被 {newOwner} 占领");

            EventBus.Publish(new BuildingCaptured { Building = this, NewOwner = newOwner });
        }

        public void StartDestroy(bool isPlayerDestroy = false)
        {
            if (isPlayerDestroy && owner == GameEntity.Owner.Player)
            {
                // 己方建筑立即摧毁
                DestroyOwnBuilding();
            }
            else
            {
                // 敌方建筑需要确认时间
                if (!isBeingDestroyed)
                {
                    StartCoroutine(DestroyEnemyBuilding());
                }
            }
        }
        
        void DestroyOwnBuilding()
        {
            // 计算回收金币
            int recycleAmount = BuildingInteractionSystem.Instance.CalculateRecycleReward(this);
            
            // 给予金币
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.AddPlayerGold(recycleAmount);
            }
            
            Debug.Log($"回收建筑获得金币: {recycleAmount}");
            
            // 摧毁建筑
            DestroyBuilding();
        }
        
        System.Collections.IEnumerator DestroyEnemyBuilding()
        {
            // 允许外部覆盖 destroyTime
            float localDestroyTime = destroyTime;
            float timer = 0f;
            isBeingDestroyed = true;
            destroyProgress = 0f;

            while (timer < localDestroyTime)
            {
                timer += Time.deltaTime;
                destroyProgress = Mathf.Clamp01(timer / localDestroyTime);
                yield return null;
            }

            // 计算摧毁奖励
            int destroyReward = BuildingInteractionSystem.Instance.CalculateDestroyReward(this);
            
            // 给予金币
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.AddPlayerGold(destroyReward);
            }
            
            Debug.Log($"摧毁建筑获得金币: {destroyReward}");
            
            // 摧毁建筑
            DestroyBuilding();
        }
        
        void DestroyBuilding()
        {
            // 触发摧毁事件
            EventBus.Publish(new BuildingDestroyed { Building = this });

            // 清理状态
            isBeingDestroyed = false;
            destroyProgress = 0f;

            // 销毁GameObject
            Destroy(gameObject);
        }
        
        bool CanStartCapture(Unit unit)
        {
            return interactionState == BuildingInteractionSystem.BuildingInteractionState.CanCapture &&
                   capturingUnits.Count == 0 &&
                   unit.CanCaptureBuildings() &&
                   Vector3.Distance(transform.position, unit.transform.position) <= 1.5f;
        }
        
        void ProcessRepair()
        {
            if (repairingEngineer == null) return;
            
            // 检查工程师是否还活着且在范围内
            if (repairingEngineer.currentHealth <= 0 || 
                Vector3.Distance(transform.position, repairingEngineer.transform.position) > 1.5f)
            {
                StopRepair();
                return;
            }
            
            // 计算修复量和成本
            float repairAmount = 20f * Time.deltaTime; // 每秒修复20血量
            float repairCost = repairAmount * repairCostPerHP;
            
            // 检查资源
            if (ResourceManager.Instance != null && !ResourceManager.Instance.CanAffordGold((int)repairCost))
            {
                StopRepair();
                Debug.Log("资源不足，无法继续修理");
                return;
            }
            
            // 扣除资源
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.SpendGold((int)repairCost);
            }
            
            // 修复建筑
            currentHealth = Mathf.Min(maxHealth, currentHealth + (int)repairAmount);
            
            // 更新建筑状态
            if (currentHealth >= maxHealth)
            {
                needsRepair = false;
                StopRepair();
                Debug.Log("建筑修理完成");
            }
        }
        
        public void StartRepair(Unit engineer)
        {
            if (CanStartRepair(engineer))
            {
                repairingEngineer = engineer;
                Debug.Log($"开始修理建筑 {buildingType}");
            }
        }
        
        public void StopRepair()
        {
            if (repairingEngineer != null)
            {
                repairingEngineer = null;
                Debug.Log("停止修理建筑");
            }
        }
        
        bool CanStartRepair(Unit engineer)
        {
            return engineer != null &&
                   engineer.owner == owner &&
                   currentHealth < maxHealth &&
                   repairingEngineer == null &&
                   Vector3.Distance(transform.position, engineer.transform.position) <= 1.5f;
        }
    }
}

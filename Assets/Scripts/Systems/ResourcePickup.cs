using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 资源拾取物
    /// 玩家可以拾取的资源包
    /// </summary>
    public class ResourcePickup : MonoBehaviour
    {
        [SerializeField] private int goldAmount = 0;
        [SerializeField] private int techAmount = 0;
        [SerializeField] private float pickupRange = 2f;
        [SerializeField] private float autoPickupTime = 10f; // 自动拾取时间

        private float spawnTime;
        private bool isPickedUp = false;

        // 视觉效果
        private ParticleSystem particleSystem;
        private Light pickupLight;

        private void Awake()
        {
            spawnTime = Time.time;

            // 添加视觉效果
            CreateVisualEffects();
        }

        private void Update()
        {
            if (isPickedUp) return;

            // 检查自动拾取时间
            if (Time.time - spawnTime >= autoPickupTime)
            {
                AutoPickup();
                return;
            }

            // 检查玩家距离
            CheckPlayerDistance();
        }

        /// <summary>
        /// 初始化资源拾取物
        /// </summary>
        public void Initialize(int gold, int tech)
        {
            goldAmount = gold;
            techAmount = tech;

            // 更新显示文本（如果有的话）
            UpdateDisplayText();
        }

        /// <summary>
        /// 检查玩家距离
        /// </summary>
        private void CheckPlayerDistance()
        {
            // 这里需要获取玩家位置
            // 暂时使用简单的方式
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance <= pickupRange)
                {
                    Pickup();
                }
            }
        }

        /// <summary>
        /// 拾取资源
        /// </summary>
        public void Pickup()
        {
            if (isPickedUp) return;

            isPickedUp = true;

            // 给予玩家资源
            if (ResourceManager.Instance != null)
            {
                if (goldAmount > 0)
                {
                    ResourceManager.Instance.AddPlayerGold(goldAmount);
                }
                if (techAmount > 0)
                {
                    ResourceManager.Instance.AddPlayerTechPoints(techAmount);
                }
            }

            // 播放拾取音效
            PlayPickupSound();

            // 显示拾取提示
            ShowPickupNotification();

            // 销毁对象
            Destroy(gameObject);
        }

        /// <summary>
        /// 自动拾取
        /// </summary>
        private void AutoPickup()
        {
            // 自动拾取所有资源
            Pickup();
        }

        /// <summary>
        /// 创建视觉效果
        /// </summary>
        private void CreateVisualEffects()
        {
            // 添加粒子系统
            particleSystem = gameObject.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.startColor = Color.yellow;
            main.startSize = 0.5f;
            main.startSpeed = 2f;
            main.maxParticles = 20;

            var emission = particleSystem.emission;
            emission.rateOverTime = 10f;

            var shape = particleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;

            // 添加光源
            pickupLight = gameObject.AddComponent<Light>();
            pickupLight.color = Color.yellow;
            pickupLight.intensity = 1f;
            pickupLight.range = 3f;
            pickupLight.type = LightType.Point;
        }

        /// <summary>
        /// 更新显示文本
        /// </summary>
        private void UpdateDisplayText()
        {
            // 这里可以添加TextMeshPro组件来显示资源数量
            // 暂时使用简单的文本
            string displayText = "";
            if (goldAmount > 0) displayText += $"金币: {goldAmount}";
            if (techAmount > 0) displayText += $" 科技: {techAmount}";

            // 创建文本对象
            GameObject textObj = new GameObject("PickupText");
            textObj.transform.SetParent(transform);
            textObj.transform.localPosition = Vector3.up * 1.5f;

            var textMesh = textObj.AddComponent<TextMesh>();
            textMesh.text = displayText;
            textMesh.fontSize = 24;
            textMesh.color = Color.yellow;
            textMesh.anchor = TextAnchor.MiddleCenter;
        }

        /// <summary>
        /// 播放拾取音效
        /// </summary>
        private void PlayPickupSound()
        {
            // 这里可以播放拾取音效
            // AudioManager.Instance.PlaySound("Pickup");
        }

        /// <summary>
        /// 显示拾取通知
        /// </summary>
        private void ShowPickupNotification()
        {
            string message = "";
            if (goldAmount > 0) message += $"{goldAmount} 金币";
            if (techAmount > 0) message += $"{techAmount} 科技点";

            if (!string.IsNullOrEmpty(message))
            {
                // 显示UI通知
                // UIManager.Instance.ShowNotification($"获得 {message}");
                Debug.Log($"WeatherSystem: 拾取资源 - {message}");
            }
        }

        /// <summary>
        /// 获取资源信息
        /// </summary>
        public (int gold, int tech) GetResourceInfo()
        {
            return (goldAmount, techAmount);
        }

        /// <summary>
        /// 设置拾取范围
        /// </summary>
        public void SetPickupRange(float range)
        {
            pickupRange = range;
        }

        /// <summary>
        /// 设置自动拾取时间
        /// </summary>
        public void SetAutoPickupTime(float time)
        {
            autoPickupTime = time;
        }
    }
}
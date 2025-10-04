using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 旋转器组件
    /// 让对象持续旋转，用于视觉效果
    /// </summary>
    public class Rotator : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 90f; // 每秒旋转角度
        [SerializeField] private Vector3 rotationAxis = Vector3.up; // 旋转轴
        [SerializeField] private bool randomizeAxis = false; // 随机旋转轴
        [SerializeField] private float speedVariation = 0.2f; // 速度变化范围

        private float actualSpeed;
        private Vector3 actualAxis;

        private void Awake()
        {
            // 初始化实际速度和轴
            actualSpeed = rotationSpeed * (1f + Random.Range(-speedVariation, speedVariation));

            if (randomizeAxis)
            {
                actualAxis = Random.onUnitSphere;
            }
            else
            {
                actualAxis = rotationAxis.normalized;
            }
        }

        private void Update()
        {
            // 应用旋转
            transform.Rotate(actualAxis, actualSpeed * Time.deltaTime);
        }

        /// <summary>
        /// 设置旋转速度
        /// </summary>
        public void SetRotationSpeed(float speed)
        {
            rotationSpeed = speed;
            actualSpeed = rotationSpeed * (1f + Random.Range(-speedVariation, speedVariation));
        }

        /// <summary>
        /// 设置旋转轴
        /// </summary>
        public void SetRotationAxis(Vector3 axis)
        {
            rotationAxis = axis;
            actualAxis = randomizeAxis ? Random.onUnitSphere : axis.normalized;
        }

        /// <summary>
        /// 启用随机轴
        /// </summary>
        public void SetRandomAxis(bool random)
        {
            randomizeAxis = random;
            actualAxis = randomizeAxis ? Random.onUnitSphere : rotationAxis.normalized;
        }

        /// <summary>
        /// 设置速度变化范围
        /// </summary>
        public void SetSpeedVariation(float variation)
        {
            speedVariation = variation;
            actualSpeed = rotationSpeed * (1f + Random.Range(-speedVariation, speedVariation));
        }

        /// <summary>
        /// 获取当前旋转速度
        /// </summary>
        public float GetRotationSpeed()
        {
            return actualSpeed;
        }

        /// <summary>
        /// 获取当前旋转轴
        /// </summary>
        public Vector3 GetRotationAxis()
        {
            return actualAxis;
        }
    }
}
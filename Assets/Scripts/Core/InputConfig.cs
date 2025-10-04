 using UnityEngine;

namespace TD_RTS.Core
{
    /// <summary>
    /// 输入配置ScriptableObject
    /// 用于配置各种输入设置和键位绑定
    /// </summary>
    [CreateAssetMenu(fileName = "InputConfig", menuName = "TD_RTS/Input Config")]
    public class InputConfig : ScriptableObject
    {
        [Header("鼠标设置")]
        public float mouseSensitivity = 1.0f;
        public bool invertMouseY = false;
        public float mouseDeadZone = 0.1f;
        
        [Header("触摸设置")]
        public float touchSensitivity = 1.0f;
        public float touchDeadZone = 10.0f;
        public bool enableTouchGestures = true;
        
        [Header("键盘绑定")]
        public KeyCode selectAllKey = KeyCode.A;
        public KeyCode deselectKey = KeyCode.Escape;
        public KeyCode pauseKey = KeyCode.Space;
        public KeyCode speedUpKey = KeyCode.Plus;
        public KeyCode speedDownKey = KeyCode.Minus;
        
        [Header("快捷键")]
        public KeyCode buildMenuKey = KeyCode.B;
        public KeyCode unitMenuKey = KeyCode.U;
        public KeyCode researchMenuKey = KeyCode.R;
        public KeyCode minimapKey = KeyCode.M;
        
        [Header("选择设置")]
        public bool enableMultiSelect = true;
        public bool enableDragSelect = true;
        public float selectionBoxMinSize = 10.0f;
        
        [Header("相机控制")]
        public bool enableCameraPan = true;
        public bool enableCameraZoom = true;
        public float cameraPanSpeed = 5.0f;
        public float cameraZoomSpeed = 2.0f;
        public float cameraZoomMin = 2.0f;
        public float cameraZoomMax = 20.0f;
        
        [Header("UI设置")]
        public bool enableTooltips = true;
        public float tooltipDelay = 0.5f;
        public bool enableRightClickMenus = true;
        
        [Header("音频反馈")]
        public bool enableClickSounds = true;
        public bool enableHoverSounds = true;
        public float uiSoundVolume = 0.7f;
        
        /// <summary>
        /// 初始化默认配置
        /// </summary>
        public void InitializeDefault()
        {
            mouseSensitivity = 1.0f;
            invertMouseY = false;
            mouseDeadZone = 0.1f;
            
            touchSensitivity = 1.0f;
            touchDeadZone = 10.0f;
            enableTouchGestures = true;
            
            selectAllKey = KeyCode.A;
            deselectKey = KeyCode.Escape;
            pauseKey = KeyCode.Space;
            speedUpKey = KeyCode.Plus;
            speedDownKey = KeyCode.Minus;
            
            buildMenuKey = KeyCode.B;
            unitMenuKey = KeyCode.U;
            researchMenuKey = KeyCode.R;
            minimapKey = KeyCode.M;
            
            enableMultiSelect = true;
            enableDragSelect = true;
            selectionBoxMinSize = 10.0f;
            
            enableCameraPan = true;
            enableCameraZoom = true;
            cameraPanSpeed = 5.0f;
            cameraZoomSpeed = 2.0f;
            cameraZoomMin = 2.0f;
            cameraZoomMax = 20.0f;
            
            enableTooltips = true;
            tooltipDelay = 0.5f;
            enableRightClickMenus = true;
            
            enableClickSounds = true;
            enableHoverSounds = true;
            uiSoundVolume = 0.7f;
            
            Debug.Log("InputConfig: 已初始化默认配置");
        }
        
        /// <summary>
        /// 验证配置的有效性
        /// </summary>
        public bool ValidateConfig()
        {
            bool isValid = true;
            
            if (mouseSensitivity <= 0)
            {
                Debug.LogWarning("InputConfig: mouseSensitivity 必须大于 0");
                isValid = false;
            }
            
            if (touchSensitivity <= 0)
            {
                Debug.LogWarning("InputConfig: touchSensitivity 必须大于 0");
                isValid = false;
            }
            
            if (cameraZoomMin >= cameraZoomMax)
            {
                Debug.LogWarning("InputConfig: cameraZoomMin 必须小于 cameraZoomMax");
                isValid = false;
            }
            
            if (tooltipDelay < 0)
            {
                Debug.LogWarning("InputConfig: tooltipDelay 不能为负数");
                isValid = false;
            }
            
            if (uiSoundVolume < 0 || uiSoundVolume > 1)
            {
                Debug.LogWarning("InputConfig: uiSoundVolume 必须在 0-1 之间");
                isValid = false;
            }
            
            return isValid;
        }
        
        /// <summary>
        /// 重置为默认值
        /// </summary>
        public void ResetToDefault()
        {
            InitializeDefault();
            Debug.Log("InputConfig: 已重置为默认配置");
        }
        
        /// <summary>
        /// 保存配置到文件
        /// </summary>
        public void SaveConfig()
        {
            #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log("InputConfig: 配置已保存");
            #endif
        }
    }
}

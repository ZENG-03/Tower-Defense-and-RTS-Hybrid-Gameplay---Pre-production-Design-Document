using UnityEngine;
using System;

namespace TD_RTS.Core
{
    /// <summary>
    /// TD_RTS游戏管理器
    /// 负责游戏状态管理和系统协调
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum GameState
        {
            Menu,
            Playing,
            Paused,
            GameOver
        }

        public enum GameResult
        {
            PlayerVictory,
            AIVictory,
            DominationVictory,
            ResourceVictory,
            TimeDefeat
        }

        [Header("游戏配置")]
        public float gameTime = 0f;
        public float maxGameTime = 300f; // 5分钟
        
        [Header("游戏状态")]
        public GameState currentState = GameState.Menu;
        
        // 事件
        public System.Action<GameState> OnStateChanged;
        public System.Action<GameResult> OnGameEnd;
        
        // 单例
        public static GameManager Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            ChangeState(GameState.Playing);
        }
        
        private void Update()
        {
            if (currentState == GameState.Playing)
            {
                gameTime += Time.deltaTime;

                // 每帧推进资源与 AI（若存在对应单例）
                if (TD_RTS.Core.ResourceManager.Instance != null)
                {
                    TD_RTS.Core.ResourceManager.Instance.UpdateResources();
                }
                if (TD_RTS.Core.AIManager.Instance != null)
                {
                    TD_RTS.Core.AIManager.Instance.UpdateAI();
                }
                // 每帧推进单位与建筑系统（若存在）
                if (TD_RTS.Core.UnitManager.Instance != null)
                {
                    TD_RTS.Core.UnitManager.Instance.UpdateUnits();
                }
                if (TD_RTS.Core.BuildingManagerBehaviour.Instance != null)
                {
                    TD_RTS.Core.BuildingManagerBehaviour.Instance.UpdateBuildings();
                }

                // 检查游戏结束条件
                CheckGameEndConditions();
            }
        }
        
        public void ChangeState(GameState newState)
        {
            if (currentState == newState) return;
            
            GameState previousState = currentState;
            currentState = newState;
            
            OnStateChanged?.Invoke(newState);
            Debug.Log($"GameManager: 状态改变 {previousState} -> {newState}");
        }
        
        public GameState GetCurrentState()
        {
            return currentState;
        }
        
        public float GetGameTime()
        {
            return gameTime;
        }
        
        private void CheckGameEndConditions()
        {
            // 时间结束
            if (gameTime >= maxGameTime)
            {
                EndGame(GameResult.TimeDefeat);
                return;
            }
            
            // 这里可以添加其他胜利条件检查
            // 例如：玩家基地被摧毁、AI基地被摧毁等
        }
        
        public void EndGame(GameResult result)
        {
            ChangeState(GameState.GameOver);
            OnGameEnd?.Invoke(result);
            Debug.Log($"GameManager: 游戏结束 - {result}");
        }
        
        public void PauseGame()
        {
            if (currentState == GameState.Playing)
            {
                ChangeState(GameState.Paused);
                Time.timeScale = 0f;
            }
        }
        
        public void ResumeGame()
        {
            if (currentState == GameState.Paused)
            {
                ChangeState(GameState.Playing);
                Time.timeScale = 1f;
            }
        }
        
        public void RestartGame()
        {
            gameTime = 0f;
            ChangeState(GameState.Playing);
            Time.timeScale = 1f;
        }
    }
}

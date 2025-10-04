using UnityEngine;
using System.Text;

namespace TD_RTS.Core
{
    /// <summary>
    /// 简易 AI 调试 HUD：在屏幕左上角绘制 AI 行为与攻击波状态、路径统计。
    /// 将本脚本挂到任意场景物体（或新建空物体）即可；可通过 toggleKey 开关显示。
    /// </summary>
    public class AIDebugHUD : MonoBehaviour
    {
        public KeyCode toggleKey = KeyCode.F9;
        public bool visible = true;
        public Color panelColor = new Color(0,0,0,0.55f);
        public Color textColor = Color.green;
        public int fontSize = 14;
        public Vector2 startPos = new Vector2(10, 10);
        public Vector2 panelPadding = new Vector2(8, 6);
        public float lineHeight = 18f;

        private GUIStyle _style;
        private Rect _panelRect;
        private float _lastBuildTime;
        private string _cachedText;
        public float refreshInterval = 0.25f; // 文本刷新节流

        void Awake()
        {
            _style = new GUIStyle(GUI.skin.label);
            _style.richText = true;
            _style.fontSize = fontSize;
            _style.alignment = TextAnchor.UpperLeft;
        }

        void Update()
        {
            if (Input.GetKeyDown(toggleKey)) visible = !visible;
        }

        void OnGUI()
        {
            if (!visible) return;
            var ai = AIBehaviorController.Instance;
            if (ai == null)
            {
                DrawPanel("AI 未初始化");
                return;
            }
            if (Time.time - _lastBuildTime > refreshInterval)
            {
                _cachedText = BuildText(ai);
                _lastBuildTime = Time.time;
            }
            DrawPanel(_cachedText);
        }

        string BuildText(AIBehaviorController ai)
        {
            var sb = new StringBuilder(512);
            sb.AppendLine("<b><size=16>AI 调试 HUD</size></b>");
            sb.AppendLine($"状态: {ai.CurrentAIState}  攻击波: {(ai.IsAttackWaveActive ? (ai.IsRetreating?"撤退中":"进行中") : (ai.IsRecovering?"恢复集结":"空闲"))}");
            sb.AppendLine($"攻击单位: {ai.CurrentAttackUnitCount}/{ai.InitialAttackUnitCount} 冷却剩余: {ai.AttackCooldownRemaining:F1}s");
            sb.AppendLine($"当前目标: {ai.GetCurrentAttackTargetInfo()}");
            var aim = AIManager.Instance;
            if(aim!=null)
            {
                var desired = aim.GetDesiredTriplet(); var targets = aim.GetTargetsTriplet();
                sb.AppendLine($"编制(目标/期望): 斥候 {targets.scouts}/{desired.scouts} 轻坦 {targets.light}/{desired.light} 重坦 {targets.heavy}/{desired.heavy}");
                sb.AppendLine($"推荐进攻规模: {aim.GetRecommendedAttackForce()}");
                if(aim.IsTacticActive) sb.AppendLine($"战术模式: {aim.CurrentTacticName} 剩余 {aim.TacticRemaining:F1}s");
                if(aim.IsMassProductionActive) sb.AppendLine($"暴兵模式: {aim.MassModeName} 剩余 {aim.MassRemaining:F1}s");
            }
            sb.AppendLine($"路径: 活动 {ai.ActivePathCount} 重算 {ai.RepathAttempts}");
            sb.AppendLine("按 F9 切换显示");
            return sb.ToString();
        }

        void DrawPanel(string text)
        {
            if (_style == null) return;
            var content = new GUIContent(text);
            Vector2 size = _style.CalcSize(content);
            size.x += panelPadding.x * 2f; size.y += panelPadding.y * 2f;
            _panelRect = new Rect(startPos.x, startPos.y, size.x, size.y);
            // 背景
            Color prev = GUI.color; GUI.color = panelColor; GUI.DrawTexture(_panelRect, Texture2D.whiteTexture); GUI.color = prev;
            // 文本
            var textRect = new Rect(_panelRect.x + panelPadding.x, _panelRect.y + panelPadding.y, _panelRect.width - panelPadding.x*2f, _panelRect.height - panelPadding.y*2f);
            var prevColor = _style.normal.textColor; _style.normal.textColor = textColor;
            GUI.Label(textRect, text, _style);
            _style.normal.textColor = prevColor;
        }
    }
}


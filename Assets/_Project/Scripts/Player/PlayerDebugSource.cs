using UnityEngine;
using Wuxia.Core.Diagnostics;

namespace Wuxia.Player
{
    /// <summary>
    /// 把主角运行时数值挂到调试面板上。改的是 PlayerStats 这份运行时拷贝，
    /// 停止 Play 即复位，不影响 player_config.asset。
    /// @trace UI-001, NUM-001
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDebugSource : MonoBehaviour, IDebugPanelSource
    {
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private Vector3 _spawnPoint = new Vector3(-10f, -2.2f, 0f);

        public string DebugSectionTitle
        {
            get { return "主角数值（运行时）"; }
        }

        private void Awake()
        {
            if (_controller == null)
            {
                _controller = GetComponent<PlayerController>();
            }

            if (_motor == null)
            {
                _motor = GetComponent<PlayerMotor>();
            }
        }

        public void DrawDebugSection()
        {
            PlayerController controller = _controller;
            if (controller == null)
            {
                controller = GetComponent<PlayerController>();
            }

            if (controller == null || controller.Stats == null)
            {
                GUILayout.Label("未找到 PlayerController 或其数值未初始化。");
                return;
            }

            PlayerStats stats = controller.Stats;

            stats.MoveSpeed = DrawSlider("移动速度", stats.MoveSpeed, 1f, 14f, "unit/s");
            stats.AccelTime = DrawSlider("加速时间", stats.AccelTime, 0.01f, 0.5f, "s");
            stats.DecelTime = DrawSlider("减速时间", stats.DecelTime, 0.01f, 0.5f, "s");
            stats.AirControl = DrawSlider("空中控制", stats.AirControl, 0f, 1f, "×");
            stats.Gravity = DrawSlider("重力", stats.Gravity, 10f, 120f, "unit/s²");
            stats.FallGravityMultiplier = DrawSlider("下落重力倍率", stats.FallGravityMultiplier, 1f, 3f, "×");
            stats.MaxFallSpeed = DrawSlider("最大下落速度", stats.MaxFallSpeed, 5f, 60f, "unit/s");

            GUILayout.Space(4f);
            string velocityX = _motor != null ? _motor.VelocityX.ToString("F2") : "-";
            string velocityY = _motor != null ? _motor.VelocityY.ToString("F2") : "-";
            GUILayout.Label("状态  " + controller.State.ToString()
                + "    水平速度  " + velocityX
                + "    竖直速度  " + velocityY);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("还原为资产值"))
            {
                controller.ResetStatsToConfig();
            }

            if (GUILayout.Button("回到出生点"))
            {
                controller.TeleportTo(_spawnPoint);
            }

            GUILayout.EndHorizontal();
        }

        private static float DrawSlider(string label, float value, float min, float max, string unit)
        {
            GUILayout.Label(label + "  " + value.ToString("F2") + " " + unit);
            return GUILayout.HorizontalSlider(value, min, max);
        }
    }
}

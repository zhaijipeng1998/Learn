using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Diagnostics;
using Wuxia.Core.Presentation;

namespace Wuxia.Player
{
    /// <summary>
    /// 把主角运行时数值与动作状态挂到调试面板上。改的是 PlayerStats 这份运行时拷贝，
    /// 停止 Play 即复位，不影响 player_config.asset。
    /// @trace UI-001, NUM-001
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDebugSource : MonoBehaviour, IDebugPanelSource
    {
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private CameraShake _cameraShake;
        [SerializeField] private Health _health;
        [SerializeField] private PlayerInnerPower _innerPower;
        [SerializeField] private PlayerCombat _combat;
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

            if (_health == null)
            {
                _health = GetComponent<Health>();
            }

            if (_innerPower == null)
            {
                _innerPower = GetComponent<PlayerInnerPower>();
            }

            if (_combat == null)
            {
                _combat = GetComponent<PlayerCombat>();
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
            stats.JumpVelocity = DrawSlider("一段跳初速", stats.JumpVelocity, 5f, 22f, "unit/s");
            stats.DoubleJumpVelocity = DrawSlider("二段跳初速", stats.DoubleJumpVelocity, 5f, 20f, "unit/s");
            stats.CoyoteTime = DrawSlider("土狼时间", stats.CoyoteTime, 0f, 0.3f, "s");
            stats.JumpBufferTime = DrawSlider("跳跃缓冲", stats.JumpBufferTime, 0f, 0.3f, "s");
            stats.JumpCutMultiplier = DrawSlider("松键截断倍率", stats.JumpCutMultiplier, 0f, 1f, "×");

            GUILayout.Space(4f);
            GUILayout.Label("状态  " + controller.State.ToString()
                + "    水平速度  " + FormatVelocity(_motor != null ? _motor.VelocityX : 0f)
                + "    竖直速度  " + FormatVelocity(_motor != null ? _motor.VelocityY : 0f));
            GUILayout.Label("落地  " + FormatBool(_motor != null && _motor.IsGrounded)
                + "    单向平台  " + FormatBool(_motor != null && _motor.IsOnOneWayPlatform));

            if (controller.Jump != null)
            {
                GUILayout.Label("跳跃次数  " + controller.Jump.JumpsUsed
                    + "    土狼剩余  " + controller.Jump.CoyoteRemaining.ToString("F2")
                    + "    缓冲剩余  " + controller.Jump.BufferRemaining.ToString("F2"));
            }

            if (controller.Dash != null)
            {
                GUILayout.Label("冲刺  " + (controller.Dash.IsDashing ? "进行中" : "待机")
                    + "    无敌  " + FormatBool(controller.Dash.IsInvincible)
                    + "    冷却  " + controller.Dash.CooldownRemaining.ToString("F2") + " s");
            }

            if (_health != null)
            {
                GUILayout.Label("生命  " + _health.Current + " / " + _health.MaxHealth
                    + "    受击无敌  " + FormatBool(_health.IsInvincible));
            }

            if (_innerPower != null)
            {
                GUILayout.Label("内力  " + _innerPower.Current.ToString("F1") + " / " + _innerPower.Max.ToString("F0")
                    + "    脱战计时  " + _innerPower.OutOfCombatTimer.ToString("F2") + " s");
            }

            if (_combat != null)
            {
                string attackName = _combat.CurrentAttack != null ? _combat.CurrentAttack.DisplayName : "无";
                GUILayout.Label("招式  " + attackName
                    + "    阶段  " + _combat.PhaseName
                    + "    连段  " + _combat.CompletedSegments + " / 3");
            }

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

            GUILayout.BeginHorizontal();
            CameraShake shake = _cameraShake;
            bool hasShake = shake != null;
            GUI.enabled = hasShake;
            if (GUILayout.Button("测试镜头震动"))
            {
                shake.PlayHitShake();
            }

            GUI.enabled = true;
            if (GUILayout.Button("冲刺冷却清零"))
            {
                // 通过「命中减 CD」的下限路径最快地把冷却压到 0.3 s 以内
                if (controller.Dash != null)
                {
                    controller.Dash.NotifyHitEnemy();
                }
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("内力拉满"))
            {
                if (_innerPower != null)
                {
                    _innerPower.ResetTo(_innerPower.Max);
                }
            }

            if (GUILayout.Button("生命回满"))
            {
                if (_health != null)
                {
                    _health.ResetToFull();
                }
            }

            GUILayout.EndHorizontal();
        }

        private static string FormatVelocity(float value)
        {
            return value.ToString("F2");
        }

        private static string FormatBool(bool value)
        {
            return value ? "是" : "否";
        }

        private static float DrawSlider(string label, float value, float min, float max, string unit)
        {
            GUILayout.Label(label + "  " + value.ToString("F2") + " " + unit);
            return GUILayout.HorizontalSlider(value, min, max);
        }
    }
}

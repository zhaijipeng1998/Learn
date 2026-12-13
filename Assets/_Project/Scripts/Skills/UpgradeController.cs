using System.Collections.Generic;
using UnityEngine;
using Wuxia.Input;
using Wuxia.Skills;
using Wuxia.UI;

namespace Wuxia.Skills
{
    /// <summary>
    /// 升级流程的中枢：拿到「该升级了」的信号 → 让升级池出三张卡 → 弹面板 → 把选择落回槽位。
    /// 现在由 F2 调试键触发；E 轮波次系统做好后调 TriggerUpgrade() 即可，无需改这里。
    /// @trace MECH-004, UI-003
    /// </summary>
    public sealed class UpgradeController : MonoBehaviour
    {
        [SerializeField] private InputReader _input;
        [SerializeField] private UpgradePool _pool;
        [SerializeField] private UpgradePanel _panel;
        [SerializeField] private PlayerSkillSlots _slots;

        private int _upgradeCount;

        public int UpgradeCount { get { return _upgradeCount; } }

        /// <summary>是否正在等玩家选卡（波次系统用来判断何时继续）。</summary>
        public bool IsChoosing { get { return _panel != null && _panel.IsShowing; } }

        /// <summary>三选一真正落地了一次（供音效与统计订阅）。</summary>
        public event System.Action OnUpgradePicked;

        /// <summary>
        /// 强制关闭三选一（调试/自动化测试用）。面板会恢复它记录的时间缩放；
        /// 这里再兜一次 timeScale，避免任何原因导致时间停在 0。
        /// </summary>
        /// <summary>开新一局：清空升级次数并关掉可能开着的面板。</summary>
        public void ResetForNewRun()
        {
            _upgradeCount = 0;
            ForceClose();
        }

        public void ForceClose()
        {
            if (_panel != null && _panel.IsShowing)
            {
                _panel.Hide();
            }

            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            if (!_input.IsDebugUpgradePressed)
            {
                return;
            }

            if (_panel != null && _panel.IsShowing)
            {
                // 再按一次 F2 = 放弃本次（方便调试时快速跳过）
                _panel.Hide();
                return;
            }

            TriggerUpgrade();
        }

        /// <summary>E 轮波次系统与 BOSS 击杀都调这个入口。</summary>
        public bool TriggerUpgrade()
        {
            if (_pool == null || _panel == null)
            {
                Debug.LogWarning("[Upgrade] 升级池或面板未接线。");
                return false;
            }

            if (_panel.IsShowing)
            {
                return false;
            }

            List<UpgradeOption> options = _pool.GenerateOptions();
            if (options == null || options.Count == 0)
            {
                Debug.Log("[Upgrade] 没有可升级内容（技能全满级）。");
                return false;
            }

            _panel.Show(options, HandlePicked);
            return true;
        }

        private void HandlePicked(UpgradeOption option)
        {
            bool applied = _pool.Apply(option);
            if (!applied)
            {
                Debug.LogWarning("[Upgrade] 选项未能落地：" + option.Title);
                return;
            }

            _upgradeCount++;

            if (OnUpgradePicked != null)
            {
                OnUpgradePicked();
            }
            Debug.Log("[Upgrade] 第 " + _upgradeCount + " 次升级完成：" + option.Title);
        }
    }
}

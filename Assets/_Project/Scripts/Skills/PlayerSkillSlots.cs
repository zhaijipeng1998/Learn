using System;
using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 玩家技能槽：2 主动 + 2 被动，初始全空。
    /// 主动等级：0 = 未选分支（刚获得）、1 = 已选分支、2 = 分支强化；
    /// 被动等级：0 = 未进阶、1 = 已进阶（Game.md「被动 1 阶」）。
    /// @trace MECH-004
    /// </summary>
    public sealed class PlayerSkillSlots : MonoBehaviour
    {
        public const int ACTIVE_SLOT_COUNT = 2;
        public const int PASSIVE_SLOT_COUNT = 2;

        private readonly ActiveSkillData[] _actives = new ActiveSkillData[ACTIVE_SLOT_COUNT];
        private readonly int[] _activeLevels = new int[ACTIVE_SLOT_COUNT];
        private readonly int[] _activeBranches = new int[ACTIVE_SLOT_COUNT];
        private readonly PassiveSkillData[] _passives = new PassiveSkillData[PASSIVE_SLOT_COUNT];
        private readonly int[] _passiveLevels = new int[PASSIVE_SLOT_COUNT];

        /// <summary>槽位内容变化（获得技能 / 升级 / 选分支）时触发，被动与 UI 订阅它重建数值。</summary>
        public event Action OnSlotsChanged;

        private void Awake()
        {
            for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
            {
                _activeBranches[i] = -1;
            }
        }

        public ActiveSkillData GetActive(int slot)
        {
            if (slot < 0 || slot >= ACTIVE_SLOT_COUNT)
            {
                return null;
            }

            return _actives[slot];
        }

        public int GetActiveLevel(int slot)
        {
            if (slot < 0 || slot >= ACTIVE_SLOT_COUNT)
            {
                return 0;
            }

            return _activeLevels[slot];
        }

        public int GetActiveBranchIndex(int slot)
        {
            if (slot < 0 || slot >= ACTIVE_SLOT_COUNT)
            {
                return -1;
            }

            return _activeBranches[slot];
        }

        public SkillBranch GetActiveBranch(int slot)
        {
            ActiveSkillData data = GetActive(slot);
            int branchIndex = GetActiveBranchIndex(slot);
            if (data == null || branchIndex < 0)
            {
                return null;
            }

            return data.GetBranch(branchIndex);
        }

        public PassiveSkillData GetPassive(int slot)
        {
            if (slot < 0 || slot >= PASSIVE_SLOT_COUNT)
            {
                return null;
            }

            return _passives[slot];
        }

        public int GetPassiveLevel(int slot)
        {
            if (slot < 0 || slot >= PASSIVE_SLOT_COUNT)
            {
                return 0;
            }

            return _passiveLevels[slot];
        }

        public int FreeActiveSlots
        {
            get
            {
                int count = 0;
                for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
                {
                    if (_actives[i] == null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int FreePassiveSlots
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PASSIVE_SLOT_COUNT; i++)
                {
                    if (_passives[i] == null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool Owns(SkillDefinition skill)
        {
            if (skill == null)
            {
                return false;
            }

            for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
            {
                if (_actives[i] == skill)
                {
                    return true;
                }
            }

            for (int i = 0; i < PASSIVE_SLOT_COUNT; i++)
            {
                if (_passives[i] == skill)
                {
                    return true;
                }
            }

            return false;
        }

        public int FindActiveSlot(ActiveSkillData data)
        {
            for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
            {
                if (_actives[i] == data)
                {
                    return i;
                }
            }

            return -1;
        }

        public int FindPassiveSlot(PassiveSkillData data)
        {
            for (int i = 0; i < PASSIVE_SLOT_COUNT; i++)
            {
                if (_passives[i] == data)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>放入空主动槽，返回槽号；无空槽返回 -1。</summary>
        public int SetActive(ActiveSkillData data)
        {
            for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
            {
                if (_actives[i] == null)
                {
                    _actives[i] = data;
                    _activeLevels[i] = 0;
                    _activeBranches[i] = -1;
                    Notify();
                    return i;
                }
            }

            return -1;
        }

        public int SetPassive(PassiveSkillData data)
        {
            for (int i = 0; i < PASSIVE_SLOT_COUNT; i++)
            {
                if (_passives[i] == null)
                {
                    _passives[i] = data;
                    _passiveLevels[i] = 0;
                    Notify();
                    return i;
                }
            }

            return -1;
        }

        /// <summary>给主动技能选分支：等级 0 → 1。返回是否成功。</summary>
        public bool ChooseActiveBranch(int slot, int branchIndex)
        {
            if (slot < 0 || slot >= ACTIVE_SLOT_COUNT || _actives[slot] == null)
            {
                return false;
            }

            if (_activeLevels[slot] != 0)
            {
                return false;
            }

            if (_actives[slot].GetBranch(branchIndex) == null)
            {
                return false;
            }

            _activeBranches[slot] = branchIndex;
            _activeLevels[slot] = 1;
            Notify();
            return true;
        }

        /// <summary>分支强化：等级 1 → 2。</summary>
        public bool UpgradeActive(int slot)
        {
            if (slot < 0 || slot >= ACTIVE_SLOT_COUNT || _actives[slot] == null)
            {
                return false;
            }

            if (_activeLevels[slot] != 1)
            {
                return false;
            }

            _activeLevels[slot] = 2;
            Notify();
            return true;
        }

        /// <summary>被动进阶：等级 0 → 1。</summary>
        public bool UpgradePassive(int slot)
        {
            if (slot < 0 || slot >= PASSIVE_SLOT_COUNT || _passives[slot] == null)
            {
                return false;
            }

            if (_passiveLevels[slot] != 0)
            {
                return false;
            }

            _passiveLevels[slot] = 1;
            Notify();
            return true;
        }

        /// <summary>清空全部槽位（死亡回滚、测试用）。</summary>
        /// <summary>按快照还原一个主动槽（等级与分支一并还原）。</summary>
        public void RestoreActive(int slot, ActiveSkillData data, int level, int branchIndex)
        {
            if (slot < 0 || slot >= ACTIVE_SLOT_COUNT)
            {
                return;
            }

            _actives[slot] = data;
            _activeLevels[slot] = Mathf.Clamp(level, 0, 2);
            _activeBranches[slot] = data != null ? Mathf.Clamp(branchIndex, -1, 1) : -1;
            Notify();
        }

        /// <summary>按快照还原一个被动槽。</summary>
        public void RestorePassive(int slot, PassiveSkillData data, int level)
        {
            if (slot < 0 || slot >= PASSIVE_SLOT_COUNT)
            {
                return;
            }

            _passives[slot] = data;
            _passiveLevels[slot] = Mathf.Clamp(level, 0, 1);
            Notify();
        }

        public void ResetSlots()
        {
            for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
            {
                _actives[i] = null;
                _activeLevels[i] = 0;
                _activeBranches[i] = -1;
            }

            for (int i = 0; i < PASSIVE_SLOT_COUNT; i++)
            {
                _passives[i] = null;
                _passiveLevels[i] = 0;
            }

            Notify();
        }

        private void Notify()
        {
            if (OnSlotsChanged != null)
            {
                OnSlotsChanged();
            }
        }
    }
}

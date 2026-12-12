using System.Collections.Generic;
using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 升级池：按 Game.md 的规则出卡。
    /// 有空槽 → 2 张未拥有技能 + 1 张已拥有技能的进阶；
    /// 槽已满 → 3 张已拥有技能的进阶。取三张互不重复的，不足三张就少给。
    /// @trace MECH-004
    /// </summary>
    public sealed class UpgradePool : MonoBehaviour
    {
        public const int OPTION_COUNT = 3;

        [SerializeField] private SkillCatalog _catalog;
        [SerializeField] private PlayerSkillSlots _slots;

        private readonly List<UpgradeOption> _candidates = new List<UpgradeOption>();
        private readonly List<UpgradeOption> _picked = new List<UpgradeOption>();

        public int LastOptionCount { get { return _picked.Count; } }

        /// <summary>生成三张卡（可能少于三张，例如技能池已经全部满级）。</summary>
        public List<UpgradeOption> GenerateOptions()
        {
            _picked.Clear();
            if (_catalog == null || _slots == null)
            {
                return _picked;
            }

            bool hasFreeSlot = _slots.FreeActiveSlots > 0 || _slots.FreePassiveSlots > 0;

            _candidates.Clear();

            if (hasFreeSlot)
            {
                CollectNewSkillOptions(_candidates);
                Shuffle(_candidates);
                TakeFrom(_candidates, 2, _picked);

                _candidates.Clear();
                CollectUpgradeOptions(_candidates);
                Shuffle(_candidates);
                TakeFrom(_candidates, 1, _picked);
            }
            else
            {
                CollectUpgradeOptions(_candidates);
                Shuffle(_candidates);
                TakeFrom(_candidates, OPTION_COUNT, _picked);
            }

            // 不足三张就再补：先补升级，再补新技能
            if (_picked.Count < OPTION_COUNT)
            {
                _candidates.Clear();
                CollectUpgradeOptions(_candidates);
                Shuffle(_candidates);
                TakeFrom(_candidates, OPTION_COUNT - _picked.Count, _picked);
            }

            if (_picked.Count < OPTION_COUNT)
            {
                _candidates.Clear();
                CollectNewSkillOptions(_candidates);
                Shuffle(_candidates);
                TakeFrom(_candidates, OPTION_COUNT - _picked.Count, _picked);
            }

            return _picked;
        }

        /// <summary>把选中的卡落到槽位上；返回是否真的生效。</summary>
        public bool Apply(UpgradeOption option)
        {
            if (_slots == null || option.Skill == null)
            {
                return false;
            }

            if (option.IsNewSkill)
            {
                ActiveSkillData active = option.Skill as ActiveSkillData;
                if (active != null)
                {
                    return _slots.SetActive(active) >= 0;
                }

                PassiveSkillData passive = option.Skill as PassiveSkillData;
                if (passive != null)
                {
                    return _slots.SetPassive(passive) >= 0;
                }

                return false;
            }

            ActiveSkillData ownedActive = option.Skill as ActiveSkillData;
            if (ownedActive != null)
            {
                if (option.BranchIndex >= 0)
                {
                    return _slots.ChooseActiveBranch(option.SlotIndex, option.BranchIndex);
                }

                return _slots.UpgradeActive(option.SlotIndex);
            }

            PassiveSkillData ownedPassive = option.Skill as PassiveSkillData;
            if (ownedPassive != null)
            {
                return _slots.UpgradePassive(option.SlotIndex);
            }

            return false;
        }

        // ---------------- 候选收集 ----------------

        private void CollectNewSkillOptions(List<UpgradeOption> target)
        {
            bool canActive = _slots.FreeActiveSlots > 0;
            bool canPassive = _slots.FreePassiveSlots > 0;

            if (canActive)
            {
                for (int i = 0; i < _catalog.ActiveCount; i++)
                {
                    ActiveSkillData data = _catalog.GetActive(i);
                    if (data == null || _slots.Owns(data))
                    {
                        continue;
                    }

                    UpgradeOption option = new UpgradeOption();
                    option.Skill = data;
                    option.IsNewSkill = true;
                    option.SlotIndex = -1;
                    option.BranchIndex = -1;
                    option.Title = data.DisplayName + "（新）";
                    option.Description = data.Description;
                    target.Add(option);
                }
            }

            if (canPassive)
            {
                for (int i = 0; i < _catalog.PassiveCount; i++)
                {
                    PassiveSkillData data = _catalog.GetPassive(i);
                    if (data == null || _slots.Owns(data))
                    {
                        continue;
                    }

                    UpgradeOption option = new UpgradeOption();
                    option.Skill = data;
                    option.IsNewSkill = true;
                    option.SlotIndex = -1;
                    option.BranchIndex = -1;
                    option.Title = data.DisplayName + "（新）";
                    option.Description = data.Description;
                    target.Add(option);
                }
            }
        }

        private void CollectUpgradeOptions(List<UpgradeOption> target)
        {
            for (int slot = 0; slot < PlayerSkillSlots.ACTIVE_SLOT_COUNT; slot++)
            {
                ActiveSkillData data = _slots.GetActive(slot);
                if (data == null)
                {
                    continue;
                }

                int level = _slots.GetActiveLevel(slot);

                if (level == 0)
                {
                    // 未选分支：每个分支各出一张卡，让「二选一」真的可选
                    for (int branchIndex = 0; branchIndex < data.BranchCount; branchIndex++)
                    {
                        SkillBranch branch = data.GetBranch(branchIndex);
                        if (branch == null)
                        {
                            continue;
                        }

                        UpgradeOption option = new UpgradeOption();
                        option.Skill = data;
                        option.IsNewSkill = false;
                        option.SlotIndex = slot;
                        option.BranchIndex = branchIndex;
                        option.Title = data.DisplayName + " · " + branch.Name;
                        option.Description = branch.Description;
                        target.Add(option);
                    }

                    continue;
                }

                if (level == 1)
                {
                    UpgradeOption option = new UpgradeOption();
                    option.Skill = data;
                    option.IsNewSkill = false;
                    option.SlotIndex = slot;
                    option.BranchIndex = -1;
                    option.Title = data.DisplayName + " · 二阶强化";
                    option.Description = "强化已选分支：伤害与附加效果再提升一档。";
                    target.Add(option);
                }
            }

            for (int slot = 0; slot < PlayerSkillSlots.PASSIVE_SLOT_COUNT; slot++)
            {
                PassiveSkillData data = _slots.GetPassive(slot);
                if (data == null || _slots.GetPassiveLevel(slot) >= data.MaxLevel)
                {
                    continue;
                }

                UpgradeOption option = new UpgradeOption();
                option.Skill = data;
                option.IsNewSkill = false;
                option.SlotIndex = slot;
                option.BranchIndex = -1;
                option.Title = data.DisplayName + " · " + data.TierName;
                option.Description = data.TierDescription;
                target.Add(option);
            }
        }

        // ---------------- 取卡与洗牌 ----------------

        private static void TakeFrom(List<UpgradeOption> source, int count, List<UpgradeOption> target)
        {
            if (count <= 0)
            {
                return;
            }

            int taken = 0;
            for (int i = 0; i < source.Count && taken < count; i++)
            {
                UpgradeOption candidate = source[i];

                bool duplicated = false;
                for (int j = 0; j < target.Count; j++)
                {
                    if (target[j].Skill == candidate.Skill && target[j].BranchIndex == candidate.BranchIndex)
                    {
                        duplicated = true;
                        break;
                    }
                }

                if (duplicated)
                {
                    continue;
                }

                target.Add(candidate);
                taken++;
            }
        }

        private static void Shuffle(List<UpgradeOption> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                UpgradeOption temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}

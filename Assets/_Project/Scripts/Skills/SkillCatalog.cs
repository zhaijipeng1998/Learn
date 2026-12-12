using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 技能总表：把 6 个主动 + 6 个被动资产集中挂在一处，供升级池随机抽取。
    /// 数据单独一份，槽位与升级逻辑通过它取候选，不各自持有资产引用。
    /// @trace MECH-004
    /// </summary>
    public sealed class SkillCatalog : MonoBehaviour
    {
        [SerializeField] private ActiveSkillData[] _activeSkills;
        [SerializeField] private PassiveSkillData[] _passiveSkills;

        public int ActiveCount { get { return _activeSkills != null ? _activeSkills.Length : 0; } }
        public int PassiveCount { get { return _passiveSkills != null ? _passiveSkills.Length : 0; } }

        public ActiveSkillData GetActive(int index)
        {
            if (_activeSkills == null || index < 0 || index >= _activeSkills.Length)
            {
                return null;
            }

            return _activeSkills[index];
        }

        public PassiveSkillData GetPassive(int index)
        {
            if (_passiveSkills == null || index < 0 || index >= _passiveSkills.Length)
            {
                return null;
            }

            return _passiveSkills[index];
        }
    }
}

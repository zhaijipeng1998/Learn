using System;

namespace Wuxia.Run
{
    /// <summary>一个技能槽的快照：只存 id 与等级，恢复时用 SkillCatalog 翻回资产。</summary>
    [Serializable]
    public sealed class SkillSlotSnapshot
    {
        public string id;
        public int level;
        public int branch;
    }

    /// <summary>
    /// 一局的关卡快照（Game.md：生命、内力、技能及进阶、已清波次）。
    /// 只做数据容器，序列化成 JSON 存内存，不落盘。
    /// @trace MECH-008
    /// </summary>
    [Serializable]
    public sealed class RunSnapshot
    {
        public int levelIndex;
        public int waveIndex;
        public int health;
        public float innerPower;
        public SkillSlotSnapshot[] actives = new SkillSlotSnapshot[0];
        public SkillSlotSnapshot[] passives = new SkillSlotSnapshot[0];
        public float elapsedSeconds;
        public int kills;

        public string ToJson()
        {
            return UnityEngine.JsonUtility.ToJson(this);
        }

        /// <summary>调试/测试用：把快照压成一行可读文本。</summary>
        public string Describe()
        {
            return "第 " + (levelIndex + 1) + " 关 · 第 " + (waveIndex + 1) + " 波"
                + " · 血 " + health + " · 内力 " + innerPower.ToString("F0")
                + " · 主动 " + actives.Length + " · 被动 " + passives.Length;
        }
    }
}

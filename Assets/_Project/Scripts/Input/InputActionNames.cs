namespace Wuxia.Input
{
    /// <summary>
    /// 输入动作名与映射名的唯一定义处，避免字符串散落在各处。
    /// @trace MECH-001
    /// </summary>
    public static class InputActionNames
    {
        public const string GAMEPLAY_MAP = "Gameplay";
        public const string DEBUG_MAP = "Debug";

        public const string MOVE = "Move";
        public const string JUMP = "Jump";
        public const string DROP_THROUGH = "DropThrough";
        public const string DASH = "Dash";
        public const string ATTACK = "Attack";
        public const string SKILL1 = "Skill1";
        public const string SKILL2 = "Skill2";
        public const string UP = "Up";

        public const string DEBUG_TOGGLE = "TogglePanel";
        public const string DEBUG_TRIGGER_UPGRADE = "TriggerUpgrade";
        // 调试：跳过当前关剩余波次，直接开 BOSS 战
        public const string DEBUG_SKIP_BOSS = "SkipToBoss";
        // 暂停：ESC 打开/关闭暂停面板
        public const string PAUSE = "Pause";

        /// <summary>Gameplay 映射下应有的 8 个动作，供工程自检与编辑器构建校验。</summary>
        public static readonly string[] GAMEPLAY_ACTIONS =
        {
            MOVE, JUMP, DROP_THROUGH, DASH, ATTACK, SKILL1, SKILL2, UP
        };
    }
}

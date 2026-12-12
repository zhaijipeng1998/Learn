namespace Wuxia.Enemies
{
    /// <summary>敌人种类，一种对应一套 AI 行为与一个数据资产。</summary>
    public enum EnemyKind
    {
        Saber = 0,
        Shield = 1,
        Dart = 2,
        Swordsman = 3,
        Archer = 4,
        ArrayMaster = 5
    }

    /// <summary>
    /// 敌人所属的层。Ground / Mid / Upper 对应三层台阶；All 表示可跨层（只有剑侍）。
    /// 高度口算：地面顶 −3.2、中层顶 −0.8、上层顶 1.9（Game.md 二节）。
    /// </summary>
    public enum EnemyLayerKind
    {
        Ground = 0,
        Mid = 1,
        Upper = 2,
        All = 3
    }

    /// <summary>三层台面高度常量，敌人与刷新点共用同一份口径。</summary>
    public static class LevelLayers
    {
        public const float GROUND_TOP = -3.2f;
        public const float MID_TOP = -0.8f;
        public const float UPPER_TOP = 1.9f;

        public static float GetSurfaceY(EnemyLayerKind layer)
        {
            switch (layer)
            {
                case EnemyLayerKind.Mid:
                    return MID_TOP;
                case EnemyLayerKind.Upper:
                    return UPPER_TOP;
                case EnemyLayerKind.Ground:
                default:
                    return GROUND_TOP;
            }
        }
    }
}

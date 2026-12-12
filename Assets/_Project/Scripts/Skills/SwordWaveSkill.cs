using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 剑气：向前发一道剑气，速度 18、射程 9；分支「三连」多发两发，「贯石」可穿透。
    /// 弹体自己在场景里飞行与判定，技能本体释放完即结束。
    /// @trace MECH-004
    /// </summary>
    public sealed class SwordWaveSkill : ActiveSkillRuntime
    {
        private const float FAN_ANGLE = 9f;
        private const float SPAWN_OFFSET = 0.8f;

        public override void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            base.Begin(context, data, level, branch);

            int total = 1 + data.GetExtraProjectiles(level, branch);
            bool pierce = branch != null && level > 0 && branch.Pierce;
            int damage = ScaledDamage;

            for (int i = 0; i < total; i++)
            {
                float angle = total > 1 ? (i - (total - 1) * 0.5f) * FAN_ANGLE : 0f;
                Vector3 rotated = Quaternion.Euler(0f, 0f, angle) * new Vector3(context.Facing, 0f, 0f);
                Vector2 direction = new Vector2(rotated.x, rotated.y);

                GameObject projectileGo = new GameObject("SwordWave");
                projectileGo.transform.position = context.Position + new Vector2(context.Facing * SPAWN_OFFSET, 0f);

                SwordWaveProjectile projectile = projectileGo.AddComponent<SwordWaveProjectile>();
                projectile.Initialize(direction, data.Speed, data.Range * RangeScale, damage, data.HitStop,
                    pierce, context.TargetMask, context.Resolver, context.Facing);
            }

            IsFinished = true;
        }

        public override void Tick(float deltaTime)
        {
        }
    }
}

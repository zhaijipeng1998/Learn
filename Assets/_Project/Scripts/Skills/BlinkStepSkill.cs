using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 阵步：瞬移一段距离并穿过敌人，位移路径上的敌人吃一次伤害；期间短暂无敌。
    /// 分支「斩影」伤害翻倍，「留影」无敌时间加长。
    /// @trace MECH-004
    /// </summary>
    public sealed class BlinkStepSkill : ActiveSkillRuntime
    {
        private const float PATH_HEIGHT = 2f;

        public override void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            base.Begin(context, data, level, branch);

            Vector2 start = context.Position;
            float distance = data.Distance * RangeScale;
            Vector2 end = start + new Vector2(context.Facing * distance, 0f);

            float invincible = data.InvincibleTime * EffectScale;

            context.SetInvincible(invincible);

            Vector3 target = new Vector3(end.x, end.y, context.Transform.position.z);
            context.Transform.position = target;

            if (context.Body != null)
            {
                context.Body.velocity = Vector2.zero;
            }

            // 路径扫过的敌人：以起点与终点连线的中点为中心开一个长条判定
            Vector2 center = (start + end) * 0.5f;
            Vector2 size = new Vector2(Mathf.Abs(distance), PATH_HEIGHT);
            SkillDamageUtility.DealArea(center, size, context.TargetMask, context.Resolver,
                ScaledDamage, data.Knockback, data.LaunchTime, data.HitStop, context.Facing, start);

            IsFinished = true;
        }

        public override void Tick(float deltaTime)
        {
        }
    }
}

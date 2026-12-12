using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 竹影刀君（HP 900）：一阶段三连斩 + 突进斩；二阶段加旋风斩与召唤刀客 ×2；
    /// 三阶段招式速度 +20%，并会打出穿透刀气（8 伤害，存在 1 s）。
    /// @trace MECH-007, NUM-003
    /// </summary>
    public sealed class BambooBladeBoss : BossBase
    {
        private const int SKILL_SLASH = 0;
        private const int SKILL_DASH = 1;
        private const int SKILL_WHIRL = 2;
        private const int SKILL_SUMMON = 3;
        private const int SKILL_BLADE_QI = 4;

        private const float ENGAGE_DISTANCE = 2.6f;
        private const float MELEE_FORWARD = 1.3f;
        private const float MELEE_WIDTH = 2.6f;
        private const float MELEE_HEIGHT = 2.6f;
        private const float BLADE_QI_INTERVAL = 0.35f;

        private int _skill = -1;
        private int _step;
        private float _timer;
        private float _tickTimer;
        private int _remaining;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();

            if (_skill < 0)
            {
                TickIdle(deltaTime);
                return;
            }

            switch (_skill)
            {
                case SKILL_SLASH:
                    TickSlash(deltaTime);
                    break;
                case SKILL_DASH:
                    TickDash(deltaTime);
                    break;
                case SKILL_WHIRL:
                    TickWhirl(deltaTime);
                    break;
                case SKILL_SUMMON:
                    TickSummon(deltaTime);
                    break;
                case SKILL_BLADE_QI:
                    TickBladeQi(deltaTime);
                    break;
                default:
                    FinishSkill();
                    break;
            }
        }

        private void TickIdle(float deltaTime)
        {
            if (DistanceToTarget() > ENGAGE_DISTANCE)
            {
                MoveHorizontal(DirectionToTarget(), 1f);
            }
            else
            {
                StopHorizontal();
            }

            _skillTimer -= deltaTime;
            if (_skillTimer <= 0f)
            {
                PickSkill();
            }
        }

        private void PickSkill()
        {
            // 阶段解锁：一阶段 2 招，二阶段 4 招，三阶段全解锁
            int unlocked = _phaseIndex == 0 ? 2 : (_phaseIndex == 1 ? 4 : 5);
            _skill = Random.Range(0, unlocked);
            _step = 0;
            _remaining = 0;

            switch (_skill)
            {
                case SKILL_SLASH:
                    _remaining = _bossData.PrimaryCount;
                    _timer = _bossData.PrimaryWindup * ActionScale;
                    break;
                case SKILL_DASH:
                    _timer = _bossData.ChargeWindup * ActionScale;
                    break;
                case SKILL_WHIRL:
                    _timer = _bossData.AreaDuration * ActionScale;
                    _tickTimer = 0f;
                    break;
                case SKILL_SUMMON:
                    _timer = 0.35f * ActionScale;
                    break;
                case SKILL_BLADE_QI:
                    _remaining = _bossData.RangedCount;
                    _timer = 0f;
                    break;
            }

            StopHorizontal();
        }

        private void TickSlash(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            HitPlayerBox(MELEE_FORWARD, new Vector2(MELEE_WIDTH, MELEE_HEIGHT), _bossData.PrimaryDamage, 3f);
            _remaining--;

            if (_remaining <= 0)
            {
                FinishSkill();
                return;
            }

            _timer = _bossData.PrimaryInterval * ActionScale;
        }

        private void TickDash(float deltaTime)
        {
            _timer -= deltaTime;

            if (_step == 0)
            {
                StopHorizontal();
                if (_timer > 0f)
                {
                    return;
                }

                _step = 1;
                _timer = _bossData.ChargeDuration * ActionScale;
                SetHorizontalSpeed(_facing * _bossData.ChargeSpeed);
                return;
            }

            if (_timer > 0f)
            {
                return;
            }

            StopHorizontal();
            HitPlayerBox(MELEE_FORWARD, new Vector2(MELEE_WIDTH * 1.2f, MELEE_HEIGHT), _bossData.ChargeDamage, 5f);
            FinishSkill();
        }

        private void TickWhirl(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            _tickTimer -= deltaTime;

            if (_tickTimer <= 0f)
            {
                _tickTimer = _bossData.AreaTick * ActionScale;
                float side = _bossData.AreaRadius * 2f;
                HitPlayerAround(new Vector2(side, side), _bossData.AreaDamage, 2f);
            }

            if (_timer <= 0f)
            {
                FinishSkill();
            }
        }

        private void TickSummon(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            SpawnMinions(_bossData.SummonCount);
            FinishSkill();
        }

        private void TickBladeQi(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            Vector2 muzzle = (Vector2)transform.position + new Vector2(_facing * 1.2f, 0.2f);
            SpawnProjectile(muzzle, new Vector2(_facing, 0f), _bossData.RangedSpeed,
                _bossData.RangedDamage, _bossData.RangedLife, new Vector2(0.5f, 1.6f));

            _remaining--;
            if (_remaining <= 0)
            {
                FinishSkill();
                return;
            }

            _timer = BLADE_QI_INTERVAL * ActionScale;
        }

        private void SetHorizontalSpeed(float speed)
        {
            if (_body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            velocity.x = speed;
            _body.velocity = velocity;
        }

        private void FinishSkill()
        {
            _skill = -1;
            StopHorizontal();
            StartCooldown();
        }

        protected override void OnPhaseChanged(int phase)
        {
            // 阶段切换时中断正在执行的招式，避免「切阶段还在打上一招」
            _skill = -1;
            _step = 0;
            StopHorizontal();
        }
    }
}

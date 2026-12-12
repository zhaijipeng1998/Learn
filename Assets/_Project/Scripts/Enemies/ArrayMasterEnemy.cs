using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 阵师：地面层，血 70、移动 2.0。保持中距离，每隔一段时间在玩家脚下画阵，
    /// 阵内每秒掉 6 点血（由 ArrayZone 结算）。
    /// @trace MECH-005, NUM-002
    /// </summary>
    public sealed class ArrayMasterEnemy : EnemyBase
    {
        private const float KEEP_DISTANCE = 4.5f;

        private float _zoneTimer;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();

            float distance = DistanceToTarget();
            if (distance > KEEP_DISTANCE)
            {
                MoveHorizontal(DirectionToTarget(), 1f);
            }
            else if (distance < KEEP_DISTANCE - 1.2f)
            {
                MoveHorizontal(-DirectionToTarget(), 1f);
            }
            else
            {
                StopHorizontal();
            }

            _zoneTimer -= deltaTime;
            if (_zoneTimer > 0f)
            {
                return;
            }

            _zoneTimer = _data.ZoneInterval;
            SpawnZone();
        }

        private void SpawnZone()
        {
            if (_target == null)
            {
                return;
            }

            GameObject zoneGo = new GameObject("ArrayZone");
            zoneGo.transform.position = new Vector3(_target.position.x, LevelLayers.GROUND_TOP + 0.06f, 0f);

            ArrayZone zone = zoneGo.AddComponent<ArrayZone>();
            zone.Initialize(_data.ZoneRadius, _data.ZoneDps, _data.ZoneDuration, _playerMask, _resolver);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Wuxia.Combat;
using Wuxia.Enemies;
using Wuxia.Player;
using Wuxia.Skills;
using Wuxia.UI;

namespace Wuxia.Waves
{
    /// <summary>
    /// 波次控制器：按 LevelData / WaveData 分批刷怪、控同屏上限、数人头、清波后触发升级，
    /// 一关打完自动进下一关，最后一关打完标记通关（BOSS 留到 F 轮）。
    /// 敌人从屏幕外走进来（已拍板的出场方式）。
    /// @trace MECH-006, UI-002
    /// </summary>
    public sealed class WaveController : MonoBehaviour
    {
        // 出生点必须落在各自那层平台的水平范围内，否则怪一出生脚下就是空的，
        // 只能靠「悬空平移」走进画面（玩家看到的就是不遵守物理的平移）。
        // 地面平台 −12..12，中层平台 2..8 / −8..−2，上层平台 1..6 / −6..−1。
        private const float GROUND_SPAWN_X = 11.5f;
        private const float MID_SPAWN_X = 7f;
        private const float UPPER_SPAWN_X = 5.5f;
        private const float SPAWN_DROP_HEIGHT = 3f;
        private const float START_DELAY = 1.2f;
        private const float BETWEEN_WAVE_DELAY = 0.8f;

        [Header("数据")]
        [SerializeField] private LevelData[] _levels;

        [Header("依赖")]
        [SerializeField] private DamageResolver _resolver;
        [SerializeField] private HudController _hud;
        [SerializeField] private UpgradeController _upgradeController;

        [Header("层与掩码")]
        [SerializeField] private LayerMask _playerMask;
        [SerializeField] private int _enemyLayer = -1;
        [SerializeField] private int _groundLayer = -1;

        private Transform _player;
        private readonly List<EnemyBase> _alive = new List<EnemyBase>();
        private readonly List<EnemyData> _queue = new List<EnemyData>();

        private int _levelIndex;
        private int _waveIndex;
        private int _pendingLevel = -1;
        private int _pendingWave = -1;
        private bool _hasStarted;
        private int _levelTotal;
        private WaveData _currentWave;
        private float _spawnTimer;
        private int _spawnedCount;
        private bool _isRunning;
        private bool _isWaitingUpgrade;
        private float _delayTimer;

        public bool IsRunning { get { return _isRunning; } }
        public int AliveCount { get { return _alive.Count; } }
        public string StatusText { get; private set; }
        public bool IsCleared { get; private set; }

        private void Start()
        {
            _delayTimer = START_DELAY;
            UpdateHud("准备");
        }

        private void Update()
        {
            if (_levels == null || _levels.Length == 0)
            {
                return;
            }

            if (_isWaitingUpgrade)
            {
                WaitUpgradeThenContinue();
                return;
            }

            if (_delayTimer > 0f)
            {
                _delayTimer -= Time.deltaTime;
                if (_delayTimer <= 0f)
                {
                    if (_pendingWave >= 0)
                    {
                        int nextLevel = _pendingLevel;
                        int nextWave = _pendingWave;
                        _pendingLevel = -1;
                        _pendingWave = -1;
                        StartWave(nextLevel, nextWave);
                    }
                    else if (!_hasStarted)
                    {
                        StartWave(0, 0);
                    }
                }

                return;
            }

            if (!_isRunning)
            {
                return;
            }

            CleanDeadEnemies();
            SpawnTick(Time.deltaTime);
            CheckWaveCleared();
        }

        // ---------------- 波次推进 ----------------

        private void StartWave(int levelIndex, int waveIndex)
        {
            LevelData level = GetLevel(levelIndex);
            if (level == null)
            {
                FinishRun();
                return;
            }

            if (waveIndex >= level.WaveCount)
            {
                // 本关打完 → 下一关
                int nextLevel = levelIndex + 1;
                if (GetLevel(nextLevel) == null)
                {
                    FinishRun();
                    return;
                }

                StartWave(nextLevel, 0);
                return;
            }

            _levelIndex = levelIndex;
            _waveIndex = waveIndex;
            _levelTotal = level.WaveCount;
            _currentWave = level.GetWave(waveIndex);

            if (_currentWave == null)
            {
                FinishRun();
                return;
            }

            BuildQueue(_currentWave);
            _isRunning = true;
            _hasStarted = true;
            _spawnedCount = 0;
            _spawnTimer = 0f;

            Debug.Log("[Wave] " + level.DisplayName + " 第 " + (waveIndex + 1) + "/" + _levelTotal
                + " 波开始，共 " + _queue.Count + " 只（同屏上限 " + _currentWave.MaxAlive + "）");

            UpdateHud(level.DisplayName + " · 第 " + (waveIndex + 1) + "/" + _levelTotal + " 波");
        }

        private void FinishRun()
        {
            _isRunning = false;
            IsCleared = true;
            Debug.Log("[Wave] 两关全部清完，本轮通关（BOSS 留 F 轮）。");
            UpdateHud("通关");
        }

        private void BuildQueue(WaveData wave)
        {
            _queue.Clear();
            WaveEntry[] entries = wave.Entries;
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                WaveEntry entry = entries[i];
                if (entry == null || entry.Enemy == null)
                {
                    continue;
                }

                for (int c = 0; c < entry.Count; c++)
                {
                    _queue.Add(entry.Enemy);
                }
            }

            // 打散顺序，避免同一波总是同一批怪同时出来
            for (int i = _queue.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                EnemyData temp = _queue[i];
                _queue[i] = _queue[j];
                _queue[j] = temp;
            }
        }

        private void SpawnTick(float deltaTime)
        {
            if (_queue.Count == 0)
            {
                return;
            }

            if (_alive.Count >= _currentWave.MaxAlive)
            {
                return;
            }

            _spawnTimer -= deltaTime;
            if (_spawnTimer > 0f)
            {
                return;
            }

            int batch = Mathf.Min(_currentWave.BatchSize, _queue.Count);
            int allowed = Mathf.Min(batch, _currentWave.MaxAlive - _alive.Count);

            for (int i = 0; i < allowed; i++)
            {
                SpawnOne(_queue[0]);
                _queue.RemoveAt(0);
            }

            _spawnTimer = _currentWave.SpawnInterval;
            UpdateHud(BuildStatusText());
        }

        private void SpawnOne(EnemyData data)
        {
            if (data == null)
            {
                return;
            }

            if (_player == null)
            {
                PlayerController controller = FindObjectOfType<PlayerController>();
                if (controller != null)
                {
                    _player = controller.transform;
                }
            }

            float surfaceY = LevelLayers.GetSurfaceY(data.Layer);
            int side = _spawnedCount % 2 == 0 ? -1 : 1;
            float centerY = surfaceY + data.Size.y * 0.5f;

            float spawnX;
            float spawnY = centerY;

            if (data.Layer == EnemyLayerKind.Mid)
            {
                // 中层：从平台上方向下落进来（平台只有中间一段，屏幕外的 ±13.5 不在平台上）
                spawnX = side * MID_SPAWN_X;
                spawnY = centerY + SPAWN_DROP_HEIGHT;
            }
            else if (data.Layer == EnemyLayerKind.Upper)
            {
                spawnX = side * UPPER_SPAWN_X;
                spawnY = centerY + SPAWN_DROP_HEIGHT;
            }
            else
            {
                // 地面层与跨层敌人：从地面边缘外走进来
                spawnX = side * GROUND_SPAWN_X;
            }

            LayerMask groundMask = _groundLayer >= 0 ? (1 << _groundLayer) : 0;

            EnemyBase enemy = EnemyFactory.Create(data, new Vector3(spawnX, spawnY, 0f), _player,
                _resolver, _playerMask, _enemyLayer, surfaceY, groundMask);

            if (enemy == null)
            {
                return;
            }

            enemy.OnDied += HandleEnemyDied;
            _alive.Add(enemy);
            _spawnedCount++;
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            enemy.OnDied -= HandleEnemyDied;
        }

        private void CleanDeadEnemies()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                if (_alive[i] == null || _alive[i].IsDead)
                {
                    _alive.RemoveAt(i);
                }
            }
        }

        private void CheckWaveCleared()
        {
            if (_queue.Count > 0 || _alive.Count > 0)
            {
                return;
            }

            _isRunning = false;
            _pendingLevel = _levelIndex;
            _pendingWave = _waveIndex + 1;
            Debug.Log("[Wave] 本波清空，准备发升级。");

            if (_upgradeController != null && _upgradeController.TriggerUpgrade())
            {
                _isWaitingUpgrade = true;
                return;
            }

            _delayTimer = BETWEEN_WAVE_DELAY;
        }

        private void WaitUpgradeThenContinue()
        {
            if (_upgradeController == null)
            {
                _isWaitingUpgrade = false;
                _delayTimer = BETWEEN_WAVE_DELAY;
                return;
            }

            if (_upgradeController.IsChoosing)
            {
                return;
            }

            _isWaitingUpgrade = false;
            _delayTimer = BETWEEN_WAVE_DELAY;
        }

        // ---------------- 工具 ----------------

        private LevelData GetLevel(int index)
        {
            if (_levels == null || index < 0 || index >= _levels.Length)
            {
                return null;
            }

            return _levels[index];
        }

        private string BuildStatusText()
        {
            LevelData level = GetLevel(_levelIndex);
            string levelName = level != null ? level.DisplayName : "关卡";
            return levelName + " · 第 " + (_waveIndex + 1) + "/" + _levelTotal + " 波   场上 " + _alive.Count;
        }

        private void UpdateHud(string text)
        {
            StatusText = text;
            if (_hud != null)
            {
                _hud.SetWaveText(text);
            }
        }

        // ---------------- 调试入口 ----------------

        /// <summary>调试用：立刻清空当前波（不算通关），方便快速看下一波。</summary>
        public void ForceClearWave()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] != null)
                {
                    _alive[i].Health.TryApplyDamage(9999, 0f);
                }
            }

            _queue.Clear();
        }
    }
}

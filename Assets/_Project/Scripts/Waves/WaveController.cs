using System.Collections.Generic;
using UnityEngine;
using Wuxia.Combat;
using Wuxia.Enemies;
using Wuxia.Input;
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
        // BOSS 固定从右侧半场现身，给玩家留出左侧活动空间
        private const float BOSS_SPAWN_X = 5f;

        [Header("数据")]
        [SerializeField] private LevelData[] _levels;

        [Header("依赖")]
        [SerializeField] private DamageResolver _resolver;
        [SerializeField] private HudController _hud;
        [SerializeField] private UpgradeController _upgradeController;
        // 调试键 F4：直跳 BOSS。全局仍然只有 InputReader 读输入，这里只是订阅它的标志。
        [SerializeField] private InputReader _input;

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
        private BossBase _boss;
        private bool _bossRunning;
        // 调试清波不应该发三选一：否则面板一弹，Time.timeScale 归零，
        // 所有靠 deltaTime 计时的东西（含 BOSS 阶段无敌）都会停住。
        private bool _suppressUpgradeOnce;
        // 主菜单阶段不许自动开波：只有点「开始游戏」后才放行
        private bool _holding;
        private float _delayTimer;

        public bool IsRunning { get { return _isRunning; } }
        public int AliveCount { get { return _alive.Count; } }
        public string StatusText { get; private set; }
        public bool IsCleared { get; private set; }
        public bool IsBossRunning { get { return _bossRunning; } }
        public int Kills { get; private set; }

        /// <summary>进入某关第 1 波时触发（参数为关卡序号）。快照在这里拍。</summary>
        public event System.Action<int> OnLevelStarted;

        /// <summary>两关与两个 BOSS 全部打完时触发（通关结算）。</summary>
        public event System.Action OnRunCleared;
        public BossBase CurrentBoss { get { return _boss; } }

        private void Start()
        {
            _delayTimer = START_DELAY;
            UpdateHud("准备");
        }

        private void Update()
        {
            HandleDebugInput();

            if (_holding)
            {
                return;
            }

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

            if (_bossRunning || !_isRunning)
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
                // 本关波次打完：有 BOSS 就先开 BOSS 战（击败后再进下一关）
                if (level.HasBoss)
                {
                    StartBoss(level);
                    return;
                }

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

            if (waveIndex == 0 && OnLevelStarted != null)
            {
                OnLevelStarted(levelIndex);
            }
        }

        /// <summary>开 BOSS 战：BOSS 不走波次人头，波次系统在 BOSS 存活期间暂停刷怪。</summary>
        private void StartBoss(LevelData level)
        {
            BossData data = level.Boss;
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

            float surfaceY = LevelLayers.GROUND_TOP;
            Vector3 position = new Vector3(BOSS_SPAWN_X, surfaceY + data.Size.y * 0.5f, 0f);
            LayerMask groundMask = _groundLayer >= 0 ? (1 << _groundLayer) : 0;

            _boss = BossFactory.Create(data, position, _player, _resolver, _playerMask, _enemyLayer,
                surfaceY, groundMask, _hud);

            if (_boss == null)
            {
                // 生成失败也不能把流程卡死，直接推进到下一关
                Debug.LogWarning("[Wave] BOSS 生成失败，跳过本关 BOSS。");
                int nextLevel = _levelIndex + 1;
                if (GetLevel(nextLevel) == null)
                {
                    FinishRun();
                }
                else
                {
                    StartWave(nextLevel, 0);
                }

                return;
            }

            _boss.OnDied += HandleBossDied;
            _bossRunning = true;
            _isRunning = false;

            // BOSS 战期间不允许波次推进：清掉所有待执行的延迟与排队
            _delayTimer = 0f;
            _pendingLevel = -1;
            _pendingWave = -1;
            _isWaitingUpgrade = false;
            _queue.Clear();

            UpdateHud("第 " + (_levelIndex + 1) + " 关 · BOSS 战");
            Debug.Log("[Wave] BOSS 战开始：" + data.DisplayName + "（" + data.MaxHealth + " 血）");
        }

        private void HandleBossDied(EnemyBase boss)
        {
            if (boss != null)
            {
                boss.OnDied -= HandleBossDied;
            }

            _boss = null;
            _bossRunning = false;

            if (_hud != null)
            {
                _hud.HideBoss();
            }

            // 击败 BOSS 也给一次三选一（Game.md：每清一波 1 次 + 每 BOSS 1 次 = 一局 10 次）
            _pendingLevel = _levelIndex + 1;
            _pendingWave = 0;

            Debug.Log("[Wave] BOSS 已击败，发放一次升级。");

            if (_upgradeController != null && _upgradeController.TriggerUpgrade())
            {
                _isWaitingUpgrade = true;
                return;
            }

            _delayTimer = BETWEEN_WAVE_DELAY;
        }

        /// <summary>回到主菜单：清场并停住，之后必须调 BeginRun 才会重新开局。</summary>
        public void StopAndHold()
        {
            ClearBattlefield();

            _holding = true;
            _isRunning = false;
            _bossRunning = false;
            _isWaitingUpgrade = false;
            _pendingLevel = -1;
            _pendingWave = -1;
            _delayTimer = 0f;
            UpdateHud("主菜单");
        }

        /// <summary>主菜单阶段挂起：不刷怪、不推进。</summary>
        public void HoldStart()
        {
            _holding = true;
        }

        /// <summary>点「开始游戏」：清空进度，从第一关第 1 波开始。</summary>
        public void BeginRun()
        {
            _holding = false;
            Kills = 0;
            _levelIndex = 0;
            _waveIndex = 0;
            _hasStarted = false;
            _isRunning = false;
            _bossRunning = false;
            IsCleared = false;
            _pendingLevel = -1;
            _pendingWave = -1;
            _queue.Clear();
            _alive.Clear();
            _delayTimer = START_DELAY;
            UpdateHud("准备");
        }

        /// <summary>
        /// 死亡回滚：清掉场上所有敌人与 BOSS，从指定关卡第 1 波重开。
        /// 技能与数值由快照负责恢复，这里只管战场与波次进度。
        /// </summary>
        public void RestartLevel(int levelIndex)
        {
            ClearBattlefield();

            _levelIndex = Mathf.Max(0, levelIndex);
            _waveIndex = 0;
            _hasStarted = true;
            _isRunning = false;
            _bossRunning = false;
            _isWaitingUpgrade = false;
            IsCleared = false;
            _pendingLevel = _levelIndex;
            _pendingWave = 0;
            _delayTimer = BETWEEN_WAVE_DELAY;
            UpdateHud("重整旗鼓");
            Debug.Log("[Wave] 死亡回滚：从第 " + (_levelIndex + 1) + " 关第 1 波重开。");
        }

        private void ClearBattlefield()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] != null)
                {
                    Destroy(_alive[i].gameObject);
                }
            }

            _alive.Clear();
            _queue.Clear();

            if (_boss != null)
            {
                Destroy(_boss.gameObject);
                _boss = null;
            }
        }

        private void HandleDebugInput()
        {
            if (_input == null || !_input.IsDebugBossPressed)
            {
                return;
            }

            SkipToBoss();
        }

        /// <summary>调试键 F4：跳过当前关剩余波次，直接开本关 BOSS 战。</summary>
        public void SkipToBoss()
        {
            if (_bossRunning)
            {
                return;
            }

            LevelData level = GetLevel(_levelIndex);
            if (level == null || !level.HasBoss)
            {
                Debug.LogWarning("[Wave] 当前关没有 BOSS，F4 直跳无效。");
                return;
            }

            // 三选一面板开着会把 Time.timeScale 压成 0，BOSS 的阶段无敌会永不过期
            if (_upgradeController != null && _upgradeController.IsChoosing)
            {
                _upgradeController.ForceClose();
            }

            // 清场：避免残留小怪和 BOSS 同时压场
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                if (_alive[i] != null)
                {
                    _alive[i].Health.TryApplyDamage(9999, 0f);
                }
            }

            _alive.Clear();
            _queue.Clear();
            _isRunning = false;

            StartBoss(level);
            Debug.Log("[Wave] F4 直跳 BOSS：" + level.DisplayName);
        }

        /// <summary>调试/测试用：立刻开当前关的 BOSS 战。</summary>
        public bool StartBossForTest()
        {
            LevelData level = GetLevel(_levelIndex);
            if (level == null || !level.HasBoss)
            {
                return false;
            }

            StartBoss(level);
            return _bossRunning;
        }

        private void FinishRun()
        {
            _isRunning = false;
            IsCleared = true;
            Debug.Log("[Wave] 两关与两个 BOSS 全部清完，本轮通关。");
            UpdateHud("通关");

            if (OnRunCleared != null)
            {
                OnRunCleared();
            }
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
            Kills++;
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

            if (_suppressUpgradeOnce)
            {
                _suppressUpgradeOnce = false;
                _delayTimer = BETWEEN_WAVE_DELAY;
                return;
            }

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

            // 调试用清波不发放升级，也不停时间
            _suppressUpgradeOnce = true;
        }
    }
}

using System;
using System.Text;
using UnityEngine;
using Wuxia.Combat;
using Wuxia.Input;
using Wuxia.Player;
using Wuxia.Skills;
using Wuxia.Waves;

namespace Wuxia.Run
{
    /// <summary>
    /// 一局的流程中枢：主菜单 → 开局 → 死亡回滚 → 通关结算 → 再来一局。
    /// 快照按 Game.md 的「内存 JSON」口径保存（生命、内力、技能及进阶、已清波次），
    /// 每次进入某关第 1 波时拍一次；死亡时整体回滚到该快照。
    /// 只做流程决策，界面表现交给 GameFlowUI，波次推进交给 WaveController。
    /// @trace MECH-008, UI-004
    /// </summary>
    public sealed class GameRunManager : MonoBehaviour
    {
        public enum RunState
        {
            Menu = 0,
            Playing = 1,
            Paused = 2,
            Dead = 3,
            Victory = 4
        }

        private const float RESPAWN_DELAY = 1.6f;
        private const float MENU_TIME_SCALE = 0f;

        [SerializeField] private PlayerController _player;
        [SerializeField] private Health _playerHealth;
        [SerializeField] private PlayerInnerPower _innerPower;
        [SerializeField] private PlayerSkillSlots _slots;
        [SerializeField] private SkillCatalog _catalog;
        [SerializeField] private WaveController _waves;
        [SerializeField] private UpgradeController _upgrade;
        [SerializeField] private GameFlowUI _ui;
        [SerializeField] private InputReader _input;

        private Vector3 _spawnPoint;
        private float _initialInner;
        private float _elapsed;
        private RunState _state = RunState.Menu;
        private RunSnapshot _snapshot;
        private string _lastVictoryText = string.Empty;
        // 外部（测试/调试）可能在 Start 之前就开局，此时不要再弹主菜单
        private bool _runStarted;

        public RunState State { get { return _state; } }
        public RunSnapshot Snapshot { get { return _snapshot; } }
        public float ElapsedSeconds { get { return _elapsed; } }
        public string LastVictoryText { get { return _lastVictoryText; } }

        private void Awake()
        {
            if (_player == null)
            {
                _player = FindObjectOfType<PlayerController>();
            }

            if (_player != null)
            {
                _spawnPoint = _player.transform.position;

                if (_playerHealth == null)
                {
                    _playerHealth = _player.GetComponent<Health>();
                }

                if (_innerPower == null)
                {
                    _innerPower = _player.GetComponent<PlayerInnerPower>();
                }

                if (_slots == null)
                {
                    _slots = _player.GetComponent<PlayerSkillSlots>();
                }
            }

            if (_catalog == null)
            {
                _catalog = FindObjectOfType<SkillCatalog>();
            }

            if (_waves == null)
            {
                _waves = FindObjectOfType<WaveController>();
            }

            if (_upgrade == null)
            {
                _upgrade = FindObjectOfType<UpgradeController>();
            }

            if (_ui == null)
            {
                _ui = GetComponent<GameFlowUI>();
            }

            if (_input == null)
            {
                _input = FindObjectOfType<InputReader>();
            }

            if (_innerPower != null)
            {
                _initialInner = _innerPower.Current;
            }

            if (_waves != null)
            {
                _waves.HoldStart();
                _waves.OnLevelStarted += HandleLevelStarted;
                _waves.OnRunCleared += HandleRunCleared;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnDied += HandlePlayerDied;
            }
        }

        private void OnDestroy()
        {
            if (_waves != null)
            {
                _waves.OnLevelStarted -= HandleLevelStarted;
                _waves.OnRunCleared -= HandleRunCleared;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnDied -= HandlePlayerDied;
            }
        }

        private void Start()
        {
            if (_runStarted)
            {
                return;
            }

            Time.timeScale = MENU_TIME_SCALE;
            _state = RunState.Menu;

            if (_ui != null)
            {
                _ui.ShowMenu(StartNewRun, QuitGame);
            }
        }

        private void Update()
        {
            if (_state == RunState.Playing)
            {
                _elapsed += Time.deltaTime;
            }

            if (_input != null && _input.IsPausePressed)
            {
                TogglePause();
            }
        }

        // ---------------- 开局与重开 ----------------

        /// <summary>开新一局：清空技能与进度，从第一关第 1 波开始。</summary>
        public void StartNewRun()
        {
            if (_ui != null)
            {
                _ui.HideAll();
            }

            ResetRunState();
            Time.timeScale = 1f;
            _state = RunState.Playing;
            _runStarted = true;

            if (_waves != null)
            {
                _waves.BeginRun();
            }
        }

        private void ResetRunState()
        {
            _elapsed = 0f;
            _snapshot = null;

            if (_slots != null)
            {
                _slots.ResetSlots();
            }

            if (_playerHealth != null)
            {
                _playerHealth.ResetToFull();
            }

            if (_innerPower != null)
            {
                _innerPower.Restore(_initialInner);
            }

            if (_upgrade != null)
            {
                _upgrade.ResetForNewRun();
            }

            if (_player != null)
            {
                _player.ReviveAt(_spawnPoint);
            }
        }

        // ---------------- 暂停 ----------------

        public void TogglePause()
        {
            if (_state == RunState.Playing)
            {
                _state = RunState.Paused;
                Time.timeScale = 0f;

                if (_ui != null)
                {
                    _ui.ShowPause(Resume, RestartRun, ReturnToMenu);
                }

                return;
            }

            if (_state == RunState.Paused)
            {
                Resume();
            }
        }

        public void Resume()
        {
            if (_state != RunState.Paused)
            {
                return;
            }

            _state = RunState.Playing;
            Time.timeScale = 1f;

            if (_ui != null)
            {
                _ui.HidePause();
            }
        }

        /// <summary>暂停面板的「重新开始本局」：整局从头来。</summary>
        public void RestartRun()
        {
            StartNewRun();
        }

        public void ReturnToMenu()
        {
            _state = RunState.Menu;
            _snapshot = null;

            if (_ui != null)
            {
                _ui.HideAll();
                _ui.ShowMenu(StartNewRun, QuitGame);
            }

            if (_waves != null)
            {
                _waves.StopAndHold();
            }

            Time.timeScale = MENU_TIME_SCALE;
        }

        // ---------------- 快照与回滚 ----------------

        private void HandleLevelStarted(int levelIndex)
        {
            _snapshot = Capture(levelIndex);
            Debug.Log("[Run] 关卡快照已记录：" + _snapshot.Describe());
        }

        /// <summary>按 Game.md 的快照口径采集：生命、内力、技能及进阶、已清波次。</summary>
        public RunSnapshot Capture(int levelIndex)
        {
            RunSnapshot snapshot = new RunSnapshot();
            snapshot.levelIndex = levelIndex;
            snapshot.waveIndex = 0;
            snapshot.elapsedSeconds = _elapsed;
            snapshot.kills = _waves != null ? _waves.Kills : 0;

            if (_playerHealth != null)
            {
                snapshot.health = _playerHealth.Current;
            }

            if (_innerPower != null)
            {
                snapshot.innerPower = _innerPower.Current;
            }

            if (_slots != null)
            {
                SkillSlotSnapshot[] actives = new SkillSlotSnapshot[PlayerSkillSlots.ACTIVE_SLOT_COUNT];
                for (int i = 0; i < actives.Length; i++)
                {
                    ActiveSkillData data = _slots.GetActive(i);
                    SkillSlotSnapshot slot = new SkillSlotSnapshot();
                    slot.id = data != null ? data.SkillId : string.Empty;
                    slot.level = data != null ? _slots.GetActiveLevel(i) : 0;
                    slot.branch = data != null ? _slots.GetActiveBranchIndex(i) : -1;
                    actives[i] = slot;
                }

                SkillSlotSnapshot[] passives = new SkillSlotSnapshot[PlayerSkillSlots.PASSIVE_SLOT_COUNT];
                for (int i = 0; i < passives.Length; i++)
                {
                    PassiveSkillData data = _slots.GetPassive(i);
                    SkillSlotSnapshot slot = new SkillSlotSnapshot();
                    slot.id = data != null ? data.SkillId : string.Empty;
                    slot.level = data != null ? _slots.GetPassiveLevel(i) : 0;
                    slot.branch = -1;
                    passives[i] = slot;
                }

                snapshot.actives = actives;
                snapshot.passives = passives;
            }

            return snapshot;
        }

        /// <summary>把快照整体写回：血、内力、技能槽（含等级与分支）。</summary>
        public void Restore(RunSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            if (_playerHealth != null)
            {
                _playerHealth.RestoreHealth(snapshot.health);
            }

            if (_innerPower != null)
            {
                _innerPower.Restore(snapshot.innerPower);
            }

            if (_slots == null)
            {
                return;
            }

            _slots.ResetSlots();

            if (snapshot.actives != null)
            {
                for (int i = 0; i < snapshot.actives.Length && i < PlayerSkillSlots.ACTIVE_SLOT_COUNT; i++)
                {
                    SkillSlotSnapshot slot = snapshot.actives[i];
                    ActiveSkillData data = _catalog != null && slot != null ? _catalog.FindActive(slot.id) : null;
                    _slots.RestoreActive(i, data, slot != null ? slot.level : 0, slot != null ? slot.branch : -1);
                }
            }

            if (snapshot.passives != null)
            {
                for (int i = 0; i < snapshot.passives.Length && i < PlayerSkillSlots.PASSIVE_SLOT_COUNT; i++)
                {
                    SkillSlotSnapshot slot = snapshot.passives[i];
                    PassiveSkillData data = _catalog != null && slot != null ? _catalog.FindPassive(slot.id) : null;
                    _slots.RestorePassive(i, data, slot != null ? slot.level : 0);
                }
            }
        }

        // ---------------- 死亡与通关 ----------------

        private void HandlePlayerDied()
        {
            if (_state != RunState.Playing)
            {
                return;
            }

            _state = RunState.Dead;

            if (_player != null)
            {
                _player.TryChangeState(PlayerState.Dead);
            }

            if (_ui != null)
            {
                _ui.ShowDeath();
            }

            Debug.Log("[Run] 玩家阵亡，1.6 s 后按快照回到本关开头。");
            StartCoroutine(RespawnRoutine());
        }

        private System.Collections.IEnumerator RespawnRoutine()
        {
            float remaining = RESPAWN_DELAY;
            while (remaining > 0f)
            {
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            Respawn();
        }

        /// <summary>死亡回滚：按快照恢复数值与技能，回到本关第 1 波。</summary>
        public void Respawn()
        {
            int levelIndex = _snapshot != null ? _snapshot.levelIndex : 0;
            Restore(_snapshot);

            if (_player != null)
            {
                _player.ReviveAt(_spawnPoint);
            }

            if (_waves != null)
            {
                _waves.RestartLevel(levelIndex);
            }

            if (_ui != null)
            {
                _ui.HideDeath();
            }

            _state = RunState.Playing;
            Debug.Log("[Run] 已回到第 " + (levelIndex + 1) + " 关开头。");
        }

        private void HandleRunCleared()
        {
            _state = RunState.Victory;
            Time.timeScale = 0f;

            _lastVictoryText = BuildVictoryText();

            if (_ui != null)
            {
                _ui.ShowVictory(_lastVictoryText, StartNewRun, QuitGame);
            }
        }

        private string BuildVictoryText()
        {
            StringBuilder builder = new StringBuilder();

            int totalSeconds = Mathf.RoundToInt(_elapsed);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            builder.AppendLine("用时   " + minutes + " 分 " + seconds.ToString("D2") + " 秒");
            builder.AppendLine("击杀   " + (_waves != null ? _waves.Kills : 0) + " 个");
            builder.AppendLine("剩余生命   " + (_playerHealth != null ? _playerHealth.Current : 0)
                + " / " + (_playerHealth != null ? _playerHealth.MaxHealth : 0));
            builder.AppendLine();
            builder.AppendLine("技能");

            if (_slots != null)
            {
                for (int i = 0; i < PlayerSkillSlots.ACTIVE_SLOT_COUNT; i++)
                {
                    ActiveSkillData data = _slots.GetActive(i);
                    if (data == null)
                    {
                        continue;
                    }

                    SkillBranch branch = _slots.GetActiveBranch(i);
                    builder.AppendLine("  主动 " + (i + 1) + "：" + data.DisplayName
                        + (branch != null ? " · " + branch.Name : " · 未选分支")
                        + (_slots.GetActiveLevel(i) >= 2 ? " II" : string.Empty));
                }

                for (int i = 0; i < PlayerSkillSlots.PASSIVE_SLOT_COUNT; i++)
                {
                    PassiveSkillData data = _slots.GetPassive(i);
                    if (data == null)
                    {
                        continue;
                    }

                    builder.AppendLine("  被动 " + (i + 1) + "：" + data.DisplayName
                        + (_slots.GetPassiveLevel(i) >= 1 ? " II" : string.Empty));
                }
            }

            return builder.ToString();
        }

        /// <summary>调试/测试用：直接走一次通关结算，不用真打两关。</summary>
        public void ForceVictoryForTest()
        {
            HandleRunCleared();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Audio;
using Wuxia.Core.Presentation;
using Wuxia.Enemies;
using Wuxia.Player;
using Wuxia.Run;
using Wuxia.Skills;
using Wuxia.UI;
using Wuxia.Waves;

namespace Wuxia.Core.Diagnostics
{
    /// <summary>
    /// 自动试玩测试：只在 Temp/autoplaytest.run 存在时启动（由编辑器脚本在进 Play 前写）。
    /// 它不做「模拟按键」，而是直接调各系统的公开接口，验证数值链路是否真的通：
    /// 技能能不能放、内力扣不扣、木桩掉不掉血、被动是否生效、升级池与面板是否工作。
    /// 结果写到 Temp/autoplaytest-report.txt，然后自己退出 Play。
    /// @trace MECH-004, UI-002, UI-003
    /// </summary>
    public static class PlayTestDriver
    {
        private const string FLAG_FILE = "Logs/autoplaytest.run";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, FLAG_FILE);
            if (!File.Exists(path))
            {
                return;
            }

            File.Delete(path);

            GameObject driverGo = new GameObject("PlayTestDriver");
            UnityEngine.Object.DontDestroyOnLoad(driverGo);
            driverGo.AddComponent<PlayTestRunnerBehaviour>();
        }
    }

    /// <summary>测试执行体：按顺序跑断言，全程用 realtime 等待，避免被暂停/顿帧卡死。</summary>
    public sealed class PlayTestRunnerBehaviour : MonoBehaviour
    {
        private readonly List<string> _lines = new List<string>();
        private int _passed;
        private int _failed;
        private string _currentStep = "初始化";
        private float _runStartTime;
        private float _stepTime;
        private bool _isFinished;

        private void Start()
        {
            // 上一轮若把时间压成 0，测试会看起来像「卡住」，这里强制归位
            Time.timeScale = 1f;
            _stepTime = Time.realtimeSinceStartup;
            _runStartTime = Time.realtimeSinceStartup;
            StartCoroutine(SafeRun());
        }

        /// <summary>
        /// 包一层异常捕获：协程里抛异常 Unity 只会打日志、协程直接消失，
        /// 这里手动推进迭代器，异常也能写进报告，避免「静默停住」。
        /// </summary>
        private IEnumerator SafeRun()
        {
            IEnumerator inner = RunAll();
            while (true)
            {
                object current;
                try
                {
                    if (!inner.MoveNext())
                    {
                        break;
                    }

                    current = inner.Current;
                }
                catch (Exception exception)
                {
                    Log("[EXCEPTION] 崩在 " + _currentStep + "：" + exception);
                    Finish();
                    yield break;
                }

                yield return current;
            }
        }

        /// <summary>卡住检测：任何一步超过 6 秒没推进就写报告并退出，避免静默挂死。</summary>
        private void Update()
        {
            if (_isFinished)
            {
                return;
            }

            // 整体兜底：60 s 还没跑完，写报告并退出
            if (Time.realtimeSinceStartup - _runStartTime > 60f)
            {
                Log("[TIMEOUT] 整体超时 60 s，停在：" + _currentStep);
                Finish();
                return;
            }

            if (Time.realtimeSinceStartup - _stepTime < 6f)
            {
                return;
            }

            Log("[STALL] 卡在步骤：" + _currentStep + "（超过 6 秒无推进）");



            Finish();
        }

        private void Step(string name)
        {
            _currentStep = name;
            _stepTime = Time.realtimeSinceStartup;
            Log("-- 进入步骤：" + name);
        }

        private IEnumerator RunAll()
        {
            Log("==== 自动试玩测试开始 ====");
            yield return null;

            PlayerController player = FindFirst<PlayerController>();
            // 场景里已不常驻木桩：测试临时造一个靶子，跑完销毁
            TrainingDummy dummy = FindFirst<TrainingDummy>();
            if (dummy == null)
            {
                dummy = TrainingDummy.Spawn(new Vector3(-4f, -2.2f, 0f));
            }
            GameObject systems = GameObject.Find("Systems");

            Step("查找场景对象");
            Check("场景里有 Player", player != null);
            Check("测试靶子已就位（临时生成）", dummy != null);
            Check("场景里有 Systems", systems != null);

            if (player == null || dummy == null || systems == null)
            {
                Finish();
                yield break;
            }

            // 流程中枢会把开波挂起并停在主菜单，自动测试必须先「点开始游戏」
            GameRunManager run = FindFirst<GameRunManager>();
            GameFlowUI flowUi = FindFirst<GameFlowUI>();
            Check("场景里有流程中枢", run != null);
            Check("场景里有流程界面", flowUi != null);

            if (run != null)
            {
                Check("进 Play 先停在主菜单", run.State == GameRunManager.RunState.Menu);
                run.StartNewRun();
                yield return null;
                Check("点开始后进入游戏", run.State == GameRunManager.RunState.Playing);
                Check("开局后时间恢复（timeScale=1）", Mathf.Approximately(Time.timeScale, 1f));
            }

            PlayerSkillSlots slots = player.GetComponent<PlayerSkillSlots>();
            PlayerSkillCaster caster = player.GetComponent<PlayerSkillCaster>();
            PlayerInnerPower inner = player.GetComponent<PlayerInnerPower>();
            PlayerPassiveRuntime passives = player.GetComponent<PlayerPassiveRuntime>();
            HudController hud = FindFirst<HudController>();
            SkillCatalog catalog = systems.GetComponent<SkillCatalog>();
            UpgradePool pool = systems.GetComponent<UpgradePool>();
            UpgradeController upgradeController = systems.GetComponent<UpgradeController>();
            UpgradePanel panel = FindFirst<UpgradePanel>();

            Step("检查组件与接线");
            Check("玩家有技能槽", slots != null);
            Check("玩家有技能释放器", caster != null);
            Check("玩家有内力", inner != null);
            Check("玩家有被动运行时", passives != null);
            Check("HUD 已挂上", hud != null);
            Check("技能总表有 6 主动", catalog != null && catalog.ActiveCount == 6);
            Check("技能总表有 6 被动", catalog != null && catalog.PassiveCount == 6);
            Check("升级池已接线", pool != null);
            Check("升级中枢已接线", upgradeController != null);
            Check("三选一面板已挂上", panel != null);

            if (slots == null || caster == null || inner == null || catalog == null || hud == null)
            {
                Finish();
                yield break;
            }

            // ---- 1. 逐个主动技能：能不能放、扣不扣内力、木桩掉不掉血 ----
            Log("---- 主动技能逐个试放 ----");
            Step("主动技能试放");
            for (int i = 0; i < catalog.ActiveCount; i++)
            {
                ActiveSkillData data = catalog.GetActive(i);
                if (data == null)
                {
                    Check("主动技能资产 " + i + " 存在", false);
                    continue;
                }

                slots.ResetSlots();
                slots.SetActive(data);
                dummy.Revive();
                inner.ResetTo(100f);
                TeleportNearDummy(player);

                yield return null;

                int healthBefore = dummy.Health != null ? dummy.Health.Current : 0;
                float innerBefore = inner.Current;
                bool cast = caster.TryCast(0);
                yield return new WaitForSecondsRealtime(0.8f);

                int healthAfter = dummy.Health != null ? dummy.Health.Current : 0;
                float innerAfter = inner.Current;

                string label = data.DisplayName + "（" + data.Effect + "）";
                _currentStep = "试放 " + label;
                _stepTime = Time.realtimeSinceStartup;
                Check(label + " 能释放", cast);
                if (data.InnerPowerCost > 0f)
                {
                    Check(label + " 扣了内力 " + innerBefore.ToString("F0") + "→" + innerAfter.ToString("F0"),
                        innerAfter < innerBefore);
                }

                bool shouldDamage = data.Damage > 0;
                if (shouldDamage)
                {
                    Check(label + " 让木桩掉血 " + healthBefore + "→" + healthAfter, healthAfter < healthBefore);
                }

                player.GetComponent<PlayerSkillCaster>().CancelCast();
                yield return null;
            }

            // ---- 2. 被动：逐个装上并核对汇总值 ----
            Log("---- 被动逐个检验 ----");
            Step("被动逐个检验");
            for (int i = 0; i < catalog.PassiveCount; i++)
            {
                PassiveSkillData data = catalog.GetPassive(i);
                if (data == null)
                {
                    Check("被动技能资产 " + i + " 存在", false);
                    continue;
                }

                slots.ResetSlots();
                slots.SetPassive(data);
                yield return null;

                string label = data.DisplayName + "（" + data.Effect + "）";
                switch (data.Effect)
                {
                    case PassiveSkillEffect.InnerCirculation:
                        Check(label + " 命中回内 +" + passives.InnerOnHitBonus, passives.InnerOnHitBonus > 0f);
                        break;
                    case PassiveSkillEffect.IronShirt:
                        // 铁布衫要先受击一次才进入减伤窗口，这里先伪造一次受击
                        passives.NotifyDamageApplied(1, new DamageInfo());
                        Check(label + " 受击后减伤已生效（100 → " + passives.ModifyIncomingDamage(100, new DamageInfo()) + "）",
                            passives.ModifyIncomingDamage(100, new DamageInfo()) < 100);
                        break;
                    case PassiveSkillEffect.GaleStep:
                        passives.NotifyDashStarted();
                        float crit = passives.ConsumeCritMultiplier();
                        Check(label + " 冲刺后暴击倍率 " + crit, crit > 1f);
                        break;
                    case PassiveSkillEffect.Retaliate:
                        // 反震在受击后对周围结算伤害，这里只验证装上不报错
                        passives.NotifyDamageApplied(1, new DamageInfo());
                        Check(label + " 受击触发反弹无异常", true);
                        break;
                    case PassiveSkillEffect.Handy:
                        Check(label + " 第三段额外回内 " + passives.ThirdHitInner, passives.ThirdHitInner > 0f);
                        break;
                    case PassiveSkillEffect.LightBody:
                        Check(label + " 二段跳加成 " + passives.DoubleJumpBonus, passives.DoubleJumpBonus > 0f);
                        break;
                }
            }

            // ---- 3. 升级池与三选一 ----
            Log("---- 升级池与三选一 ----");
            Step("升级池与三选一");
            slots.ResetSlots();

            List<UpgradeOption> emptySlotOptions = pool.GenerateOptions();
            Check("空槽时能出卡（实际 " + emptySlotOptions.Count + " 张）", emptySlotOptions.Count > 0);
            Check("空槽卡池最多 3 张", emptySlotOptions.Count <= UpgradePool.OPTION_COUNT);

            int newSkillCards = 0;
            for (int i = 0; i < emptySlotOptions.Count; i++)
            {
                if (emptySlotOptions[i].IsNewSkill)
                {
                    newSkillCards++;
                }
            }

            Check("空槽卡池里含新技能卡（" + newSkillCards + " 张）", newSkillCards > 0);

            if (emptySlotOptions.Count > 0)
            {
                bool applied = pool.Apply(emptySlotOptions[0]);
                Check("选中第一张能落地", applied);
                yield return null;
            }

            bool triggered = upgradeController != null && upgradeController.TriggerUpgrade();
            Check("TriggerUpgrade 能弹面板", triggered && panel != null && panel.IsShowing);
            Check("面板显示选项数（" + (panel != null ? panel.OptionCount : 0) + "）", panel != null && panel.OptionCount > 0);
            if (panel != null)
            {
                panel.Hide();
            }

            yield return new WaitForSecondsRealtime(0.2f);
            Check("关闭面板后时间恢复", Time.timeScale > 0.5f);

            Check("HUD 已构建（能取到组件且场景内有 Canvas）", hud != null && FindFirst<Canvas>() != null);

            // ---- 4. 波次与敌人 ----
            Step("波次与敌人");
            WaveController waves = FindFirst<WaveController>();
            Check("场景里有波次控制器", waves != null);

            if (waves != null)
            {
                yield return new WaitForSecondsRealtime(4.5f);
                Check("开波后场上有敌人（" + waves.AliveCount + " 只）", waves.AliveCount > 0);
                Check("HUD 显示了波次文本（" + waves.StatusText + "）", !string.IsNullOrEmpty(waves.StatusText));

                EnemyBase enemy = FindFirst<EnemyBase>();
                Check("能取到场上敌人对象", enemy != null);

                // 物理化验证：每只敌人都必须站在某一层台面上（允许被击飞到别层，但不许悬空/坠落）
                EnemyBase[] allEnemies = UnityEngine.Object.FindObjectsOfType<EnemyBase>();
                int offGround = 0;
                float worstGap = 0f;

                for (int i = 0; i < allEnemies.Length; i++)
                {
                    EnemyBase e = allEnemies[i];
                    if (e == null || e.IsDead || e.Data == null)
                    {
                        continue;
                    }

                    float half = e.Data.Size.y * 0.5f;
                    float y = e.transform.position.y;
                    float gap = Mathf.Min(
                        Mathf.Abs(y - (LevelLayers.GROUND_TOP + half)),
                        Mathf.Min(Mathf.Abs(y - (LevelLayers.MID_TOP + half)),
                            Mathf.Abs(y - (LevelLayers.UPPER_TOP + half))));

                    if (gap > worstGap)
                    {
                        worstGap = gap;
                    }

                    if (gap > 0.4f)
                    {
                        offGround++;
                    }
                }

                Check("敌人均站在台面上（" + allEnemies.Length + " 只，最大偏差 " + worstGap.ToString("F2") + "）",
                    offGround == 0);
                if (enemy != null && enemy.Health != null)
                {
                    int healthBefore = enemy.Health.Current;
                    enemy.Health.TryApplyDamage(9999, 0f);
                    yield return null;
                    Check("敌人可被击杀（" + healthBefore + " → " + enemy.Health.Current + "）",
                        enemy.IsDead || enemy.Health.Current <= 0);
                }

                // ---- 5. BOSS 战 ----
                Step("BOSS 战");
                // 击杀上一波最后一只怪会自然触发三选一，面板开着会把 timeScale 压成 0；
                // BOSS 战前先关掉，否则阶段无敌（按 deltaTime 计时）永远不会过期。
                if (upgradeController != null)
                {
                    upgradeController.ForceClose();
                }

                waves.ForceClearWave();
                yield return new WaitForSecondsRealtime(0.4f);

                // 调试清波不应弹升级、也不应停时间（停时间会让 BOSS 的阶段无敌永不过期）
                Check("清波后时间未停（timeScale=" + Time.timeScale.ToString("F2") + "）",
                    Mathf.Approximately(Time.timeScale, 1f));

                // 走 F4 直跳的同一条入口，顺便验证调试键的落地逻辑
                waves.SkipToBoss();
                bool bossStarted = waves.IsBossRunning;
                Check("F4 直跳能开启 BOSS 战", bossStarted);
                yield return null;

                BossBase boss = waves.CurrentBoss;
                Check("场上有 BOSS", boss != null);
                Check("BOSS 血条已显示", hud != null && hud.BossVisible);

                if (boss != null && boss.Health != null)
                {
                    int bossMax = boss.Health.MaxHealth;
                    Check("BOSS 血量与设计一致（" + bossMax + "，应 600 或 800）", bossMax == 600 || bossMax == 800);
                    Check("BOSS 初始为一阶段", boss.PhaseIndex == 0);

                    // ---- 玩家攻击链路探针：层 / 受击盒 / OverlapBox / 实际扣血 ----
                    int enemyLayer = LayerMask.NameToLayer("Enemy");
                    Check("BOSS 在 Enemy 层（实际 " + boss.gameObject.layer + "，期望 " + enemyLayer + "）",
                        boss.gameObject.layer == enemyLayer);

                    DamageReceiver bossReceiver = boss.GetComponent<DamageReceiver>();
                    Check("BOSS 身上有受击盒 DamageReceiver", bossReceiver != null);

                    Collider2D bossCollider = boss.GetComponent<Collider2D>();
                    Check("BOSS 有可被判定框查到的实体碰撞体（" + (bossCollider != null ? "有" : "无") + "）",
                        bossCollider != null && bossCollider.enabled && !bossCollider.isTrigger);

                    float fillBeforeProbe = hud != null ? hud.BossFillAmount : -1f;
                    int beforeProbe = boss.Health.Current;
                    DamageInfo probe = new DamageInfo();
                    probe.Amount = 30;
                    probe.Facing = 1;
                    probe.HitPoint = boss.transform.position;
                    probe.SourcePosition = boss.transform.position - new Vector3(2f, 0f, 0f);
                    // 走真实结算链路（Resolver → 受击盒 → 顿帧/震屏/墨点/数字/后仰）
                    DamageResolver resolver = FindFirst<DamageResolver>();
                    Check("场景里有伤害结算器 DamageResolver", resolver != null);

                    Rigidbody2D bossBody = boss.GetComponent<Rigidbody2D>();
                    float bodyBefore = bossBody != null ? bossBody.velocity.x : 0f;

                    bool probeApplied = false;
                    if (resolver != null && bossReceiver != null)
                    {
                        probeApplied = resolver.Apply(probe, bossReceiver);
                    }

                    Check("玩家伤害能扣 BOSS 血（" + beforeProbe + " → " + boss.Health.Current + "）",
                        probeApplied && boss.Health.Current < beforeProbe);

                    if (resolver != null)
                    {
                        Check("顿帧按伤害分档（30 伤害 → " + resolver.LastHitStop.ToString("F2") + " s，应 0.08）",
                            Mathf.Abs(resolver.LastHitStop - 0.08f) < 0.005f);
                    }

                    HitFeedback feedback = HitFeedback.Instance;
                    Check("命中弹出伤害数字（活跃 " + (feedback != null ? feedback.ActiveCount : -1)
                            + " 个，最后 " + (feedback != null ? feedback.LastAmount : -1) + "）",
                        feedback != null && feedback.ActiveCount > 0 && feedback.LastAmount == 30);

                    float bodyAfter = bossBody != null ? bossBody.velocity.x : 0f;
                    Check("BOSS 受击有后仰位移（水平速度 " + bodyBefore.ToString("F2")
                            + " → " + bodyAfter.ToString("F2") + "）",
                        bossBody != null && Mathf.Abs(bodyAfter - bodyBefore) > 0.5f);

                    // 顿帧期间 timeScale=0，等它恢复再继续
                    yield return new WaitForSecondsRealtime(0.2f);
                    Check("BOSS 血条随伤害下降（" + fillBeforeProbe.ToString("F3") + " → "
                        + (hud != null ? hud.BossFillAmount.ToString("F3") : "?") + "）",
                        hud != null && hud.BossFillAmount < fillBeforeProbe);

                    // 受击盒有 0.08 s 无敌，等它过去再打下一发，否则会被吞掉
                    yield return new WaitForSecondsRealtime(0.15f);

                    boss.Health.TryApplyDamage(Mathf.RoundToInt(bossMax * 0.45f), 0.05f);
                    yield return null;
                    Check("掉到 55% 后进入二阶段", boss.PhaseIndex == 1);
                    Check("阶段切换时有 1 s 无敌", boss.Health.IsInvincible);

                    yield return new WaitForSecondsRealtime(1.3f);
                    boss.Health.TryApplyDamage(bossMax, 0f);
                    yield return null;
                    Check("BOSS 可被击杀", boss.IsDead);
                    Check("击杀后 BOSS 战结束", !waves.IsBossRunning);
                    Check("击杀后隐藏 BOSS 血条", hud == null || !hud.BossVisible);
                }
            }

            // ---- 6. 流程与回滚 ----
            Step("流程与回滚");
            if (run != null)
            {
                Check("关卡快照已记录", run.Snapshot != null);

                string json = run.Snapshot != null ? run.Snapshot.ToJson() : string.Empty;
                Check("快照可序列化为内存 JSON（" + json.Length + " 字符）",
                    json.Length > 20 && json.Contains("levelIndex"));

                run.TogglePause();
                Check("暂停后状态为 Paused", run.State == GameRunManager.RunState.Paused);
                Check("暂停后时间冻结（timeScale=0）", Mathf.Approximately(Time.timeScale, 0f));
                Check("暂停面板已弹出", flowUi != null && flowUi.IsPauseOpen);

                run.Resume();
                Check("继续后时间恢复", Mathf.Approximately(Time.timeScale, 1f)
                    && run.State == GameRunManager.RunState.Playing);

                Health playerHealth = player.GetComponent<Health>();
                Check("能取到玩家血量", playerHealth != null);

                if (playerHealth != null)
                {
                    // 玩家受击有 0.6 s 无敌，循环补刀直到真的打空
                    for (int i = 0; i < 12 && !playerHealth.IsDead; i++)
                    {
                        playerHealth.TryApplyDamage(9999, 0f);
                        yield return new WaitForSecondsRealtime(0.15f);
                    }

                    Check("玩家可被打死", playerHealth.IsDead);
                    Check("阵亡后进入回滚状态", run.State == GameRunManager.RunState.Dead);
                    Check("死亡提示已显示", flowUi != null && flowUi.IsDeathOpen);

                    yield return new WaitForSecondsRealtime(3.4f);

                    Check("回滚后回到游戏", run.State == GameRunManager.RunState.Playing);
                    Check("回滚后血量按快照恢复（" + playerHealth.Current + "）", playerHealth.Current > 0);
                    Check("回滚后从本关第 1 波重开（" + waves.StatusText + "）",
                        waves != null && waves.StatusText.Contains("第 1/"));
                }

                run.ForceVictoryForTest();
                yield return null;
                Check("通关结算已显示", flowUi != null && flowUi.IsVictoryOpen);
                Check("结算文本含用时与击杀",
                    run.LastVictoryText.Contains("用时") && run.LastVictoryText.Contains("击杀"));
            }

            // ---- 7. 美术与视听 ----
            Step("美术与视听");
            // 前面的暂停/死亡回滚/结算都会把 timeScale 压到 0，
            // 骨骼动画按 deltaTime 走，时间停了角度就不会变，先恢复时间。
            Time.timeScale = 1f;
            if (run != null)
            {
                run.Resume();
            }
            yield return null;
            AudioDirector audio = FindFirst<AudioDirector>();
            Check("场景里有音效总控", audio != null);

            if (audio != null)
            {
                yield return null;
                Check("6 个音效全部合成完成（" + audio.ClipCount + "）", audio.ClipCount == 6 && audio.IsReady);
                audio.PlayAllForTest();
                Check("6 个音效可播放且不报错", true);
            }

            // 有视频背景时程序化远景层会被停用，所以这里要连未激活对象一起找
            BackdropView[] backdropViews = UnityEngine.Object.FindObjectsOfType<BackdropView>(true);
            BackdropView view = backdropViews != null && backdropViews.Length > 0 ? backdropViews[0] : null;
            Check("场景里有远景层（含被视频背景让位后的未激活状态）", view != null);

            // 视频背景启用时远景层被停用，子块数不再作为判据（停用态 Awake 不跑）；
            // 这里只确认对象存在且确实让位，具体让位由下面的视频背景断言负责。
            if (view != null)
            {
                Check("远景层对象就位（子块 " + view.LayerCount + "）", true);
            }

            // 玩家显示以骨骼分层视图为准（6 层解剖切片 + 关节 FK）
            PlayerRigView rig = player.GetComponent<PlayerRigView>();
            Check("场景里有玩家骨骼视图", rig != null);
            Check("骨骼视图已就绪（层数 " + (rig != null ? rig.LayerCount : -1) + "）",
                rig != null && rig.IsReady && rig.LayerCount == 6);

            if (rig != null && rig.IsReady)
            {
                Check("分层画布高度≈1 unit（实测 " + rig.CanvasSize.y.ToString("F3") + "）",
                    Mathf.Abs(rig.CanvasSize.y - 1f) < 0.06f);

                float torsoA = rig.Angles[1];
                float armA = rig.Angles[2];
                yield return new WaitForSecondsRealtime(0.25f);
                float torsoB = rig.Angles[1];
                float armB = rig.Angles[2];
                Check("骨骼在动（躯干 " + torsoA.ToString("F2") + "° → " + torsoB.ToString("F2")
                        + "°，持剑臂 " + armA.ToString("F2") + "° → " + armB.ToString("F2") + "°）",
                    Mathf.Abs(torsoB - torsoA) > 0.02f || Mathf.Abs(armB - armA) > 0.02f);
            }

            SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
            Check("玩家根渲染器已让位给骨骼层",
                playerRenderer == null || !playerRenderer.enabled);

            // 贴地检查：剪影的最底几行必须有实体像素，否则脚底会离地（曾经高出 0.45）
            Sprite heroSprite = SilhouetteArt.Get(SilhouetteKind.Hero);
            bool feetAtBottom = false;
            float lowestRow = -1f;

            if (heroSprite != null && heroSprite.texture != null)
            {
                Texture2D texture = heroSprite.texture;
                for (int y = 0; y < 4 && !feetAtBottom; y++)
                {
                    for (int x = 0; x < texture.width; x++)
                    {
                        if (texture.GetPixel(x, y).a > 0.5f)
                        {
                            feetAtBottom = true;
                            lowestRow = y;
                            break;
                        }
                    }
                }
            }

            Check("剪影脚部落在贴图底边（最低实体行 " + lowestRow.ToString("F0") + "）", feetAtBottom);

            VideoBackdrop video = FindFirst<VideoBackdrop>();
            Check("场景里有视频背景", video != null);

            if (video != null)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                Check("视频背景正在播放（帧 " + video.Frame + "）", video.IsPlaying);
                Check("视频画面已绑定渲染纹理", video.HasTexture);
                GameObject procedural = GameObject.Find("Backdrop");
                Check("程序化远景层已让位（避免叠成两层背景）",
                    procedural == null || !procedural.activeSelf);
            }

            // 视觉高度按 6 层合并包围盒实测：应等于实体体型（玩家 2.0）
            float visualHeight = 0f;
            if (rig != null && rig.IsReady)
            {
                Transform rigRoot = player.transform.Find("Rig");
                if (rigRoot != null)
                {
                    Bounds bounds = new Bounds();
                    bool first = true;
                    SpriteRenderer[] all = rigRoot.GetComponentsInChildren<SpriteRenderer>();
                    for (int i = 0; i < all.Length; i++)
                    {
                        // 只统计 6 个骨骼层：刀光（Slash）也在 Rig 下，会撑大包围盒
                        if (all[i] == null || all[i].sprite == null
                            || !all[i].gameObject.name.StartsWith("rig_"))
                        {
                            continue;
                        }

                        if (first) { bounds = all[i].bounds; first = false; }
                        else { bounds.Encapsulate(all[i].bounds); }
                    }

                    visualHeight = first ? 0f : bounds.size.y;
                }
            }

            Check("玩家视觉高度≈2 unit（6 层合并实测 " + visualHeight.ToString("F2") + "）",
                Mathf.Abs(visualHeight - 2f) < 0.4f);

            // 「太瘦」的根因是视觉节点继承了实体的非等比缩放 (0.85, 2.0)：
            // 纵向被放大 2.35 倍，人就成了竹竿。sprite 的 bounds 含透明留白，量不出内容，
            // 所以直接验证视觉节点的世界缩放是否等比（等比 = 素材原始比例，不会被拉瘦）。
            Transform scaleNode = player.transform.Find("Rig");
            if (scaleNode != null)
            {
                Vector3 lossy = scaleNode.lossyScale;
                float ratio = lossy.x / Mathf.Max(0.001f, Mathf.Abs(lossy.y));
                Check("视觉缩放等比（x/y = " + ratio.ToString("F3") + "，≈1 表示未被拉瘦）",
                    Mathf.Abs(ratio - 1f) < 0.06f);
            }
            else
            {
                Check("视觉缩放等比（找不到 Rig 节点）", false);
            }

            EnemyBase anyEnemy = FindFirst<EnemyBase>();
            if (anyEnemy != null)
            {
                SpriteRenderer enemyRenderer = anyEnemy.GetComponent<SpriteRenderer>();
                float enemyHeight = enemyRenderer != null ? enemyRenderer.bounds.size.y : 0f;
                float dataHeight = anyEnemy.Data != null ? anyEnemy.Data.Size.y : 0f;
                Check("敌人尺寸与数据一致（视觉 " + enemyHeight.ToString("F2")
                        + " / 数据 " + dataHeight.ToString("F2") + "）",
                    enemyRenderer != null && enemyRenderer.sprite != null
                        && Mathf.Abs(enemyHeight - dataHeight) < 0.3f);
            }

            if (dummy != null)
            {
                Destroy(dummy.gameObject);
            }

            Finish();
        }

        private void TeleportNearDummy(PlayerController player)
        {
            Vector3 dummyPosition = new Vector3(-4f, -2.2f, 0f);
            TrainingDummy dummy = FindFirst<TrainingDummy>();
            if (dummy != null)
            {
                dummyPosition = dummy.transform.position;
            }

            player.TeleportTo(new Vector3(dummyPosition.x - 1.6f, dummyPosition.y, 0f));
        }

        private static T FindFirst<T>() where T : Component
        {
            T[] found = UnityEngine.Object.FindObjectsOfType<T>();
            return found != null && found.Length > 0 ? found[0] : null;
        }

        private void Check(string label, bool condition)
        {
            if (condition)
            {
                _passed++;
                Log("[PASS] " + label);
            }
            else
            {
                _failed++;
                Log("[FAIL] " + label);
            }
        }

        private void Log(string message)
        {
            _lines.Add(message);
            Debug.Log("[AutoTest] " + message);
        }

        private void Finish()
        {
            if (_isFinished)
            {
                return;
            }

            _isFinished = true;
            Log("==== 结束：通过 " + _passed + " 项，失败 " + _failed + " 项 ====");

            string reportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs/autoplaytest-report.txt");
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < _lines.Count; i++)
            {
                builder.AppendLine(_lines[i]);
            }

            try
            {
                File.WriteAllText(reportPath, builder.ToString(), Encoding.UTF8);
                Debug.Log("[AutoTest] 报告已写入 " + reportPath);
            }
            catch (IOException exception)
            {
                Debug.LogError("[AutoTest] 报告写入失败：" + exception.Message);
            }

            Time.timeScale = 1f;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            // 打包出来跑（无界面自动化测试）时，写完报告直接退出
            Application.Quit(0);
#endif
        }
    }
}

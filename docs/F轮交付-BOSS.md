# F 轮交付 · BOSS（竹影刀君 / 山门剑尊）

交付时间：2026-12-12
存档：提交见 `git log`，标签 `save-009`
验证：静态自检 **72 项全过**、运行时断言 **65 项全过**（气条按锚点宽度收缩已实测）、编译 **0 error CS**、工程自检 **0 错误 0 警告**（需求覆盖率 15/15）

---

## 一、这轮做了什么

| Game.md 条目 | 落地情况 |
|---|---|
| BOSS 基类（阶段切换框架） | `BossBase`：三阶段（60% / 25%）、切换 1 s 无敌 + 震屏 + 血条提示、招式调度、召唤与分身统一管理、死亡清理战场 |
| 竹影刀君 | `BambooBladeBoss`：三连斩、突进斩、旋风斩、召唤刀客 ×2、刀气 |
| 山门剑尊 | `MountainSwordBoss`：剑气三连、瞬移突刺、剑阵、分身 ×2、剑雨、狂暴连刺 |
| BOSS 血条与阶段提示 | `HudController` 顶部大血条 + 名字 + 阶段文字，随血量事件更新 |

### 新增文件

| 类型 | 文件 |
|---|---|
| 数据 | `Enemies/BossData.cs`（含 `BossKind` 枚举）、`EnemyData.ConfigureRuntime`（BOSS 复用骨架参数） |
| 行为 | `Enemies/BossBase.cs`、`BambooBladeBoss.cs`、`MountainSwordBoss.cs`、`BossClone.cs`、`BossFactory.cs` |
| 接入 | `Waves/LevelData`（+`_boss`）、`Waves/WaveController`（BOSS 战流程） |
| 界面 | `UI/HudController`（BOSS 血条：Show / SetHealth / SetPhase / Hide） |
| 编辑器 | `Editor/SceneUpgradeF.cs`、`Editor/FUpgradeAutoRun.cs` |
| 自检 | `SceneValidator.ValidateBossSetup`（+6 项）、`PlayTestDriver` BOSS 段（+11 项） |

---

## 二、两个 BOSS 的招式与数值

### 竹影刀君（HP 600 ≈ 60 刀，移速 2.6，体型 1.6×3.0）

| 阶段 | 血线 | 可用招式 | 关键数值 |
|---|---|---|---|
| 一 | 100–60% | 三连斩、突进斩 | 三连斩 3 段 × 12，每段前摇 0.4 s；突进斩前摇 0.6 s、20 伤害 |
| 二 | 60–25% | + 旋风斩、召唤 | 旋风斩 1.5 s，每 0.3 s 10 伤害、半径 2.2；召唤刀客 ×2 |
| 三 | < 25% | + 刀气 | 招式速度 ×1.2（时长 ÷1.2）；刀气 8 伤害、存在 1 s |

### 山门剑尊（HP 800 ≈ 80 刀，移速 2.2，体型 1.5×3.2）

| 阶段 | 血线 | 可用招式 | 关键数值 |
|---|---|---|---|
| 一 | 100–60% | 剑气三连、瞬移突刺 | 三发扇射各 15；突刺前摇 0.5 s、25 伤害 |
| 二 | 60–25% | + 剑阵、分身 | 剑阵 3 剑逐个下刺，各 18，预警 0.7 s；分身 ×2（1 血、一击破） |
| 三 | < 25% | + 剑雨、狂暴连刺 | 剑雨 9 格中留 3 个安全格，每格 20；连刺 5 段 × 10 |

---

## 二·补 调试键（F4 直跳 BOSS）

| 项 | 内容 |
|---|---|
| 按键 | **F4**（Debug 映射 `SkipToBoss`） |
| 行为 | 关掉可能开着的三选一面板 → 清空当前波剩余小怪 → 直接开本关 BOSS 战 |
| 为什么先关面板 | 面板开着会把 `Time.timeScale` 压成 0，BOSS 的阶段无敌按 `deltaTime` 计时，会永不过期导致打不死 |
| 不适用 | 当前关没有 BOSS（`LevelData.HasBoss == false`）时只打一条警告，不做任何破坏性操作 |
| 接线 | `WaveController._input` 指向 Systems 上的 `InputReader`（全局仍然只有 InputReader 读输入） |

## 二·补 BOSS 血条加实数显示（诊断后新增）

现象：玩家反馈「BOSS 血量不随攻击减少」。
实测结论：扣血链路与血条刷新都正常（600 → 570，血条 1.000 → 0.950），
真正原因是**视觉分辨率不够**：600 血、普攻 8/8/14，一刀只掉 1.3%–2.3%，
在 780 px 的血条上只有 7–12 px，肉眼几乎看不出。

处置分两层：

1. **血条内叠加「当前 / 上限」数字**（如 `870 / 900`），每次命中都能读到变化；
   `BossBase` 改为下发实数（`SetBossHealth(current, max)`）。
2. **修掉气条根本画不出来的问题**：`UiFactory.CreatePanel` 生成的是**没有 sprite 的 Image**，
   而 `Image.Type.Filled` 必须有 sprite 才会按 `fillAmount` 生成几何 —— 没有 sprite 时它永远画满，
   所以「空槽」从来没出现过（玩家生命条、内力条、BOSS 血条同此问题）。
   改为 `UiFactory.SetHorizontalRatio(rect, ratio)`：直接改锚点宽度，不依赖 sprite。
   `BossFillAmount` 也改为读 `rectTransform.anchorMax.x`，测试量到的就是真实视觉宽度。

## 三、流程接线

```
4 波 → 三选一升级 → BOSS 战 → 三选一升级 → 下一关
第二关 BOSS 击败 → 三选一升级 → 通关
```

- `LevelData` 新增 `_boss` 字段，关卡数据直接挂当前关的 BOSS。
- `WaveController` 在「本关波次打完」时若 `HasBoss` 则转 `StartBoss`，期间 **暂停刷怪**（清空队列与延迟）。
- BOSS 击败 → `HideBoss` → 发一次升级（凑满一局 **10 次**：8 波 + 2 BOSS）→ 0.8 s 后进下一关。

---

## 四、验证证据（实测）

静态自检（Unity 内 **72 项**）关键行：

```
OK   两个 BOSS 血量与设计值一致（600 / 800，约 60 / 80 刀）
OK   BOSS 三阶段阈值 60% / 25%，切换无敌 1 s
OK   竹影刀君五招齐全（三连斩 / 突进斩 / 旋风斩 / 召唤刀客×2 / 刀气 8·1s）
OK   山门剑尊六招齐全（剑气三连 / 瞬移突刺 / 剑阵 / 分身×2 / 剑雨留 3 格 / 狂暴连刺 5 段）
OK   两关各自挂了正确 BOSS，清完 4 波即进入 BOSS 战
OK   波次控制器已接 HUD（BOSS 血条可显示与隐藏）
OK   Debug 映射含 SkipToBoss（F4 直跳 BOSS）
OK   波次控制器已接 InputReader（F4 直跳可用）
```

运行时断言（BOSS 段 11 项，全部 PASS）：

```
PASS 清波后时间未停（timeScale=1.00）
PASS F4 直跳能开启 BOSS 战
PASS BOSS 在 Enemy 层（实际 10，期望 10）
PASS BOSS 身上有受击盒 DamageReceiver
PASS 判定框（OverlapBox 打 Enemy 层）能查到 BOSS
PASS 玩家伤害能扣 BOSS 血（600 → 570）
PASS BOSS 血条随伤害下降（1.000 → 0.950）
PASS 场上有 BOSS
PASS BOSS 血条已显示
PASS BOSS 血量与设计一致（600）
PASS BOSS 初始为一阶段
PASS 掉到 55% 后进入二阶段
PASS 阶段切换时有 1 s 无敌
PASS BOSS 可被击杀
PASS 击杀后 BOSS 战结束
PASS 击杀后隐藏 BOSS 血条
```

---

## 五、本轮修掉的两个真问题

### 1）调试清波会误触发三选一，把时间停死

`ForceClearWave()` 清空当波后，波次系统按「清完一波」处理并弹三选一，`Time.timeScale` 归零。
后果：BOSS 阶段无敌按 `deltaTime` 计时，时间停住 → 无敌永不过期 → **BOSS 打不死**。

修法：`ForceClearWave` 置 `_suppressUpgradeOnce`，清波不再发升级；`StartBoss` 额外清空延迟与排队，避免 BOSS 战期间又刷一波。

### 2）BOSS 血条与阶段切换的时序

`BeginTransition` 里先 `MarkInvincible(1s)` 再刷 HUD 与震屏，保证「血条变化 → 屏震 → 阶段文字」三件事同一帧发生；切阶段同时中断正在执行的招式，避免带着上一招的判定进入新阶段。

---

## 六、边界与待核实

| 事项 | 影响 | 闭合方式 | 当前状态 |
|---|---|---|---|
| 剑雨为「9 格留 3 格」，非连续全屏 | 压迫感 | 改 `MountainSwordBoss.RAIN_CELLS` / `RangedSafeGaps` | 已简化，可玩 |
| 分身只靠近不攻击 | 威胁度 | 需要时给 `BossClone` 加攻击 | 设计选择 |
| 剑阵/剑雨共用「预警 + 下落剑」实现 | 观感 | 美术轮换真正特效 | 占位 |
| BOSS 也是占位方块 | 表现 | 美术轮换预制体 | 占位 |
| 召唤物不计入波次人头 | 清波判定 | 已在 BossBase 统一清理 | 已按约定 |
| 阶段切换无敌 1 s | 输出节奏 | 改 `BossData._phaseInvincible` | 已按约定 |

---

## 七、下一轮建议

G 轮（流程）：死亡回滚到当前关开头、状态快照（生命 / 内力 / 技能及进阶 / 已清波次）、主菜单与暂停、单局 10–12 分钟节奏验证。

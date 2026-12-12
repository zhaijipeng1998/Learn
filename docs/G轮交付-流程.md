# G 轮交付 · 流程（主菜单 / 暂停 / 死亡回滚 / 通关结算）

交付时间：2026-12-12
存档：标签 `save-014`
验证：静态自检 **75 项全过**、运行时断言 **85 项全过**、编译 **0 error CS**、工程自检 **0 错误 0 警告**（需求覆盖率 17/17）

---

## 一、这轮做了什么

| Game.md 条目 | 落地情况 |
|---|---|
| 关卡快照与回滚 | `RunSnapshot` + `JsonUtility` 序列化（内存 JSON，不落盘），内容严格照 Game.md：生命、内力、技能及进阶、已清波次 |
| 死亡 → 回退当前关开头 | 玩家血空 → 黑屏提示「重整旗鼓」1.6 s → 按快照整体回滚 → 本关第 1 波重开 |
| 两关串联 | 已有（E/F 轮），本轮补上「回滚时按关卡序号回到正确起点」 |
| 通关结算 | 用时 / 击杀 / 剩余生命 / 4 个技能与分支，下方「再来一局 / 退出」 |
| 主菜单与重新开始 | 进 Play 先停在主菜单（时间冻结、不刷怪），「开始游戏 / 退出」；暂停面板可「重新开始本局 / 返回主菜单」 |

### 新增文件

| 类型 | 文件 |
|---|---|
| 数据 | `Scripts/Run/RunSnapshot.cs`（含 `SkillSlotSnapshot`） |
| 流程 | `Scripts/Run/GameRunManager.cs`（菜单 → 开局 → 死亡回滚 → 结算；状态机 5 态） |
| 界面 | `Scripts/Run/GameFlowUI.cs`（主菜单 / 暂停 / 死亡 / 结算，运行时 uGUI） |
| 编辑器 | `Scripts/Editor/SceneUpgradeG.cs`、`GUpgradeAutoRun.cs` |

### 改造

| 文件 | 改动 |
|---|---|
| `WaveController` | `HoldStart / BeginRun / StopAndHold / RestartLevel`、`Kills`、`OnLevelStarted`、`OnRunCleared` |
| `PlayerController` | `ReviveAt`（Dead 是终态，需显式改写） |
| `Health` | `RestoreHealth` |
| `PlayerInnerPower` | `Restore` |
| `PlayerSkillSlots` | `RestoreActive / RestorePassive`（等级与分支一并还原） |
| `SkillCatalog` | `FindActive / FindPassive`（快照只存 id） |
| `UpgradeController` | `ResetForNewRun` |
| `InputReader` + `InputActionNames` | 新增 `Pause`（ESC） |
| `UiFactory` | `CreateButton` |
| `SceneValidator` | +3 项流程断言 |

---

## 二、快照口径（可复算）

快照字段与 Game.md 一一对应：

| Game.md | 快照字段 | 取值来源 |
|---|---|---|
| 生命 | `health` | `Health.Current` |
| 内力 | `innerPower` | `PlayerInnerPower.Current` |
| 技能及进阶 | `actives[2] {id, level, branch}`、`passives[2] {id, level}` | 技能槽逐槽读 |
| 已清波次 | `waveIndex`（回滚点为 0） | 进入本关第 1 波时拍 |
| 附加（结算用） | `elapsedSeconds`、`kills` | 计时器与 `WaveController.Kills` |

拍快照时机：`WaveController.OnLevelStarted(levelIndex)`，即**每次进入某关第 1 波**。
实测 JSON 长度 **277 字符**（竹影刀君关、空技能槽时）。

---

## 三、流程状态机

```
Menu ──开始游戏──▶ Playing ──ESC──▶ Paused
  ▲                  │  ▲              │
  │                  │  └──继续─────────┘
  │                  │
  │                  ├──血空──▶ Dead ──1.6 s──▶ Playing（按快照回本关开头）
  │                  │
  └──返回主菜单───────┴──两关打完──▶ Victory ──再来一局──▶ Playing
```

- 主菜单与暂停都把 `Time.timeScale = 0`；开局与继续恢复 1。
- 死亡时**不冻结时间**，让 1.6 s 的黑屏提示正常走完。
- `Dead` 是玩家状态的终态，复活走 `PlayerController.ReviveAt` 显式改写状态并传送回出生点。

---

## 四、验证证据（实测）

静态自检（75 项）关键行：

```
OK   Systems 已挂流程中枢与流程界面（主菜单 / 暂停 / 死亡 / 结算）
OK   流程中枢 9 项接线完整（玩家 / 血量 / 内力 / 技能槽 / 总表 / 波次 / 升级 / 界面 / 输入）
OK   Debug 映射含 Pause（ESC 暂停）
```

运行时断言（流程段 15 项，全部 PASS）：

```
PASS 进 Play 先停在主菜单
PASS 点开始后进入游戏
PASS 开局后时间恢复（timeScale=1）
PASS 关卡快照已记录
PASS 快照可序列化为内存 JSON（277 字符）
PASS 暂停后状态为 Paused
PASS 暂停后时间冻结（timeScale=0）
PASS 暂停面板已弹出
PASS 继续后时间恢复
PASS 玩家可被打死
PASS 阵亡后进入回滚状态
PASS 死亡提示已显示
PASS 回滚后回到游戏
PASS 回滚后血量按快照恢复（88）
PASS 回滚后从本关第 1 波重开（第一关 · 竹径 · 第 1/4 波   场上 3）
PASS 通关结算已显示
PASS 结算文本含用时与击杀
```

---

## 五、本轮修掉的一个实现问题

补丁插入位置错误：测试脚本里第一处 `Finish(); }` 出现在**卡住检测 `Update()`** 里，
按字符串替换把整段流程断言插进了非迭代器方法，触发 `CS1622 / CS0103`。
排查方式：批处理日志的 `error CS` 行号 → 定位到 `Update()`；
修法是把重复块移除并只保留 `RunAll` 末尾一处，随后批处理编译通过。
教训：脚本化改代码时**不能用会被多处命中的短锚点**，要带上下文或改用行号定位。

---

## 六、边界与待核实

| 事项 | 影响 | 闭合方式 | 当前状态 |
|---|---|---|---|
| 快照只在内存，退出 Play 即丢 | 跨进程续玩 | 要做存档再落盘（Game.md 明确内存 JSON） | 按设计 |
| 死亡回滚会清空本关已获得的波次升级 | 难度曲线 | 这是「回退到关开头」的必然结果 | 按设计 |
| 暂停/死亡时不响应技能键 | 手感 | `GameRunManager` 只切 timeScale，未禁用输入 | 待试玩 |
| 结算界面没有排行/评分 | 复玩动力 | 可加用时评级（S/A/B） | 未做 |
| ESC 在编辑器里同时是退出播放的默认键 | 调试冲突 | 编辑器里建议用暂停面板按钮 | 已知 |

---

## 七、下一轮建议

H 轮（美术与视听）：四色板与景深落地、水墨剪影占位替换、6 个音效事件（命中 / 受击 / 冲刺 / 跳跃 / 技能 / 升级）。
之后是 I 轮收尾：性能与包体、分辨率与输入适配、可玩性打磨。

# A 轮交付 · 工程与基础模块

交付日期 2026-12-12 ｜ 工程 `E:\GameStudy\WuxiaRogue` ｜ 引擎 Unity 2022.3.62f3c1 ｜ 平台 Windows Standalone

## S1 结论摘要

1. Game.md §六 A 的 5 条已全部落地，其中「新建工程」上一轮已完成，本轮补齐摄像机、输入映射、目录结构、调试面板。
2. 额外交付了能验证这些基础模块的**最小可动闭环**：三层场地 + 状态机 + 水平移动 + 自写重力，按 A/D 角色即可走动，F1 可开调试面板改数值。B 轮剩下的 5 项（跳跃、二段跳、土狼时间与跳跃缓冲、单向平台穿越、冲刺）不受影响。
3. 工程已通过三道验证：批处理构建 `exit 0` 且零 `error CS`、场景自检 **16 项全过**、结构自检 **0 错误 0 警告**（覆盖率 7/7）。
4. 建议动作：在编辑器打开 `Assets/_Project/Scenes/MainGame.unity` 点 Play，确认「A/D 可左右走、F1 开面板能拖移动速度」两条手感基线，再开 B 轮。

## S2 适用口径声明

| 项 | 内容 |
|---|---|
| 依据 | `Game.md`（数值速查 + 功能进度清单）、`docs/design-freeze.json` v1（frozen） |
| 引擎与版本 | Unity 2022.3.62f3c1（`D:\Unity\Editor\2022.3.62f3c1\Editor\Unity.exe`）；C# 9；.NET Standard 2.1 |
| 输入方案 | 仅新版 Input System（`activeInputHandler=1`），全工程只有 `InputReader` 一处读取 |
| 阶段 | 阶段二第 1 批（A 轮） |
| 假设 | 见 S6 的 H1–H5，均为可改项，不涉及数值红线 |

## S3 依据与推导

### A 模块逐条对照

| 编号 | Game.md 条目 | 状态 | 证据 |
|---|---|---|---|
| A-1 | 新建 Unity 项目（2D URP） | 已完成（上轮） | `ProjectVersion.txt` = 2022.3.62f3c1；URP 14.0.12 已绑 Renderer2D |
| A-2 | 摄像机 Orthographic Size 5.4，Game 视图锁 1920×1080 | 已完成 | 场景自检 `OK 摄像机正交 Size = 5.4`；`PlayerSettings` 1920×1080 + 菜单 `Tools/武侠肉鸽/锁定 Game 视图 1920×1080` |
| A-3 | Input System 装包 + 自定义 Action Map（8 个动作） | 已完成 | 自检 `OK Gameplay 映射含 8 个动作`、`OK Debug 映射含 TogglePanel` |
| A-4 | 目录结构 Scripts / Data / Prefabs / Scenes / Art | 已完成 | `Assets/_Project/` 下 13 个模块目录 + 4 个资源目录，结构自检 `layout` 通过 |
| A-5 | 全局调试面板（改数值不用重进 Play） | 已完成 | 自检 `OK DebugPanel 挂了 1 个分区`、`OK DebugPanel 的 F1 开关已接 InputReader` |

### 输入映射（MECH-001）

| 动作 | 绑定 | 类型 |
|---|---|---|
| Move | A / D（Axis 复合） | Value |
| Jump | Space | Button |
| DropThrough | S | Button |
| Dash | LeftShift | Button |
| Attack | U | Button |
| Skill1 / Skill2 | I / O | Button |
| Up | W（**假设 H1**：Game.md 只写「上+U」，未定义上键） | Button |
| TogglePanel（Debug 映射） | F1 | Button |

## S4 计算与结构链条

**场地坐标（MECH-002，1 unit = 100 px，摄像机 5.4 → 可视 19.2 × 10.8）**

| 平台 | 顶面 y | 水平范围 x | 尺寸 |
|---|---|---|---|
| Ground | −3.2 | −12 … 12 | 24 × 1.0 |
| Mid_Left | −0.8 | −8 … −2 | 6 × 0.4 |
| Mid_Right | −0.8 | 2 … 8 | 6 × 0.4 |
| Upper_Left | 1.9 | −6 … −1 | 5 × 0.4 |
| Upper_Right | 1.9 | 1 … 6 | 5 × 0.4 |
| 主角出生点 | 脚底 −3.2，中心 −2.2 | x = −10 | 0.8 × 2.0 |

**可达性验算**（B 轮跳跃才会用到，先记在这）：地面→中层高差 2.4 < 单跳 2.5 ✓；中层→上层高差 2.7 > 单跳 2.5，须二段跳 ✓；二段跳总高 15²/(2×45) + 12²/(2×45) = 2.5 + 1.6 = 4.1，与 Game.md「总高约 4.1」一致。落地时间 15/45 = 0.33 s，与「单跳 2.5」自洽。

**重力模型**：`v.y -= g × (v.y<0 ? 1.4 : 1) × dt`，上限 −28（**假设 H3**：Game.md 未给终端速度，取 28 保证从上层坠落不会穿模）；落地且 `v.y ≤ 0` 时置 0，避免贴地累积。

**水平移动**：`v.x = MoveTowards(v.x, input × 7 × (地面 1 / 空中 0.85), 7/0.08 × dt)`；松手改用 `7/0.06` 减速。即 Game.md 的 0.08 / 0.06 加减速时间按「达到满速所需时间」口径解释（**假设 H5**）。

## S5 实操动作

1. **打开工程**：Unity Hub → `E:\GameStudy\WuxiaRogue`，等编译完成。
2. **锁 Game 视图**：菜单 `Tools/武侠肉鸽/锁定 Game 视图 1920×1080`（自动反射失败时手工在 Game 视图下拉选 1920×1080）。
3. **Play 验收两条**：
   - 按 A / D：角色左右移动，有起步与收脚的过渡感，松手滑停约 0.06 s。
   - 按 F1：左上角出现「调试面板 · F1 开关」，拖动「移动速度」立刻生效；停 Play 后恢复 7.0。
4. **重建基建**（改过场景结构后想恢复）：菜单 `Tools/武侠肉鸽/重建基础模块（A 轮）`。
5. **跑自检**（要证据时）：
   ```bash
   "D:/Unity/Editor/2022.3.62f3c1/Editor/Unity.exe" -batchmode -projectPath "E:/GameStudy/WuxiaRogue" \
     -executeMethod Wuxia.EditorTools.SceneValidator.ValidateBatch -logFile "E:/GameStudy/WuxiaRogue/Logs/validate.log"
   python ".../check_unity_project.py" "E:/GameStudy/WuxiaRogue" --spec docs/project-spec.json \
     --freeze docs/design-freeze.json --compile-log Logs/bootstrap.log --json docs/unity-check-report.json
   ```

## S6 边界与待核实

| 事项 | 影响 | 提供方 | 闭合方式 | 不闭合后果 | 当前状态 |
|---|---|---|---|---|---|
| H1：上挑的「上」键取 W | `Up` 动作绑定 | 你 | 改 `game_input.inputactions` 的 Up 绑定即可，无需改代码 | C 轮上挑键位可能要返工 | 待确认 |
| H2：模板 SampleScene 已删，改用 MainGame | 场景清单 | 你 | `git checkout save-001 -- Assets/Scenes/SampleScene.unity` 可恢复 | 无 | 已按此执行 |
| H3：终端下落速度取 28 unit/s | 坠落手感 | 你 | 改 `player_config` 的 MaxFallSpeed | 从上层坠落可能过快或过慢 | 待试玩 |
| H4：主角碰撞盒宽 0.8 unit | 判定与穿模 | 你 | 改 `player_config` 的 Body Size | 与美术剪影宽度不匹配时要调 | 待美术定稿 |
| H5：加速/减速时间按「达到满速耗时」解释 | 起步脚感 | 你 | 改 AccelTime / DecelTime | 手感偏软或偏硬 | 待试玩 |
| 景深只做了地形 40% 与角色 100%，背景 15% 未分层 | 视觉层次 | 美术 | H 轮做三层景深分离 | 画面暂时扁平 | 未做（H 轮） |
| B 轮 5 项未做：跳跃、二段跳、土狼时间与缓冲、单向平台穿越、冲刺 | 核心手感 | 你 | 下一轮开发 | 现在只能走不能跳 | 未做 |

## 本轮产出

| 类型 | 文件 |
|---|---|
| 运行时脚本 10 个 | `Scripts/Input/InputActionNames.cs`、`InputReader.cs`；`Scripts/Player/PlayerConfig.cs`、`PlayerStats.cs`、`PlayerState.cs`、`PlayerMotor.cs`、`PlayerController.cs`、`PlayerDebugSource.cs`；`Scripts/Core/Diagnostics/IDebugPanelSource.cs`、`DebugPanel.cs` |
| 编辑器脚本 3 个 | `Scripts/Editor/ProjectBootstrap.cs`（构建/重建）、`SceneValidator.cs`（验收）、`GameViewSizeLock.cs`（Game 视图锁） |
| 资产 4 个 | `Data/Configs/player_config.asset`、`Data/Configs/game_input.inputactions`、`Art/Placeholder/placeholder_square.png`、`Scenes/MainGame.unity` |
| 规格与证据 | `docs/design-freeze.json`（frozen，7 条）、`docs/project-spec.json`、`docs/unity-check-report.json`、`Logs/bootstrap.log`、`Logs/validate.log` |

## 未完成

- B 轮 5 项（跳跃 / 二段跳 / 土狼时间与缓冲 / 单向平台穿越 / 冲刺）与镜头受击震动。
- 三层景深真正分层（现只用地形 0.45 透明度近似 40%）。
- Game 视图锁定依赖编辑器反射，批处理下无法设置，需 GUI 环境执行一次或手工选档。

## 建议下一步

开 B 轮：`PlayerJump`（含土狼时间、跳跃缓冲、二段跳）、`PlayerDash`（无敌帧、上浮、命中减 CD），并把 `PlayerState` 扩到 `Dash`。跳跃初速与二段跳参数已在 `player_config` 里备好，直接接状态机即可。

银橙AI出品，官网 https://yinchengai.cn/，反馈邮箱：yincheng@yinchengai.cn，微信公众号：银橙AI。

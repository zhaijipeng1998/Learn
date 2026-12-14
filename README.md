# 武侠肉鸽 · Wuxia Rogue

2D 横版肉鸽动作游戏，水墨剪影风格。一局两关，每关 4 波敌人 + 1 个 BOSS。

- 引擎：**Unity 2022.3.62f3c1（LTS）**
- 渲染：2D URP ｜ 输入：`com.unity.inputsystem` ｜ 语言：C# 9 / .NET Standard 2.1
- 美术：程序化生成 + 后期导入的水墨剪影素材

## 试玩方式

### 方式一：下载 Windows 版（推荐，离线可玩）

- 下载：[dist/WuxiaRogue-Windows.zip](./dist/WuxiaRogue-Windows.zip)（64 MB）
- 解压后双击 `WuxiaRogue.exe` 直接开始
- 系统要求：Windows 10 / 11 64 位

### 方式二：浏览器直接玩（需仓库开启 GitHub Pages）

开启：仓库 Settings → Pages → Source 选 `Deploy from a branch` → 分支 `gh-pages` → `/ (root)` → Save

打开：https://zhaijipeng1998.github.io/Learn/

> 首次加载约 79 MB，等十几秒；网页版为保证浏览器兼容没有启用视频背景。

## 操作

| 按键 | 动作 |
|---|---|
| A / D | 左右移动 |
| W | 上（梯子 / 抬头） |
| S | 下穿平台 |
| Space | 跳跃（可二段） |
| Left Shift | 冲刺 |
| U | 攻击（三段连招） |
| I / O | 技能 1 / 技能 2 |
| ESC | 暂停（继续 / 重新开始 / 回主菜单） |
| F1 | 调试面板 |
| F2 | 强制触发一次三选一升级 |
| F4 | 跳过当前波次，直接进 BOSS |

## 本地运行

1. 用 Unity Hub 安装 **2022.3.62f3c1**，并勾选 `WebGL Build Support`（做网页版需要）与 `Windows Build Support`。
2. 用 Hub 打开本仓库根目录（`Assets` 的同级）。
3. 打开场景 `Assets/_Project/Scenes/MainGame.unity`，按 Play。
4. 若资产或场景缺失，菜单栏执行 `Tools/武侠肉鸽/重建场景`（会自动补齐配置与自检）。

## 目录结构

```
Assets/_Project/
  Scripts/
    Core/        # 场景装配、层级常量、表现层（剪影/调色板/音效/视频背景）
    Input/       # InputReader：全局唯一读输入的地方
    Player/      # 状态机、移动、跳跃、冲刺、战斗、技能释放、骨骼视图
    Combat/      # Hitbox / DamageResolver / 受击盒 / 顿帧 / 伤害数字
    Enemies/     # 敌人骨架、BOSS 基类与两名 BOSS、工厂
    Waves/       # 波次与关卡数据驱动
    Skills/      # 技能定义、槽位、升级三选一
    Run/         # 一局流程：主菜单 / 暂停 / 死亡回滚 / 结算
    UI/          # HUD、升级面板、流程界面
  Data/Configs/  # 全部数值：敌人、BOSS、攻击、技能、关卡、输入
  Scenes/        # MainGame.unity
Assets/Resources/Art/   # 成品美术（角色分层、敌人、BOSS、音效、图集）
docs/            # 各轮交付说明
```

## 设计文档

玩法与数值见 `Game.md`，各轮交付记录见 `docs/`。

## 已知限制

- 玩家采用 6 层骨骼分层 + 程序化形变（待机 / 奔跑 / 攻击 / 施法），挥砍幅度受单张立绘形态限制。
- 敌人与 BOSS 使用静态剪影贴图，尚无逐帧动作。
- 背景为循环视频；平台为程序化色块，暂无纹理。
- 存档仅内存快照（死亡回滚用），不落盘。

---

银橙AI出品，官网 https://yinchengai.cn/

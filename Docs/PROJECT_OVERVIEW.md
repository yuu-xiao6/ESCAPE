# ESCAPE 项目概览

ESCAPE 是一款 Unity 2D 横向逃脱游戏。玩家在多层住宅中利用房间、楼梯、外墙和可破坏地形选择路线，权衡隐蔽、时间、噪声与正面交战。当前重点是第一关从醒来到逃脱或被捕的连续体验。

**阶段**　第一关本地可玩版本已接入主要系统，处在回归与人工验收阶段。没有依据认定已完成发布验收。

**版本范围**　2026-12-16 检查了基于 `7c5d848` 的本地工作区，包括未提交的场景、脚本与预制体引用。知识库初次推送只带文档。新克隆仓库可能缺少分块地形、跨层追捕、生成点、增援与相应测试，先看[系统索引](SYSTEM_INDEX.md)中的 † 标记及[开发记录](DEVELOPMENT_LOG.md)。不确定时以当前检出内容为准。

## 快速入口

| 想做什么 | 第一步 |
|---|---|
| 找功能、脚本或回归分组 | [系统索引](SYSTEM_INDEX.md) |
| 判断设计是否已经实现 | [玩法与设计](GAME_DESIGN.md) |
| 改跨系统行为 | [架构与数据流](SYSTEM_ARCHITECTURE.md) |
| 查历史变更与验证范围 | [开发记录](DEVELOPMENT_LOG.md) |
| 排下一步工作 | [任务与问题](TODO.md) |
| 确认开发规范 | [根目录 AGENTS.md](../AGENTS.md) |

## 从哪里打开

- `ProjectSettings/ProjectVersion.txt` 指定 Unity **2022.3.62f3c1**。包清单在 `Packages/manifest.json`，包含 URP、2D、TextMesh Pro 等依赖。
- `ProjectSettings/EditorBuildSettings.asset` 的启用顺序为 `Assets/Scenes/Level01_Playable.unity`、`Assets/Scenes/Level01_Apartment.unity`。当前第一关入口是前者。旧 README 介绍早期公寓原型。
- 本地第一关的 `Escape Gameplay` 挂载 EscapeRules，`Enemy Entrances` 组织生成点。Player 承担控制、通行和关卡流程。停用的 Enemy 是生成模板。地形块按场景模块在 Play 时生成。
- `Assets/Scenes/` 中另有独立破坏实验场景 `BlockLab.unity`、`Building_Test.unity`、`Estate_Test.unity`、`Level01_Graybox.unity`、`Level01_Estate.unity`、`Level01_Estate_II_Final.unity` 与 `Level01_Estate_II_Final_Test.unity`。另一个 `Level01.unity` 在检查时未跟踪，用途待确认。以上八个均未列入当前构建清单。

## 目录与资源边界

| 仓库相对路径 | 当前内容与注意点 |
|---|---|
| `Assets/Scripts/` | 46 个 C# 文件。顶层放玩法、关卡、建筑与敌人，Systems 放交互、点火、噪声、爆炸等，UI 放交互提示 |
| `Assets/Editor/` | 14 个编辑器工具与测试文件。运行时功能请先查 Scripts |
| `Assets/Prefabs/Building/` | 10 个建筑预制体，包含 Floor、Stair、Wall、Wall_Door、Wall_Window、Balcony、Ceiling 等 |
| `Assets/Prefabs/Estate/` | TowerA、TowerB、TowerC 三个预制体。当前正式场景中未检出它们的直接 Prefab 源引用，改预制体前要确认场景是否联动 |
| `Assets/Prefabs/` 顶层 | EnemyBullet、GasCanister、ThrownLighter、WoodFragment 四个预制体 |
| `Assets/Resources/EscapeWeapons/` | Sidearm、GroundSidearm 两个预制体和配套音效、图像。Resources.Load 键省略扩展名 |
| `Assets/Art/`、`Assets/Audio/`、`Assets/Fonts/`、`Assets/UI/`、`Assets/Settings/` | 按具体资源引用追踪。第三方与启动器目录不纳入玩法脚本计数 |
| `ProjectSettings/`、`Packages/` | 工程配置、构建场景和包依赖 |
| `GameDesign/`、`Docs/` | 前者保存历史设计与审查，后者维护当前实现、差异和待办 |
| `Library/`、`Temp/`、`Logs/` | Unity 产生的缓存、临时文件与日志。日常定位从代码和场景入口开始 |

上述清单只统计明确列出的目录。共 10 个 Scenes 场景、17 个 Prefabs 预制体及 2 个 Resources 预制体。修改场景时先定位对象和脚本 .meta 中的 GUID，区分本地对象、预制体实例、实例覆盖和运行时创建的对象。

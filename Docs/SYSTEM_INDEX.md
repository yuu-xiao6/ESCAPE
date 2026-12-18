# ESCAPE 系统索引

**先查要改的行为，再打开对应文件。** 以下按 2026-12-16 本地工作区归类。共 14 套核心系统，覆盖 `Assets/Scripts/` 下 46 个 C# 文件，每个文件只按主职责登记一次。按玩法与运行职责划分，脚本可以服务多个系统。编号用于查表，不表示执行顺序。

> **版本提示**　初始化时的 Git 基线为 `7c5d848`。† 表示当时尚未跟踪的本地文件，其他文件也可能有本地修改。本次知识库提交仅包含 Markdown。仅有远端检出时，先核对实际文件和场景，再按对应路径工作。下表以本地第一关为准。

## 运行系统

路径均相对 `Assets/Scripts/`，子目录已写明。“协作”包括依赖、事件发布方和使用方。方向及触发条件见[系统架构](SYSTEM_ARCHITECTURE.md)。

| 编号与系统 | 脚本路径 | 先看这里 | 协作 |
|---|---|---|---|
| 01 关卡流程与镜头 | `EscapeRules.cs`†、`EscapeRun.cs`、`EscapeClue.cs`、`GrayboxExit.cs`、`GrayboxCamera.cs`、`CameraFollow.cs` | 场景配置、字条与拿刀、Q 聆听、结局与重试。第一关使用 GrayboxCamera，CameraFollow 是另一套跟随脚本 | 02 健康、06 移动状态、07 攻击、12 抓捕、13 名单、14 警戒 |
| 02 玩家移动与生命 | `PlayerController.cs`、`PlayerHealth.cs` | 地面接触、慢走、跳跃、倒地、死亡和输入停用 | 06 通行、07 攻击、11 噪声、12 抓捕 |
| 03 交互与提示 | `Systems/IInteractable.cs`、`Systems/InteractionManager.cs`、`UI/InteractionPromptUI.cs` | 自动挂载、候选列表、上下选择、E 执行及提示显示 | 02 健康，01、04、06、07、09 提供交互对象 |
| 04 建筑与门窗 | `BuildingModule.cs`、`BuildingLayout.cs`、`BuildingPanel.cs`、`EstateWindow.cs` | 模块、楼板与楼梯连接、门板启闭、窗户翻越及破口 | 01 配置、03 交互、05 地块、06 楼梯、12 路网 |
| 05 可破坏地形 | `TerrainBlock.cs`† | Build、Hit、Broken、Revision，材质耐久、碰撞与碎屑 | 01 材料表、04 建筑、07 攻击、10 爆炸、12 路网 |
| 06 楼层移动与躲藏 | `GrayboxTraversal.cs`、`EstateMover.cs`、`EstatePoint.cs`、`EstateTransit.cs` | 楼梯进出、藏点、外机、挂绳、呼梯与轿厢。EstateCable 也在 EstateTransit.cs | 02 输入、03 交互、04 模块、12 共用交通、14 音效 |
| 07 玩家战斗、拾取与弹体 | `PlayerAttack.cs`、`PlayerWeapon.cs`、`WeaponPickup.cs`、`EnemyBullet.cs` | 近战、方向、弹药与换弹、拾取掉落、双方共用弹体 | 02 健康、03 拾取、05 地形、08 木箱、10 过滤、11 噪声、12 敌人 |
| 08 木箱与碎片 | `WoodCrate.cs`、`WoodFragmentEffect.cs` | 受损阶段、破碎、碎片生命周期。倒地支撑箱的处理还要看 EnemyDetection | 07 攻击、10 伤害、11 噪声、12 抓捕 |
| 09 煤气与打火机 | `GasCanister.cs`、`GasRoom.cs`、`Systems/Lighter.cs`、`Systems/LighterPickup.cs`、`Systems/ThrownLighter.cs` | 阀门、泄漏源、房间浓度、危险伤害、拾取、F 点火与 G 投掷 | 02 健康、03 交互、10 爆炸、11 噪声 |
| 10 伤害规则与爆炸 | `Systems/DamageRules.cs`、`Systems/Indestructible.cs`、`Systems/ExplosionProfile.cs`、`Systems/ExplosionSystem.cs`、`Systems/Explosive.cs` | 不可破坏判定、范围伤害、冲量、爆炸事件和可爆物入口 | 02、05、08、12 受击，09 点火，11 噪声 |
| 11 游戏噪声 | `Systems/NoiseSystem.cs`、`Systems/NoiseSource.cs` | NoiseEvent、NoiseKind、发声与订阅。与可听音效、Q 聆听分开 | 02、07–10 发声，12 接收 |
| 12 守卫感知、寻路与抓捕 | `EnemyDetection.cs`、`EnemyPatrol.cs`、`EnemyHealth.cs`、`GuardPursuit.cs`†、`EstateRoutes.cs`† | 视觉与听觉、巡逻、追击和搜索、跨层路径、射击决策、抓捕、死亡与掉落 | 02 健康、04–06 通行、07 弹体、08 支撑箱、11 噪声、13 名单、14 警戒 |
| 13 敌人生成 | `EnemySpawner.cs`† | Trigger、Queue、Safe、波次与成员清除，场景辅助图形 | 01 配置与模板、12 守卫及支撑检查、14 增援请求 |
| 14 警戒、增援与声音反馈 | `EstateAlert.cs`†、`EstateSounds.cs`† | Heard、Confirm、Tick，协助快照、入口筛选、无线电、脚步及电梯提示声 | 01 等级与时间配置、06 电梯、12 感知及可达性、13 入口 |

## 按问题定位

| 现象 | 优先检查 | 对应自动化分组 |
|---|---|---|
| 打穿地板仍被挡住 | BuildingLayout 的场景分支 → TerrainBlock.Cell.Shape → GrayboxTraversal.Flight.Ignore | lab、terrain |
| 敌人没有跟着改道 | TerrainBlock.Revision → EstateRoutes.Plan → GuardPursuit.FixedUpdate | ai |
| 同一地点能听见但没被发现 | 分别查 NoiseSystem、EnemyDetection、EscapeRun.Listen 和 EstateSounds | ai、alarm |
| 不出兵或出兵晚 | EscapeRules.template、guards → EnemySpawner.Safe → EstateAlert.Tick | spawn、alarm |
| 乘梯后输入锁住 | EstateMover.Release、EstateTransit.Exit、GuardPursuit 的乘梯状态 | lift |
| 进出口没有结算 | GrayboxExit 的触发条件 → EscapeRun.Result，检查是否倒地或仍在楼梯 | compat、flank |

## 编辑器工具与测试

以下 14 个文件位于 `Assets/Editor/`，不计入运行系统。生成工具可能写入场景或资源，排查时先读入口。

| 用途 | 脚本 | 使用范围 |
|---|---|---|
| 放置生成点 | `SpawnerTools.cs`† | GameObject → ESCAPE → Enemy Spawn Point |
| 建筑与原型 | `BuildingTools.cs`、`EstateBuilder.cs`、`GrayboxBuilder.cs` | 建筑工坊、住宅与灰盒生成。EstateBuilder.Map 指向 Level01_Estate |
| 资源配置 | `BuildSidearm.cs`、`EndingDescriptionFontSetup.cs` | 拾取与持有预制体、结局字体 |
| 早期住宅探测 | `EstateProbe.cs` | 独立入口 EstateProbe.Run，使用 Estate_Test |
| 第一关测试 | `EscapeChecks.cs`†、`EscapeLevelChecks.cs`†、`SpawnChecks.cs`†、`AlarmChecks.cs`†、`LiftChecks.cs`†、`CompatibilityChecks.cs`†、`ContinuousChecks.cs`† | 同一个 partial 类 EscapeChecks，批处理入口及各组场景检查 |

[项目与资源入口](PROJECT_OVERVIEW.md) · [玩法与设计](GAME_DESIGN.md) · [开发记录与测试](DEVELOPMENT_LOG.md) · [问题与优先级](TODO.md)

## 2026-12-16　环境破坏回归

模块 05 新增 EstateDamage.cs。TerrainBlock.Cell 通过 IEnvironmentDamage 接收刀、子弹、爆炸，WoodCrate 保留旧接口。功能失效见模块 04、06 和 12。先跑 lab，再跑 damage、terrain、ai、lift、compat。自动化实现位于 Assets/Editor/EstateDamageChecks.cs。模块表的 † 仅描述早期基线。


## 2026-12-16　独立像素样楼

参见[样楼验收说明](PIXEL_ESTATE_LAB.md)。当前样楼为 645 个半米建筑格与 39 件整体物件，早期的 1,083 格数据已经过时。[PixelEstateLab 整合检查](PIXEL_ESTATE_AUDIT.md) 包含功能分级及性能测量。正式三栋楼未迁移。

### PixelEstateLab 玩家接入 · 2026-12-17

| 需求 | 入口 |
|---|---|
| 独立入口、出生、临时目标、F9 重试、F2 测试模式 | Assets/Scenes/PixelEstateLab.unity、PixelEstateLab.cs、GrayboxExit、EscapeRun.Reload |
| 玩家、楼梯与相机 | PlayerController、PlayerAttack、GrayboxTraversal、EstateMover、GrayboxCamera.FollowLab |
| 楼面、坐标、支撑与通路 | EstateSpace.cs、EstateRoutes.cs、TerrainBlock.Cell.removed |
| 编辑态配置与 Play Mode 回归 | Assets/Editor/PixelPlayerSetup.cs、PixelEstateBuilder.cs、PixelPlayChecks.cs |

样楼默认打开 Playable。操作方法和测试边界见[样楼验收说明](PIXEL_ESTATE_LAB.md)。此前的[整合检查](PIXEL_ESTATE_AUDIT.md)作为接入前基线保留。

模块 01 · Level01_Playable 的 Canvas/提示栏包含七条独立提示和结局遮罩，EscapeRun.PromptBars 绑定文本与显隐，位置由各栏 RectTransform 管理。

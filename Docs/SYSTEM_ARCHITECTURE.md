# 系统架构与数据流

适用对象为本地 `Level01_Playable`。先从[系统索引](SYSTEM_INDEX.md)找脚本，下文聚焦运行时创建关系、状态归属和跨组件调用。遇到旧关卡时先确认 EscapeRules、EscapeRun 和敌人模板是否存在。

## 1. 从场景到运行时

| 阶段 | 主入口 | 创建或绑定 |
|---|---|---|
| 配置 | EscapeRules.Awake | 设置静态 Current，停用模板。组件持有 run、template、材料表、敌人参数、活动 guards 列表和全局警戒值 |
| 交互 | InteractionManager.Bootstrap、EnsurePlayerManager | 加载场景后查找玩家，按需挂载管理器。InteractionPromptUI.Ensure 查找或生成提示 Canvas |
| 建筑 | BuildingLayout.Start | 发现 BuildingModule。有 EscapeRules 且同物体有 EscapeRun 时，调用 TerrainBlock.Build，建立 GrayboxTraversal.flights、EstateRoutes 和非窗门板列表。另一分支合并连续楼板 |
| 交通 | EstateMover.Start | 按根节点分组电梯站点，创建 EstateTransit，给晾衣绳点创建 EstateCable。有新配置和模板时跳过旧出兵逻辑 |
| 玩家装备 | PlayerAttack.Start | 从 Resources 键 EscapeWeapons/Sidearm 加载并实例化 PlayerWeapon，持有和装备状态分离 |
| 警戒与声音 | EscapeRules.Start、LateUpdate | 有 run 时创建 EstateSounds、EstateAlert，每帧在本局未结束时推进警戒。BlockLab 由规则组件直接建立地块 |
| 敌人 | EnemySpawner.Start、Update | 条件满足后排队，通过 Safe 再实例化。EnemyDetection 启停时维护 guards 和订阅，在 Start 中绑定玩家、读取规则、按需添加 GuardPursuit |

这些是生命周期入口，不保证所有 Start 按表格顺序执行。路网可用性由 `routesReady` 指示。检查对象缺失时先区分场景序列化、Resources 加载、普通 C# 对象和运行时 AddComponent。EstateRoutes、EstateTransit、EstateCable、EstateAlert、EstateSounds 是普通类。

## 2. 关键接口与状态

| 契约 | 调用或状态归属 | 维护注意点 |
|---|---|---|
| `IInteractable` | InteractionName、InteractionAction、InteractionPosition、InteractionRange、IsInteractionEligible、TryInteract() | Register / Unregister 维护候选，管理器筛选后调用。F、G 另由 Lighter 读取，晾衣绳用触发器接入 |
| `EstateMover.Enter`、`Release` | active、Hidden、Riding、Available，负责暂停和恢复部分输入、重力及碰撞状态 | 楼梯有独立 GrayboxTraversal.OnStairs。退出、受伤、禁用时都要检查状态恢复 |
| `EstateTransit.Call`、`Board`、`Tick`、`Exit` | 共享轿厢、停层、目标层与单个乘客 | EstateMover.FixedUpdate 推进轿厢，GuardPursuit 也能乘坐。改动玩家组件的启停可能同时影响敌人 |
| `TerrainBlock.Hit(Impact, int)` | 按材料与 Blade、Shot、Blast 扣耐久。归零时停用 Shape 和显示，必要时调用 BuildingPanel.Breach | Revision 变化使支撑与边界缓存失效。互动物体被破坏后要同时检查交互是否还能恢复旧碰撞 |
| `EstateRoutes.Plan(Vector2, Vector2, Queue<Step>)` | 计算同层、楼梯、升降和下落步骤，返回是否能到达目标格 | 返回 false 也可能附带到最近可达格的路径。追击可以利用部分路径，增援选点要求完整可达 |
| `EnemySpawner.Queue(int, float, Vector2?)` | 数量、等待秒数和可空位置快照。Trigger() 使用点位的 count、delay | 返回 true 只代表接单。安全检查与实例化在 Update 中完成。Waves 在一波首个实例出现时递增 |
| `EscapeRun.Result` | 读取 GrayboxExit.Escaped、PlayerHealth 状态和 EnemyDetection.Captured，结算时暂停时间 | Restart 恢复时间并重载当前关卡。测试应检查实际结局字符串和出口状态 |

## 3. 三条容易混淆的信息通路

1. **敌人听觉**　脚步、落地、互动、开火、破箱或爆炸 → NoiseSystem.Emit 系列 → 静态 NoiseEmitted → EnemyDetection.HandleNoise。有效半径按事件半径 × 非负听觉倍率 × 强度平方根计算。满足条件后由 EstateAlert.Heard 提示局部警戒，空闲追捕器向噪声位置移动。没有从房间连通图计算声传播。
2. **玩家主动聆听**　EscapeRun.Listen 消耗专注，直接遍历在场守卫，按相对坐标生成 Echo。它不从 NoiseEmitted 过滤近期脚步。修改敌人听觉半径不会改变 Q 的范围。
3. **玩家可听音效**　EstateSounds.Play 播放合成的呼叫、回应、脚步或电梯提示，按距离和左右方向变化。PlayerWeapon 另用自身 AudioSource。播放音效与向敌人发布噪声是两个调用。

## 4. 追捕、出场与地形

- **目击**　EnemyDetection.Update → 距离、InCone、HasLineOfSightToPlayer → 更新 lastSeenPosition → EstateAlert.Confirm 和 GuardPursuit.Seek。已锁定时朝向门槛放宽，仍受距离与射线限制。藏点需本地搜索或调查、接近且无遮挡才会被发现。
- **失联**　追向最后目击点。GuardPursuit.FixedUpdate 按路线移动，必要时开门、登梯、乘梯或落洞。失联后到达或受阻时转交 EnemyPatrol.BeginSearch。普通巡逻、搜索和追击对移动控制权的切换是回归重点。
- **增援**　EstateAlert.Confirm 向附近守卫传递位置快照。Tick 检查警戒等级与冷却，筛选 Rescue、Available、Safe 且路网可达的生成点，按直线距离选近点，调用 Queue。开场及区域波次有自己的条件，无需先达到二级警戒。
- **生成**　Safe 检查支撑、楼层对齐、主相机视口、玩家距离、人数和实体重叠。默认安全距离 10，等待超时 16 秒。固定点同样受保护。EnemyDetection 启用时加入规则名单，EscapeRun 使用该名单处理 Q 和被捕结局。
- **地图改变**　楼板按一米横向单元建索引，层高按 6 取整。地形破坏或窗口切换使 Revision 变化，EstateRoutes 在下一次查询时刷新，GuardPursuit 在重新规划时读取。楼梯与轿厢有各自的途中状态。默认不为外机或绳索建守卫路径。

## 5. 受击与结局

- 近战由 PlayerAttack.Attack 分别查询敌人和木箱。第一关还有额外的地形射线，需已拿刀。射击由 PlayerWeapon.Fire 或 EnemyDetection.Shoot 创建共用 EnemyBullet，InitializePlayer 标记玩家一方，Initialize 负责飞行。第一关启用枪口前段与物理步进扫掠，触发回调仍保留。
- GasCanister.ToggleLeak → GasRoom.StartLeak / StopLeak → 浓度更新。Lighter.Use 或 ThrownLighter 的燃烧检查可调用 GasRoom.TryIgnite。成功后关闭泄漏、清零浓度，交给 ExplosionSystem.Explode。Explosive.Detonate 也可调用统一爆炸入口。
- ExplosionSystem 通过范围查询处理角色、木箱、可爆物、刚体和地块，按目标类型过滤和去重。DamageRules 提供不可破坏规则。爆炸可发布噪声与 Exploded 事件。普通受击仍由各自脚本处理。
- PlayerHealth.TakeDamage 按有效受击次数切换倒地及死亡。EnemyDetection 处理倒地目标、支撑木箱、接近和抓捕。EscapeRun 直接检查 Captured。EnemyHealth 死亡可以通过 WeaponPickup.Spawn 掉落物品。

## 6. 修改前的最小核对

改平衡先查场景 EscapeRules 的序列化值，再查脚本默认值和旧场景分支。改关卡先对照 BuildingModule、EstatePoint、生成点的实际坐标与碰撞。改接口先查直接调用点和对应 [Play Mode 分组](DEVELOPMENT_LOG.md)。不要为定位单一问题读取所有历史场景或重跑生成工具。

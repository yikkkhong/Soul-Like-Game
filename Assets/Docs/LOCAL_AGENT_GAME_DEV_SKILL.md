# soul 本地开发速查

给 Qwen3-30B-Coder。先读当前 Scene、目标脚本和对应 `Assets/Data/` 资产，沿事件链做最小修改。下列数值是本项目基线，以当前 Inspector 与生效代码为准。

## 1. 架构与场景分工

- `Assets/Scenes/Threshold Warden.unity` 是完整演示（Title → Prologue → Boss、胜败与 checkpoint 重试），`Threshold Hall.unity` 是练习场。共享脚本改动要考虑两场引用。通过 Unity MCP 操作真实对象，保留 `--- MANAGERS ---`、`--- ENVIRONMENT ---`、`--- ENTITIES ---`、`--- UI_CANVAS ---`。血量、体力、Boss HUD、准星、标题和胜败用真实 Canvas。
- Prologue Fortress Corridor 沿暗灰步道与断柱通往发光的 Energy Fog Gate。门外 Resonance Beacon 是 bonfire checkpoint。对 Beacon 按 `E` 休息，存档并回满 HP、Stamina、Flask，复活已击败的 Gear-Construct Minions。解锁 Prism 后对 Fog Gate 按 `E` 也会存档，穿门后封门并开战。
- `FortressProgress` 用 `PlayerPrefs` 持久化 `AbilitiesUnlocked`、`BossCheckpointReached`（`0/1`，默认 `0`）和 `FortressJourneyStarted`。任一有效存档启用 `CONTINUE`：checkpoint 为 `0` 从 Corridor Start 出发，为 `1` 从 Fog Gate 外出发，镜头平滑切到玩家背后。`NEW GAME` 清零能力与 checkpoint，登记新旅程并从走廊起步。`QUIT GAME` 退出 build 或结束 Editor Play Mode。Title / Pause 按钮统一深 slate 底色，可用按钮仅在 pointer hover 时亮琥珀橙。`ESC` 暂停并释放光标，`RESUME` 恢复，`MAIN PAGE` 保留存档并回标题。
- Dormant Watcher 靠第一段走廊的柱子，暖色 point light、金色粒子和近距 `[E] TALK` 标明位置。Page 1 是 Lore（`[E] CONTINUE`），Page 2 分列 `[LMB]` Slash、`[F]` Parry、`[RMB Hold/Release]` Telekinesis（`[E] ACCEPT`）。接受 Resonance Prism 才写入解锁。此前可移动和 Dash。庭院有两只 Gear-Construct Minions 巡逻，红色蓄力后冲撞，可练习连段、Parry 和投掷。
- Player HUD 的 `HEALTH`、`STAMINA` 用硬边纯色矩形按比例改宽度，1% 仍可见，0% 归零。HP 红条即时下降，后层黄条停约 0.35 秒再追上，连击重计等待，治疗清除尾条。Flask 计数显示 `[R] x3`。
- Souls-style Boss HUD 只显示 Boss 名称、硬边红血条和临时累计伤害数字。移除 `POSTURE` 条、`PHASE I` 和招式状态文字；姿态仍用于处决。红条即时掉血，后层黄条停约 0.35 秒再平滑追上。数字累计实际扣血，约 1.5 秒未受击清空。
- `Assets/Scripts/Core/` 管时钟与音频（`TimeManager`、`ProceduralAudioManager`、`BossAudioController`）。`Player/` 管移动、输入和镜头（`CoreMotor`、`CoreBlade`、`CoreTelekinesis`、`OrbitCamera`、`CombatFraming`）。`Combat/` 管伤害反馈、处决和碎片（`CoreVitals`、`CoreExecution`、`ResonanceImpact`、`CombatDebris`、`ResonanceCube`）。`Enemy/` 管 Warden 状态机、结构、弹体与波环，`UI/` 读取状态。Boss 伤害统一走 `WardEmitter.Hit`，受理后才发反馈或计连击。
- 调参放 `Assets/Data/`。移动/体力用 `CoreTuning`，格挡/挥刀用 `ResonanceSettings`，Boss 用 `WardenSettings`，镜头用 `CombatCameraSettings`，音效用 `SynthSettings`。修改默认字段后核对已有 `.asset` 的序列化值。音乐保留场景里已赋值的 `phase1BGM`、`phase2BGM`。
- Boss 按距离选招，避免同一招连放，间隔侧滑。Phase 1 蓝弹两发；Phase 2 tracking Blue Orb stream 默认 7 发 / 1.8 秒、弹速 34。每发出膛时重新瞄准玩家，飞行中走直线；保留闪光与音效，靠横移或连续 Perfect Parry 应对。远距冲刺、近距红砸；Phase 2 加入 Saw Chase。近中距可出 Detached Armor Rail-Volley（替代旧锥形突刺），中远距可用 Red Orb 惩罚念力起手、Dash 收尾或 Flask 起手。平衡基线：Phase 1 Posture 320、Phase 2 Posture 260。
- Two-Stage Execution（约 1.6 秒）：Posture 清空 → 约 0.4 秒 `Collapsing`，期间无敌且停招 → `CORE EXPOSED`，近距 `[LMB / E] EXECUTE`。0.75 秒 pierce & lock-in，约 0.35x slow motion，低角度镜头缓推 → 0.18 秒 hitstop → 青金 detonation 与约 0.67 秒 blast-back，结算当前阶段 15% Max HP。存活则进入约 0.7 秒无敌且停招的 reassembly。常规战斗中距上次 HP 或 posture 受损 6.0 秒后开始回姿态，每秒重新抽样 12–18 点/秒，受击重计。参数见 `WardenSettings`。
- 真双满血条：Phase 1 从 100% 打到 0% → 无敌约 3 秒过场，丢弃溢出伤害 → Phase 2 回到 100%，硬边绯红条与 `THRESHOLD WARDEN — UNBOUND` → 第二条见零才胜利。普伤与处决共用扣血路径。过场淡出第一首，结束发无伤推波并切第二首。
- Phase 2 Multi-Pass Drift Saw：原地预警 0.8 秒 → 每轮交替 2、3 趟高速冲刺。横向 Dash 可诱导冲过头，随后漂移刹车、地面火花骤增并播金属 `SawScreech` synth SFX。有剩余趟数则转向玩家、拉高转速并重新加速，末趟漂移结束后收齿，进入 1.2 秒安全反击窗口，并开始 13 秒 cooldown。冷却中满足距离和招式间隔时，每轮最多一次 20% Overload 提前开锯；结束后隐藏 Exhaustion 持续 7 秒：移速 ×0.85、普通招式恢复 ×1.25、承受姿态伤害 ×1.2。
- 碎片走 6 槽 `CombatDebris` 池，开场 2 枚。红砸落地、Perfect Parry、同一 combo 内每第 3 次确认的近战命中在 Boss 中距离补 2–3 枚（受空槽限制）。持有与飞行占槽，回收后仅由战斗事件补充。
- Left-Click 5-hit combo：横斩 → 上挑 → 360° 双弧旋斩 → 前踏交叉斩 → 过顶重砸。支持 input buffer 与 Dash cancel；终结技伤害 ×2、姿态伤害 ×3、hitstop 0.07 秒。挥空可推进挥刀序列，只给实命中计碎片。
- `ResonanceSettings.meleeDamageMultiplier = 1.22`，普通斩与终结技 HP 伤害 +22%，姿态伤害沿用原值。RMB 成功 lift 才扣 `CoreTuning.liftCost = 12`，持有与投掷免费。基础 Stamina regen 从 28 提至 32.2/秒（+15%）。
- Resonance Flask（`R`）最多 3 次，Beacon rest 或重生补满。有效起手扣 1 次并触发 Boss punish 判定，约 0.65 秒回 40% Max HP，约 0.85 秒结束 channel。
- 工作流：核对项目和场景 → 读现有调用者、Inspector 引用 → 每个里程碑小改 → 等编译 → 查 Console → 获授权后做最小 Play Mode 回归并停下来交给玩家。仅写文档时跳过运行与场景编辑。

## 2. 低配高质感 URP 管线与零骨骼表现技巧

- MX350 目标 60 FPS。暗灰混凝土、少量高对比点光、`RenderSettings` 线性雾、URP Global Volume 的 ACES Tonemapping 与轻 Bloom。先验证 Camera 的 Post Processing、Volume Layer Mask、HDR 与材质 emission，再调亮度。用目标机实测性能。
- 走廊探索用 `ProceduralAudioManager` 的低音量 procedural wind/drone 循环作环境底音。
- 玩家用悬浮几何核心和发光尾迹，Boss 用核心、护甲及旋转环。通过子 `Transform` 做倾斜、升降、收放，战斗根节点负责移动和碰撞。蓝弹用正面青色光环，冲刺用后折环和蓄力闪光，红砸用上升、展平锁红、地面扩张波。用几何轮廓加颜色表达招式。
- Flask channel 让几何 mesh 后仰，core 交替脉冲琥珀与青色，charge ring 在约 0.65 秒内收拢，治疗帧扩散成青色波并播 chime。Beacon rest 播青金上升光束、chime、轻微闪屏与 `RESTORED`。
- Dash 用行进方向驱动子网格俯冲和 360° barrel roll，双亮尾迹短暂拖后；结束还原子节点姿态。
- Detached Armor Rail-Volley：四块外环护甲前移成悬浮菱形，亮电弧蓄力 0.55 秒 → 依次高速射出 → 收回原挂点；姿态打空时立即归位，交给 stagger 表现。
- Red Orb：球芯视觉 ×2.5，外叠两道交叉、反向旋转的绯红 emissive rings，配暗红/黑烟与电火花；命中后留短时余焰与扩张冲击环。视觉尺寸与碰撞半径分开。
- 月牙斩、格挡星爆、受击火花和处决标记都做短效或少量几何。Boss 受击约 0.08 秒白色 emissive 叠层，环父节点短促偏移，火花沿来向。避免修改共享材质造成整场对象一起闪。控制实时阴影、透明叠层和粒子数量。
- UNBOUND 过场拆出倾斜反转的 gyro-rings，核心后方展开对称绯红金色 energy wings，翼尖持续飘暗红 embers。Saw Chase 原地 0.8 秒展齿、加速、喷地火花并播 turbine whine。2–3 趟高速冲刺中，漂移沿旧速度滑行，火花成束并播 `SawScreech`，转向与滑行分开。下一趟前锯齿先降转再升转，末趟刹停收齿。

## 3. 时间缩放、镜头防晕与手感反馈核心套路

- 普通战斗恒定 1.0x。旧 `idleScale = 0.05` 可能仍在数据里，判断实际 `TimeManager` 调用路径。由一个管理器控制 `Time.timeScale`，用 `TimeManager.GameTime` 计 hitstop 和奖励时长（扣除暂停时间），用 `Time.unscaledDeltaTime` 更新相机和界面，防止零时标时永远无法恢复。
- Perfect Parry：0.10 秒 hitstop → 0.4 秒 0.25x，青色冲击环、垂直镜头冲击、反弹弹体 2.5 倍速度与亮尾迹。Perfect Dodge：红波临界命中时用 i-frames 穿过，回满体力并给 0.35 秒慢镜头。普通击败：0.15 秒 hitstop → 1.2 秒 0.2x。处决专用 0.18 秒停帧，爆发后保留 0.2x 奖励慢镜头。念力发射碰撞约 0.06 秒，近战实命中约 0.04 秒。挥空只播月牙与挥击音。
- `OrbitCamera` 以玩家锚点做 `Vector3.SmoothDamp`，锁定转角用 `Mathf.SmoothDampAngle`。A/D 无侧向预测，人物留在画面下中部。Dash FOV 现值 +2.4°，念力发射 +1.5°，平滑收回；震动只给短促竖直冲量。处决固定低位三分之四取景，稍拉远并缓推，同时框住玩家与 Boss 完整轮廓。
- Flask channel 期间移速 45%，锁攻击、Dash 与念力。有效 `R` 起手立即进入 `ThresholdWarden` 的 Red Orb input-reading，与念力起手和 Dash 收尾共用 cooldown；Boss 在中远距 Recovery / repositioning 满足门禁时，Flask punish 概率默认 80%。
- `WardenDemo.Explore()` 调 `SetExploring(true)` 播放 ambient loop。穿门移入 arena 时停 wind，门重新封闭后由 `BossAudioController.StartEncounter()` 启动 Phase 1 BGM。
- 玩家实际扣血才触发 `CoreVitals.Damaged`。由 `PlayerHitReaction` 做约 0.35 秒红边淡出、垂直微震、沿远离来源方向的小幅击退和低频护盾碎裂声。合成 SFX 在启动时用 `AudioClip.Create` 等预生成并缓存；格挡金属共鸣、投掷碎裂、位移呼啸、红招低鸣、处决低音各用独立事件。

## 4. 本次对话真实踩坑与排查决策树

下列先写已确认的症状或修改，再给复查顺序。数值来自当前项目；中断的验证不能当作通过。

1. **快速点 F / 连续蓝弹** → 先核对 Game 输入焦点与 `Keyboard.current.fKey.wasPressedThisFrame`，再查 `CoreBlade` 的挥刀/处决门禁 → 每次按下开启独立窗口，`parryUntil = now + parryWindow`，统一用 `TimeManager.GameTime`。当前 `Resonance Combat.asset` 为 0.19 秒，普通恢复 0.28 秒 → 完美反弹立即消费该窗口、`nextGuard = now`，下一发可重新点 F → 查 `WardBolt` 是否逐发进入接触判定、近身星爆是否对齐提示 → 逐发验证连点、按住、点早与点晚。先修计时与门禁，再调窗口。
2. **A/D 横摆、Dash 抽焦、处决贴脸旋转**（玩家已复测改善）→ 先去横向预测，再查 `SmoothDamp`、速度缓存与 unscaled dt → 降低 FOV 幅度，查退回基准和甩动是否来自旋转震动 → 固定处决入镜角、提高最小取景距离，再调 dolly、碰撞杆长与退场混合。该反馈是镜头运动感，别先降画质。
3. **阶段改版易回归** → 先认清旧 50% 门槛与当前双血条 → 查 `ThresholdWarden` 伤害、处决、转场、死亡的分支顺序 → 查过场免伤、回满、`WardenHud` 读 `MaxHealth`、BGM 同帧切换 → 获授权后分别测普通攻击和处决打空第一条，再测第二条见零。已有 BGM 赋值直接用。
4. **受击漏播 / 碎片异常**（回归排查）→ 先查扣血是否受理、来源方向和订阅，再查 emission、屏边 Image 与音频引用。碎片先区分在场/持有/飞行/已回收，再查唯一触发点，最后查池数量和落点。上限满时少投或跳过。
5. **限流或 Console 输出截断**（本线程发生）→ 先只读核对打开场景、已落盘代码、Inspector 引用与当前测试状态 → 分开查编译结果、错误计数、最后一条相关堆栈；仅保留必要输出 → 从缺失步骤恢复。若用户已在另一会话完成，停止写实现。没有拿到结果就记录验证未确认。
6. **Boss 活着但血条看似空了** → 先对照 `Health / MaxHealth` 和填充矩形实际宽度 → 软 alpha 边缘会吃掉低血量细条。用纯色矩形按比例改宽度，检查 1% 仍可见、0% 时红黄两层归零，再查转场回满。
7. **Saw Chase 可钻 Boss 底下** → 分查物理 Capsule 与扫掠伤害体积。Phase 2 保留胶囊顶部、向下延长并下移中心，圆底埋入地面以保证地面处仍有阻挡宽度；扫掠用平面半径加玩家半径并检查从地面起的高度重叠。分别检查贴地接触和横向 Dash。
8. **漂移不触发 / 趟数不对** → 查 `WardenSettings.sawOvershoot`（默认 2.8，玩家落到行进方向后方的投影距离）、边界卡住判定和 `sawDuration`（单趟上限 3 秒）。`sawDriftTime` 默认 0.62 秒，控制滑行减速与转向时长。进入 `SawDrift` 时只扣一次剩余趟数并播一次 brake SFX，趟数归零才进 `SawBrake`。
9. **漂移漏伤 / 恢复仍受伤** → `SawChase` 与 `SawDrift` 共用贴地 `MoveSaw` 扫掠，整轮沿用命中冷却，末次漂移后停判。验证时先查玩家是否死亡导致状态机停步。上次受控验证确认 2、3 趟、漂移贴地命中 34 伤害，最终恢复内同半径零伤害。
10. **Phase 1 被近战连段反复打崩** → 先算完整 5-hit combo 的实际姿态伤害（基线 105），再核对 `WardenSettings` 两阶段姿态阈值与回填。320 / 260 约为 3.05 / 2.48 套完整连段；让 Perfect Parry 和念力投掷缩短破防时间，处决仍按 15% Max HP 结算。
11. **Checkpoint / Fog Gate 回归** → 扣 HP、Stamina、Flask 并击败巡逻兵，再按 `E` 休息，核对三项回满、已击败 Gear Constructs 回巡逻起点、存档与 `RESTORED` 反馈。死亡约 2.5 秒后自动重生，按存档落在走廊起点或门外，并回满三项。穿门核对膜升起、collider 暂停、入场后重新封门，再启动 Phase 1 BGM。
12. **HUD / Hover 回归** → 检查玩家 HP、Stamina 在 1% 时有实色细条，0% 时红条/体力条消失。复查黄条 0.35 秒延迟、连击重计、治疗清除。检查 Title / Pause 默认同色，鼠标移入才变暖橙，移出复原；禁用的 `CONTINUE` 不能点击，键盘焦点不残留橙底。
13. **Execution / Posture 回归** → 倒地与起身期间核对 HP、Posture 不变且 Boss 停招。近距分别用 LMB 与 E，核对完整镜头、时标恢复及一次 15% 伤害，跨阶段仍走正常过场。检查 6 秒前不回姿态，之后按每秒抽样速率恢复，受击重计。

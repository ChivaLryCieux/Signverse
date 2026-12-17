# 标示界 · 音频操作指南

## 两处旋涡的声音

两处都使用 [bgm开场魔音.wav](../Assets/Audio/2026_12_15New/bgm开场魔音.wav)，分别调整各自 SO 的 Volume。初始音量都是 0.68，Loop 已开启。游戏内受总音量和音效滑条控制。主菜单的标题音乐保持原配置。

| 位置 | 声音 SO | 淡入淡出在哪里调 |
|---|---|---|
| 开场漫画 | [CartoonOpen](../Assets/Audio/07_Configs/Sounds/Cinematic/CartoonOpen.asset) | [CartoonStyle](../Assets/Prefabs/UI/CartoonStyle.asset) 的开场涌入时长和离场时长。当前 1.65 秒进、3 秒出。翻页连续播放，关闭后停止 |
| 夜林进入标示界 | [Vortex](../Assets/Audio/07_Configs/Sounds/Cinematic/Vortex.asset) | [切换场景标识](../Assets/Prefabs/Ckpt/切换场景标识.prefab) 的 TriggerScenePortal。当前 3 秒进、5 秒完整展示、3 秒出。加载较慢时完整展示会延长 |

日常调整集中在 [Sounds](../Assets/Audio/07_Configs/Sounds)。下文用相对这个文件夹的路径，省略 .asset。更换循环音后重新入场试听。Unity 顶栏 Tools → Signverse → Audio 下可以运行「检查声音配置和输出」，也可以在 Play 中打开「实时监听」。

## 可选静音配置

已移除全部 11 个合成 WAV。以下 17 个声音的触发位置和参数保留，主素材为空，不会发声。要启用时给相应的 SO 拖入自己的录音即可。

- 背包 — Foley/Backpack。
- 环境 — Environment/ForestWind、Industry 为循环底声，Leaves、Distant 为随机单次音。
- 教学 — Tutorial/TutorialOpen、TutorialStep、TutorialComplete、Arrow。
- 界面 — UI/Hover、DragValid、Unequip、Denied、NoBolt、Detail、Bookmark。
- 漫画翻页 — Cinematic/Page。

**另外四个空位** 已接触发逻辑，默认静音。拖入主素材即可。循环素材只放在已管理停止时机的配置上。

| 配置 | 触发 | 选音 |
|---|---|---|
| Player/ChargeLoop | 蓄力进入持续阶段，松开或取消停止 | 循环，避开已有蓄力起音 |
| Player/ChargeRelease | 蓄力后成功起跳 | 单次，会与 Jump、Boost 叠加 |
| Player/FlightLoop | 万向移动持续期间 | 循环，已有 Flight 起音 |
| Narrative/Type | 叙事文本逐字显示时可见字符数增加 | 短音，整段直接出现的页面不逐字响 |

**沿用旧录音，但建议核对的新用法**

- Player/Flight 统一为 `11-万向移动触发.wav`，消除旧玩家预制体错用实验室 BGM 的问题。Player/Grip 复用爬梯声，Player/CloakExit 借用破风声。Player/Death 在角色死亡时播放。
- UI/MimicLoop 用已有的 mystery select，按 M 进入准备时开始，成功、取消、读档或禁用时停止。Mimic 和 MimicExit 分别管成功与退出。UI/LinkedBackground 与 UI/LinkedSecond 分别管第一和第二章联动底图。Cinematic/MenuInstall、MenuConfirm 保留菜单原录音，可独立换。

## 调一个声音

打开 [Sounds](../Assets/Audio/07_Configs/Sounds) 下的资产，Inspector 底部有「试听主素材」「随机试听」「停止」。试听用于选素材。最终音量还要在关卡里听，那里会叠加玩家设置、距离、演出状态和动作相对音量。

| Inspector 字段 | 用法 |
|---|---|
| 主素材、随机候选、避免连续重复 | 主素材也参与抽取。只想听新音时清空旧候选。音乐和场景固定循环使用主素材 |
| Volume | 0 静音，1 原音量。先改这一项，再考虑整组 Mixer |
| Pitch、Random Pitch、Pitch Range | 1 为原速。轻微变化可试 0.97 到 1.03。音乐、节奏严格的长音保持关闭 |
| Output | 拖入 Signverse_Audio 的末级组。复制用途相近的 SO 最快 |
| Loop | 动作踩点、点按、拾取关闭。持续环境、旋涡、蓄力循环开启 |
| Cooldown、Max Instances | 同一 SO 两次触发最小间隔，单位秒，以及同时播放上限。过密先试 0.08 秒、2 个 |
| Priority | Unity 声源优先级。数值越小越优先。声源池满时还有独立的并发限制 |
| Spatial Blend、Min Distance、Max Distance | 0 为 2D，1 为全空间声。传入发声物体时生效。空间化的机关警告和机器声超出 Max Distance 会跳过，避免远处声音抢占 |
| Note | 给自己写替换说明。补完素材后可更新备注 |

**加一个新声音** 在 Project 中右键 `Create → Signverse → 音频 → 声音`，或复制相近 SO。动画、关卡环境和支持 SO 的组件可以直接拖入。要替换一个全局用途，去 [Banks](../Assets/Audio/07_Configs/Banks) 找对应 Cue，改 Sound。Legacy 是旧资源匹配键，保留原引用。Custom 可能由旧素材、场景或动作直接引用，只往表中加一行不会自动生成新触发条件。

## 直接在动作 SO 里配声音

停步和跑步转身的刹停接触选 SurfaceStop，后续换脚选 Footstep。两者的声音 SO 都留空，由脚下地面决定录音。避免在同一次接触重复叠加摩擦和脚步。

以 [Grounded_TurnToRun](../Assets/Animation/Player/Actions/Ground/Grounded_TurnToRun.asset) 为例。

1. 在 [动作文件夹](../Assets/Animation/Player/Actions) 打开动作 SO，展开「声音事件」。修改第 2 条脚步事件或点 + 新建。确认新行的相对音量大于 0。
2. 把「触发时间」放到脚落地承重的那一帧。此处 0.5 是完整 19 帧中的第 9.5 帧，早于第 10 帧的可切换点。可按归一化时间、秒或帧调。若片段从 0.5 开始播放，0.2 会在循环绕回后才到达。循环用小于 1 的时间。非循环要落在实际播放区间内，尽量提前一帧，避免被下一动作打断。
3. 地面脚步选 Footstep，勾选「仅接地时」，**声音 SO 留空**，让 PlayerSFX 按当前脚下的 Tag 选择 [StepNature、StepWater 或 StepOther](../Assets/Audio/07_Configs/Sounds/Surfaces)。然后调「相对音量」。例如 0.5 只让这一次的声音减半。换时机后重新进入这个动作。
4. 打开「实时监听」观察。动作被打断、角色死亡或对象禁用后，旧事件不会再发声。不要往同一份 .anim 重复加声音事件。循环 SO 会被动作事件跳过。

| 类型 | 什么时候选 | 声音引用 |
|---|---|---|
| Sound | 装备碰撞等固定单次音。可勾「仅接地时」 | 必填 |
| SurfaceStop | 急停和跑步转身的刹停摩擦，必须接地 | 留空自动取 StopNature、StopOther 或 StopWater |
| Footstep | 必须接地。沿用 Nature、Water、Other 三类，没有新增细分 | 留空自动取地面，也能给该次固定用音 |
| Ladder | 在梯子上或翻越时。不要勾「仅接地时」 | 填 Climb、Grip 或 Vault 等 |

| 已配置动作 | 归一化时间 | 含义 |
|---|---|---|
| Ground/Grounded_RunStart | 0.3023 | 起跑右脚第 13 帧 |
| Ground/Grounded_RunLoop | 0.1333、0.6333 | 普通跑左、右脚第 2、9.5 帧 |
| Ground/Grounded_FastRun | 0.2857、0.7857 | 快跑左、右脚第 4、11 帧 |
| Ground/Grounded_RunStop | 0.0625、0.1375、0.2500 | 第 5 帧左脚摩擦，第 11、20 帧右、左收步，逐步减轻 |
| Ground/Grounded_TurnInPlace | 0.0545、0.2364、0.4000 | 原地转身右、左、右第 3、13、22 帧 |
| Ground/Grounded_TurnToRun | 0.0789、0.5000 | 第 1.5 帧支撑脚摩擦，第 9.5 帧右脚踩地 |
| Landing/Landing_MovingLight | 0.0870、0.2717 | 第 4 帧左脚承重、第 12.5 帧右脚踩地，完整片段 46 帧 |
| Landing/Landing_MovingHeavy | 0.3068、0.6591 | 第 6.75 帧左脚承重、第 14.5 帧右脚踩地，完整片段 22 帧 |
| Climb/ClimbUp | 0.138、0.655 | 向上接触 |
| Climb/ClimbDown | 0.069、0.586 | 向下接触 |
| Climb/EnterTop、ExitTop | 0.450、0.278 | 下梯抓握为新增，上梯翻越沿用接触时机 |

**哪些声音由玩法触发** 成功起跳、冲刺、飞行、蓄力、隐身、死亡、真正触地和背包变速分别由玩家代码判定。蓄力途中切跑步姿态不会重新播起音。轻重落地由触地时的垂直速度决定，PlayerSFX 保留 0.15 秒防重播。不要在落地动作里再加同一声。改背包碰撞响度用 Foley/Backpack，改触发灵敏度看 PlayerSignSway 的速度变化判定。

## 轻重落地与脚步响度

在 [AirAndLandingSet](../Assets/Animation/Player/Actions/Sets/AirAndLandingSet.asset) 调 **Heavy Landing Speed**。触地时下落速度达到 28 m/s 就用重落地，调低会更容易触发。原地和移动共用这个分界，动画和声音一起变化。

在 [Surfaces](../Assets/Audio/07_Configs/Sounds/Surfaces) 选相应的声音 SO。Ground 是物理层，选音看脚下碰撞体的 Tag。

| 地面 | 跑步与收步 | 轻落地 | 重落地 | 刹停摩擦 |
| --- | --- | --- | --- | --- |
| 泥地 Nature | StepNature | LandNature · GravelSteps153 | HeavyNature · GravelSteps64 | StopNature · gravelStop |
| 铁板 Untagged 及默认地面 | StepOther | LandOther · MetalSteps18 | HeavyOther · MetalSteps20 | StopOther · metalStop |
| 水面 Water | StepWater | LandWater · special water (4) | HeavyWater · WaterSteps10 | StopWater · WaterSteps06 |

泥地和铁板分别采用早期 3C Demo 的 Earth 和 Metal 配置。旧版 LightLand 对应轻落地，MiddleLand 对应重落地，翻滚声 fallroll 不参与。水面沿用标示界的轻落水声，另外两条从 WaterSteps 中选取。

- **落地与摩擦响度** 在对应 SO 调 Volume，音高固定为 1。按导入后的最大 150 ms K 加权能量校准，同一档位各材质对齐。重落地使用独立录音，比轻落地高约 4.5 dB。
- **声音晚于动作** 先检查主素材开头的静音。泥地和铁板的落地、摩擦录音设了「跳过主素材开头 (ms)」，试听与游戏会同时生效。换录音时先归零，避免切掉新素材的起音。
- **移动落地** 首次触地由 Brain 判定轻重，PlayerSFX 选音，后续脚步由各自的动作事件重新查地面。两段动作都在第 20 帧结束，下一步由跑步循环接管。松键、转身或起跳切出动作后，剩余踩点随即失效。

- **整类脚步** 用 StepNature 或 StepOther 的 Volume 调。两类随机音高都设为 0.95 到 1.05。
- **某条录音特别响** 展开「脚步逐条校准」，找到对应录音，降低「衰减 (dB)」的数值。0 dB 保持原音量，越负越轻。单击「随机试听」对比，试听和游戏共用校准值。
- **换录音** 校准按录音引用匹配，调整候选顺序不会串值。换素材后也更新对应的校准行，从 0 dB 开始往下调。原速下普通地面和铁板共 9 条录音已按同一短时响度校准。
- **所有脚步** Mixer 的 Footstep 组已加 4 dB，给偏轻的素材留出增益，水面脚步做了等量补偿。停步摩擦走 Footstep 组，落地走 Movement 组。调整单条脚步时保持组增益不动。

## 关卡、音乐与旋涡

[Levels](../Assets/Audio/07_Configs/Levels) 中的 Scene Index 对应 Build Settings。主菜单 00_Menu 的 Music 为 Music/Menu。01_NightForest、02_Signverse 的 Music 有意留空，按现有场景区域进音乐。想一加载就播放，直接拖入 Music SO。Crossfade 是入场切曲秒数，默认 1.5。

- **换曲** 到 Sounds/Music 改 Menu、Night、Factory、Upper、Lab 的主素材。Castle 也已备好。采用两路 BGM 交叉淡化，默认再次触发同曲不断头。重进旧曲可以从本次运行保存的播放点续播。
- **加音乐区** 在带 Trigger 的物体上挂 BGMTrigger，拖 Sound，勾 Play As Loop，声音 SO 自身也要勾 Loop，Output 选 BGM。穿过后继续播就关闭 Only Inside。只在范围内听就开启 Only Inside，取消 Trigger Only Once 以支持往返。范围叠加时 Priority 大的优先，同值以最后进入为准。Fade In 控制进区换曲，Fade Out 在退出最后一个范围区时生效。Resume 为记忆进度，Restart 为每次强制从头。单独淡出音乐可用 TriggerFadeOutSFX。
- **铺环境** Ambience 数组放循环底声。Random Sounds 放单次点缀，Interval 当前 15 到 38 秒，仅正常游玩时触发。只想关掉一层可移除对应数组项。场景内原有 Machine、Press、Portal 等局部声保留原摆位和衰减，改录音在 Environment，改局部响度和听距看原 AudioSource 或 ProximityDistanceSFX 的 Max Volume、Audible Distance。
- **改旋涡** 打开 [切换场景标识](../Assets/Prefabs/Ckpt/切换场景标识.prefab) 的 TriggerScenePortal，编辑「旋涡音效 SO」「淡入（秒）」「完整展示（秒）」「淡出（秒）」。留空退回分类表 Vortex，想静音就把对应 SO 的 Volume 设为 0。旋涡增益跟画面透明度走，旧场景淡出，新场景淡入。加载未完成会延长完整展示，音频随画面结束。
- **改机关或拾取** Mechanism/Aim 是瞄准预警，FloorCharge 是电地板预警，两者沿用同一份旧录音，可分别换。Electric、Fire、Door 对应通电、发射和开门。Pickup 里按物品找对应 SO。单个拾取物有「拾取音效覆盖」时优先用它。

## 整体混音和音量设置

打开 [Signverse_Audio.mixer](../Assets/Audio/00_Mixer/Signverse_Audio.mixer)。调一个动作改事件相对音量，调同一种声音改 SO，调一类声改 Mixer 子组，调某种演出时的压低程度改快照。混音器中的组名和 Exposed Parameters 参与代码查找，请保留。

| 玩家设置 | 影响的声音 | 配音时选择的末级组 |
|---|---|---|
| 总音量 | 所有输出 | 仅调 Master，不给 SO 直接选 Master |
| 音乐 | BGM 和演出音乐 | BGM、CinematicMusic |
| 音效 | 玩家、机关、拾取 | Footstep、Movement、Ability、PlayerFoley、Interaction、Machinery、Warning、Pickup |
| 音效也控制 | 独立演出轨，绕开场景淡出 | Transition、Cartoon |
| 环境 | 全局底声、场景空间声 | GlobalAmbience、LocalAmbience |
| 界面 | 按钮、配装、教学、叙事 | Interface、Tutorial、Narrative |

主菜单和游戏暂停主面板左下角都有「音量设置」。Esc 先收起音量设置。五个值保存在本机 PlayerPrefs 的 `SV.Volume.*`，跨章节和读档保留。只调小音乐不会让旋涡消失。调低音效或总音量会影响旋涡。

**快照优先级** 为 Transition → Pause → Death → Narrative → Tutorial → Gameplay。进入约 0.3 秒，回到正常约 0.4 秒。暂停也能渐变。调快照时改 MusicState、EffectsState、EnvironmentState、UIState 和环境低通，保留玩家音量与 WorldFade 的独立控制。

| 快照 | 音乐 / 音效 / 环境（dB） | 备注 |
|---|---|---|
| Gameplay | 0 / 0 / 0 | 正常游玩 |
| Narrative | −6 / −10 / −10 | 阅读叙事，环境高频收窄 |
| Tutorial | −4 / −4 / −6 | 留出提示声空间 |
| Pause | −12 / −80 / −16 | 保留按钮反馈 |
| Death | −8 / −6 / −12 | 降低场景干扰 |
| Transition | WorldFade 控制场景总线 | 完全遮挡时 −80 dB，独立旋涡仍响 |

## 排查和交付检查

- **找不到声音** 用「实时监听」看当前状态、地面类别、最近事件和正在发声的条目。窗口的静音针对管理器动态声源，场景原有固定声源请用 Mixer 的 Mute 或 Solo。结束记得点「恢复监听」并解除 Mixer 的静音。
- **有时没响** 依次查主素材、Volume、Output、动作事件时间和接地条件、Cooldown、Max Instances、空间距离。满员丢弃持续上升时再调 [SV_AudioManager](../Assets/Resources/SV_AudioManager.prefab) 的声源预算。当前为 42 路音效加 2 路音乐，跨场景自动创建，无需再拖进关卡。
- **声音重复** 检查是否在 .anim、动作 SO、玩法代码三处配置了同一声。已有脚步、爬梯和翻越音已转到动作 SO。兼容入口保留，日常调整只需改上述资产。
- **新建关卡** 右键 Create → Signverse → 音频 → 关卡音景，设置 Scene Index 后加入管理器的 Levels。新建分类表要加入 Banks。只改现有声音无需动管理器。

### 最短试听路线

- [ ] 主菜单将音乐调至 30%，开合音量页，进夜林后再确认音量。
- [ ] 普通跑、快跑、急停、连续转身、爬上爬下，在三类地面上检查脚步切换，急停和转身也应听到脚步。
- [ ] 移动蓄力、冲刺、死亡复活，确认循环停止，旧动作不会补响。
- [ ] 教学拖动、查看详情、M 选择与退出、叙事、暂停与回顾切页，注意重复或过响的提示。
- [ ] 通过第一章出口，完整听一遍旋涡。第二章检查音乐、环境、近处机关与存档恢复后的声音。

### 开场魔音验证

在正式场景副本中验证了直接运行夜林、从主菜单开始新游戏两条路径。开场音乐在首帧启动，若演出声源全忙，每 0.2 秒重试一次，直到成功或开始离场。翻页不会重启。实时监听中应能看到 Cartoon 组里的 bgm开场魔音。如需调节，请检查游戏内的总音量和音效滑条，再看 CartoonOpen 的 Volume。

在独立 Unity 测试场景中使用实际音频管理器、漫画和旋涡控制器，验证两处均加载同一录音、开场音量渐入、翻页不重播、退出渐隐、禁用停止，以及章节转场 3 + 5 + 3 秒的音量变化。未在正式关卡内人工试听。

### 第一版音频系统的自动验证范围（移除合成音前）

Unity 2022.3.62f2c1 独立副本，三个正式场景含预制体实例共 136 个原场景声源，未分组 0。检查了 86 个分类声音、12 个动作事件、5 个预留空位。验证了 SO 试听启动、音量滑条、并发限制、旧播放句柄失效、同曲续播、时间暂停时的状态切换、角色死亡禁止动作音、复活后 Animancer 跨过时间点发声、重入不累加事件、打断后旧回调失效。通过入口组件调用第一章到第二章转场并检查场景总线恢复。未进行完整人工游玩、主观听感评审或独立玩家构建验证。

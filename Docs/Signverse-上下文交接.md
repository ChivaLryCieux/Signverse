# 标示界 Signverse 开发上下文交接

整理于 2026-12-13，覆盖项目初审、玩家动画迁移、角色与背包、技能 UI、地形交互、B1 / T2 梯子对位。这里记录的是这轮对话结束时的工作区，含尚未提交的内容。以后读取时，先看下面两节，再按正在做的任务跳到对应章节。用户之后的明确决定优先，资产数值要和当时的场景实例复核。

## 1. 下次接手先读

**最近做到哪里**　移动＋跳跃组合 `12-mj` 已接通分段梯子 Prefab 和共享 SO，梯底直接接爬升，梯顶自动转身接 T2，B1 正反播都已弃用，向下触地当帧强制 Idle。两关共 12 架梯子已放置独立锚点。最近一轮的主要成果是角色身体在动作中贴合梯面、平台和鞋底。**手部 IK 仍未实施**。下一次如果用户说“继续梯子”，先找出他说的具体梯子、方向和动作阶段，再看第 7、8 节。不要重新选片或把旧翻越的强制位移接回来。

**交互原则**　这是 PC 键鼠解谜游戏。主要挑战是读懂标志和搭配能力，操作应宽容。保住 UI → 配装组合 → 技能执行条件 → 身体动作的关系。手感和动画都可以优化，动作表现不能擅自授予能力。

**协作习惯**　中文交流。用户明确要求在这个项目里不要使用 Computer Use 控制电脑。可用工程文件、CLI、可用的 Unity MCP、隔离工程的无界面批处理。设计有重要分歧且用户要求讨论时，用 grill me 追问。用户明确说直接实施或不要打断时，沿已确认决策推进。不要把设计文档里的旧任务当成新授权。保护工作区已有的修改、暂存内容、场景覆盖和 Unity 的 GUID。交付时按重要性说明改动、调参位置、验证和局限。

### 最容易被旧上下文带偏的决定

| 早期说法 | 当前有效的做法 |
|---|---|
| Inside 助跑跳锁空速、空中不能转向 | 离地继承可继承水平速度，之后受减弱的空中控制力影响。空中能快速转身，没转完落地也要补完。 |
| 所有转向都用动画 | 地面原地及跑步转身使用动作与平滑补角。空中使用程序化偏航，T2 入梯独占自身转身。禁止左右硬翻。 |
| 没有 Move 就完全不能转身 | 无 Move 也允许地面原地转身瞄准，但不授予跑动。蓄力释放等立即使用有效目标朝向。 |
| 落地严格沿用 Inside 的窗口 | 轻、重**移动落地**都允许跳跃 CD 就绪时立即起跳。原地落地仍有窗口，不加提前按键缓存。 |
| 13 快跑保留原片，别改手臂 | 后来又明确要求快跑姿势优化。保留原版，正式快跑循环已指向独立放松手臂版，共享转身。 |
| 梯子暂不改，或仍在选片 | 梯底 W 直接爬，B1 正反播都已弃用，向下触地当帧强制 Idle。梯顶 S 背向也会自动转身接 T2。两关是 4＋7＋1，最初只搜主 Prefab 漏了另一份。 |
| 路牌由 Magica Cloth 驱动 | 现用程序化速度突变和衰减正弦。检查场景覆盖，避免同一根骨骼同时被两套逻辑写入。 |
| 右键详情，点其他图标切换 | 两栏只用左键单击开详情，拖放不弹。详情打开时任意鼠标点击或 Esc 关闭，模仿选目标期间禁用详情。 |

## 2. 工程地图与历史资料

- 工作区为 `D:/private/标示界Signverse/Signverse`，Unity `2022.3.62f2c1`。PC 键鼠优先。旧触屏代码仍可见，不代表本轮验收平台包含移动端。
- [Build Settings](../ProjectSettings/EditorBuildSettings.asset) 的顺序为 [主菜单](<../Assets/A-Scenes/主scene/0--开始界面.unity>) → [夜晚林间](<../Assets/A-Scenes/主scene/1--夜晚林间 【修改】.unity>) → [进入标示界](<../Assets/A-Scenes/主scene/2--进入标示界【最终】.unity>)。同名测试场景很多，排查前先确认路径。
- [正式玩家 Player Bundle更新版](<../Assets/Prefabs/Player/Player Bundle更新版.prefab>) 的 `PlayerModel` 是主要调参入口。[正式角色模型](../Assets/Animation/Player/最终角色模型.fbx) 提供目标 Humanoid Avatar。运行中使用 CharacterController，世界 X 水平、Y 竖直，LateUpdate 最后归回 Z=0。
- Inside 动作源为 `D:/private/My_Unity_file/Inside_Anim/`，看根目录的《基础3C动作与调参手册.md》，原始骨骼曲线与 Humanoid 成片分别在 `Assets/InsideStudy/GeneratedHumanoid/GenericSource` 和 `Animations`。跑酷参考工程为 `D:/private/My_Unity_file/3C_Pro_Version/`，主要参考空中控制、音频 SO、Mixer、Gizmo 和 Animancer 管理。
- [飞书设计页](https://icny3xbna418.feishu.cn/wiki/MKeuwvV9fiWYEpkJRM8cIJZkn6z) 曾用飞书 CLI 选读，旧方案记录当时版本 26989。需要最新设计时重新读取核心章节，授权失效时按用户要求提供网页授权入口。过时剧本和学习笔记不必通读。
- [初审清单](../Signverse-PC工程评估与修改清单.md) · [PC 改造 V2](../Signverse-PC改造方案V2.md) · [Inside 合并设计](../Signverse-Inside玩家动画合并设计.md) · [当时的迁移与重烘记录](../Signverse-玩家动画合并修改记录.md)。这些保存了历史依据，早期的空速、梯子和 UI 约定已被上表更新。

## 3. 角色动作与技能如何接起来

1. [PlayerCC](../Assets/Scripts/Player/PlayerCC.cs) 管输入、控制对象、重力、碰撞、姿态与地面起跳 CD。Update 刷新姿态，调用 Brain.PrepareInput，再执行技能和选择动作。LateUpdate 由 Brain.FinishFrame 应用位移。暂停、死亡、代理切换要检查原有锁定与复位。
2. [SkillController](../Assets/Scripts/Player/SkillController.cs) 按配装调度每个角色自己的技能运行实例。卸装调用 OnUnequipped。共享 SO 存配置，当前阶段、抓住哪架梯子、计时和回调归玩家实例。
3. [Brain](../Assets/Scripts/Player/Animation/Core/PK_PlayerControllerBrain.cs) 选择地面、空中、落地与特殊动作。[状态机](../Assets/Scripts/Player/Animation/Core/PK_StateMachine.cs) 控制 Animancer 播放、打断窗口、动作版本与延迟结束事件。[根运动转交](../Assets/Scripts/Player/Animation/Core/PK_RootMotionRelay.cs) 传递动画位移与旋转，避免两处重复移动胶囊。
4. [身体表现](../Assets/Scripts/Player/Animation/Core/PlayerBodyPresentation.cs) 接收实际技能执行产生的冲刺、飞行、蓄力遮罩、音效和粒子请求。新梯子由 Brain 单独调度。Animator 仍承载骨架和 Avatar，不能当冗余组件删掉。UI、机关及历史测试对象保留各自动画路径。
5. [动作资产根目录](../Assets/Animation/Player/Actions/) 下，`Clips` 存片段，`Ground / Takeoff / Air / Landing / Climb` 存单动作过渡，[Sets](../Assets/Animation/Player/Actions/Sets/) 存普通与快速地面集、起跳集、空中落地集和 AbilitySet。替换动作时沿实际引用逐级追到 Clip，别只按片名搜索。

### 手感基线

Inside 手册记录的参考值为重力 −20 m/s²、下降倍率 3、原地跳 2 m、助跑跳 2.5 m、移动起跳水平速度 6 m/s。移植保留了标示界的物理尺度。标示界普通 4 m 跳按下表估算，起跳约 14.14 m/s，同高往返约 1.01 s，触地约 17.89 m/s。调大下降倍率会连带改变重落地触发频率。

| 调参入口 | 这轮正式值与规则 |
|---|---|
| PlayerCC 顶部 | 重力 −25 m/s²，下落倍率 1.6，碰顶速度 −0.5 m/s，地面起跳 CD 0 s。这里是脚本重力。跳高单独取技能 SO，起跳速度为 `sqrt(-2 × gravity × jumpHeight)`。 |
| [Move 技能](../Assets/SkillAssets/Move/) | 10 标准 6 m/s，12 移动＋跳跃 6 m/s、爬梯 1.5 m/s，13 移动＋冲刺 9 m/s。11 万向移动等特殊组合保留专属机动。 |
| [Jump 技能](../Assets/SkillAssets/Jump/) | 20 普通跳 4 m，21 蓄力跳目标高度 2 m、蓄力影响横向推进，22 三段跳每次 3 m，23 喷气跳按蓄力变化。CD 从成功地面起跳开始计时，22 空中续跳看剩余次数。 |
| 空中与落地 | 获得 Jump 才能主动起跳。走下平台、被动坠落也要能进 Fall、空中循环及原地/移动 × 轻/重落地。重落地速度阈值 19.3 m/s，摔落死亡另看 PlayerDeath 的高度阈值 20 m。 |
| Brain | AccelerationTime 0.12 s，AirControl 0.5，AirTurnDuration 0.14 s。普通空中加速度按 MoveSpeed × AirControl / AccelerationTime 计算。[PK_JumpMotion](../Assets/Scripts/Player/Animation/Core/PK_JumpMotion.cs) 积分后返回本帧位移。松键保留档位内惯性，反向先减速再加速。 |

[PlayerCC Inspector](../Assets/Scripts/Player/Editor/PlayerCCEditor.cs) 提供跳跃估算、技能和阈值跳转、运行状态。清理只处理失效字段和状态快照，保留仍有引用的功能。[GM](../Assets/Scripts/GM.cs) 仅编辑器 Play 自动出现，左上角滑条 0～2 倍，复位到 1 倍，暂停菜单优先，Build 不带。详见 [PlayerTuning](PlayerTuning.md)。

## 4. Avatar、跑步和背包

### 踮脚问题曾经怎样排查

- 只改目标 Avatar 或压低 Idle 不能解决源参考姿态问题。Inside 的 `InsideStudyHumanoid.cs / CreateAvatar` 曾把 Ankle → Ball 参考轴拉平。校准版保留绑定姿势约 42° 的向下倾角。源 Avatar 决定如何把原始骨骼运动读成 Humanoid 肌肉曲线。已烘的 .anim 不会因复制源 Avatar 自动改变。
- [三角色对照场景](../Assets/Animation/Player/IdleComparison/IdleRetargetComparison.unity) 左侧原始男孩骨架，中间经 HumanPose 实时映射到标示界，右侧正式片段。进入 Play 后看脚部，切换源 Avatar 与旧片段。原始资源和 [校准源 Avatar](../Assets/Animation/Player/IdleComparison/Source/BoyAvatar_BindFootPitch.asset) 都保留。
- 先重烘 0587 IdleB，再重烘当时 14 个正式 SO 对应的 13 个跑步、转身、起跳、空中和落地片段。回写的是左右小腿扭转、脚踝屈伸、脚扭转共六条肌肉曲线，保留 GUID、根曲线、区间、事件与循环设置。后加的梯子片段不在这批内。
- [三角色截图](IdleRetarget/ThreeRigs.png) · [夜林对比](IdleRetarget/ForestPlayer.png) · [鞋底采样](IdleRetarget/SoleSamples.csv) · [动作采样](LocomotionRetarget/FootPose.csv) · [关卡动作图](LocomotionRetarget/PlayerActions.png)。旧测夜林左右脚下石面不同，仍有约 7 cm 单脚悬空。胶囊贴地和逐脚地形 IK 需要分开判断。
- 常跑 [1059_RunA_Loop](../Assets/Animation/Player/Actions/Clips/1059_RunA_Loop.anim) 加强肘弯、收回大臂前摆。13 快跑 [Grounded_FastRun](../Assets/Animation/Player/Actions/Ground/Grounded_FastRun.asset) 现指向 [FastRun_RelaxedArms](../Assets/Animation/Player/Actions/Clips/FastRun_RelaxedArms.anim)，缓和手臂内收、前摆贴脸、后摆挤压与手背上翻。原始 [快速奔跑](../Assets/Animation/Player/快速奔跑.anim) 保留供比较。

### 背包二级动作

- 历史工作流涉及 Blender、ARP、肩带权重、硬壳分骨、末端 Tip、Magica Cloth，再转到程序化路牌。当前正式模型可查到 Backpack_Shell、Upper、Lower、BottomRoll 和 Sign_Left / Center / Right。硬质件要让整件随骨旋转，路牌根固定在插口，横杆整条随短骨动。排查导出时对比关节 Transform 和权重，不能只凭 Unity 画出的父子连线认定支点偏了。原始 .blend 保存位置本轮未核实。
- [PlayerProceduralAnimation](../Assets/Scripts/Player/Animation/Core/PlayerProceduralAnimation.cs) 引用骨架，按父子层级处理四根背包骨的弹性。正式 Prefab 中下半部的 frequency 为 4.4、dampingRatio 为 0.8、maxTravel 为 0.003、maxAngle 为 2.8°。增加位移/角度上限可扩大幅度，减小阻尼比会延长回摆。调参先排查场景是否也有 Cloth 写同一根骨。
- [PlayerSignSway](../Assets/Scripts/Player/Animation/Core/PlayerSignSway.cs) 读取实际水平速度和竖直速度。0.09 s 窗口内水平变化达到 3.2 m/s 或垂直变化达到 6 m/s 触发，间隔 0.12 s。局部 X 轴、振幅 10°、4.2 Hz、0.85 s 收敛。三牌起始错位最多 0.065 s，时长和频率随机比例 18% / 8%。后续手部 IK 计划接在程序化动画侧。


## 5. 技能图标、详情与构限提取

[五个图标 SO](../Assets/SkillAssets/UIIcons/) 分别为 01_Move、02_Jump、03_Dash、04_Cloak、05_Mimic。[SkillIconDefinition](../Assets/Scripts/UI/SkillIconDefinition.cs) 保存可共享的图标定义。[PickupUIController](../Assets/Scripts/UI/PickupUIController.cs) 关联场景对象、左右槽位与当前配装。[PickupUISlotView](../Assets/Scripts/UI/PickupUISlotView.cs) 处理图标交互。改美术先查图标定义，查组合效果沿实际装备和技能 SO 追踪。

- **开详情**　左边已装备、右边已解锁的图标都只用左键单击。右键入口已取消，拖拽松手不弹窗。完成模仿后，黑色图标仍显示模仿者自己的说明。
- **关详情**　打开后任意位置点击鼠标或按 Esc 关闭。用 [SkillDetailDismissLayer](../Assets/Scripts/UI/SkillDetailDismissLayer.cs) 拦截点击，点另一图标也只关闭当前详情。Esc 曾失效，排查顺序为 `PickupUIController.Update → HandleHudShortcuts → Keyboard.current.escapeKey.wasPressedThisFrame → HideDetailPanel`，再查 [PausePanelController](../Assets/Scripts/UI/PausePanelController.cs) 是否检查 `BlocksPauseEscape`。详情关闭的同一帧不能又弹暂停。Tab 控制 HUD 可见性。
- **按 M 无反应**　先看构限提取是否已解锁，且已从左栏卸回右栏。装备中会直接返回。M 进入准备模仿阶段，此时两栏详情都禁用，左键选择右栏有效的其他技能。检查 `ToggleMimicTarget → BeginMimicTargetSelection → CompleteMimicTargetSelection`。处于选目标中再按 M 直接取消选择。已完成模仿后按 M 清除目标、或实际修改配装时，要通过 `CanModifySkillLoadout` 的 Nature / Water 地面条件。
- **跨关**　[SaveData](../Assets/Scripts/Save/SaveData.cs) 已有已解锁物品、装备槽及占用、第五槽、模仿目标、螺栓数和已解锁技能 ID。设计要求全程继承。要同时核查过关前写入、下一场景恢复顺序、读档、重复拾取和 UI 重建，不能只凭存档字段判定已验收。

## 6. 墙、陡坡、贴地与向后弹飞

用户的原始录屏为 `D:/OBS录屏/2026-12-12 20-50-48.mp4`。遇到“弹飞”和“跑步、Fall 反复切换”要分两路排查。

**反弹原因与修正**　胶囊被斜面或墙挤出时，实际位置差中会混入碰撞纠正。若把整段位移除以帧时间当作离台初速度，极短一帧的倒退就会延续到空中。保留 `ActualHorizontalSpeed` 反映实际运动，离台用 `InheritableHorizontalSpeed`。逐次 Move 只累计与请求同向、幅度不超过请求的水平分量，撞墙清掉被挡的水平惯性。复现时一起记录请求位移、实测位移、可继承速度和接地变化。

**防抖与贴地**　[PlayerObstacleProbe](../Assets/Scripts/Player/PlayerObstacleProbe.cs)、PlayerCC、Brain 和 [PlayerDeath](../Assets/Scripts/Player/PlayerDeath.cs) 需一起看。修正接触判定和移动顺序，避免只给动画增加冷却。

1. 沿尝试移动方向从头、腰、膝附近（约 90%、50%、25% 高度）发射射线，加坡脚、必要的坡面切向检测及略收小的胶囊扫掠。过滤自身、Trigger 和已忽略的碰撞对。优先判断身体阻挡和阈值内的低矮台阶。连续坡面按 XY 行走方向计算，陡于 CC 坡度限制的面按墙处理，阻止继续向内跑，允许掉头。空中仅限制 X，保留 Y 方向运动。
2. 地面移动分快速上坡抬升、水平移动和重力下贴处理，长步分段，最多 6 段。判断脚底是否仍有可行走支撑。辅助贴地限于刚才接地的普通移动，不把主动起跳、攀爬、翻越等拉回地面。真正的悬崖允许正常进入 Fall。死亡高度统计也要避开攀爬位移。
3. 夜林约 X = −113.65 的岩石曾将角色推离游戏平面约 0.057 m。若前方和脚下检测仍从偏离的 Z 开始，会错误丢失支撑。检查检测前的平面投影，不能只看帧末归零。
4. **调参**　PlayerModel → PlayerCC → 地面贴合与前方障碍。地面 Offset 正式玩家 Prefab 0.40 m（夜林实例另有同值覆盖，第二关继承 Prefab）、下贴速度 4 m/s、前方余量 0.04 m。CC 坡度限制 52°、台阶 0.30 m、Skin Width 0.08 m。碎石路可按 0.02 m 步长试调 Offset，同时复测悬崖。接地 Gizmo 偏移只改画线。Scene 中绿线畅通、红线受阻、脚下青线表示辅助下贴上限。

## 7. 最新实现详解 · 12-mj 梯子

新增梯子用 [Ladder.prefab](../Assets/Prefabs/Ladder.prefab)，根节点固定在梯顶。默认 5 段，每段 2 m，Inspector 输段数回车向下生成。BottomEntryTrigger 和 TopEntryTrigger 跟随站点与 SO 更新。平台在左时根节点 Y 旋转 180°。顶端地面可拖水平 Cube 或 Plane，上表面中心优先于 TopStandPoint。共用 [LadderDefaults](../Assets/Prefabs/LadderDefaults.asset)，单架可叠加顶部 Y 和下梯偏移。两关旧梯子保留原独立模型和锚点，共用新版参数和动作逻辑。

[入场与调参说明](LadderEntry.md) · [候选片并排预览](LadderPreview.html) · [主 Prefab](../Assets/Prefabs/Climbable.prefab) · [另一份 Prefab](../Assets/A-Scenes/TestLuo/Climbable.prefab)。预览是原始选片采样，正式效果还叠加了转身、胶囊绕边、身体对位和混合。

### 7.1 先确认走的是哪条代码

[12-mj](../Assets/Scripts/SkillSystem/SkillSO/12-mj.cs) 在存在 AnimationBrain 时读取纵向轴，过阈值后交给 `ReadLadderInput` 并返回。文件下半段另有无 Brain 对象的旧逻辑。老系统依赖 Trigger、射线和姿态判断，顶部还有独立触发器。现在的正式路径由 [LadderController](../Assets/Scripts/Player/LadderController.cs) 管范围和锚点，[PlayerLadderMotion](../Assets/Scripts/Player/Animation/Core/PlayerLadderMotion.cs) 管玩家状态。旧 ClimbTransitionTrigger、VaultTrigger 和 HandsTarget 不负责新路径。排查时先看技能是否装备、Brain 是否存在，避免改到旧分支。

### 7.2 逐架摆放与调参

夜林 4 架，第二关主 Prefab 7 架，另有 TestLuo 版本 1 架。实例有不同旋转、缩放和碰撞盒覆盖。配置时按实际平台和梯面确定世界位置，再转成本地锚点并调整各自 BoxCollider。**触发范围只决定能不能抓，身体路线由锚点决定。** 不要用 Trigger 中心吸附，也别把某一架的覆盖批量 Apply 给全部实例。

| 物体或字段 | 放置和计算 |
|---|---|
| BottomRung / TopRung | 下端放梯面与下方地面的交点，上端放梯面顶部。身体 X 随脚底高度在上下锚点之间插值，再减去 `Inward × BodyOffset`。 |
| TopStandPoint | 放在顶部平台能站稳的位置，Y 对齐脚底，X 放在平台内侧。其 X 比 TopRung 大则 Inward = +1，小则为 −1。两点 X 不能重合。 |
| TopFootOffset / SoleHeight | 上翻终点和下梯起点共用 `Stand.y = 参考面或站点 Y + SO 顶部偏移 + 本梯偏移`，默认偏移 0，正值抬高。胶囊脚底按 `bounds.min.y − skinWidth` 算。前掌到鞋底 0.068 m 用于视觉补偿，换鞋或模型再改。 |
| BodyOffset / HangDepth / FirstStep | 共享 SO 距梯面 0.40 m。上端挂点 `HighY = Stand.y − 2.05 m`，下端 `LowY = BottomRung.y + 0.23 m`。上端必须高于下端。 |
| DescentOffset / ClearEdgeAt | 仅 T2 中段微调，X 正向悬崖外，Y 正向上。默认动作进度 0.25 越过棱边。两端共用站点与挂点。 |
| BoxCollider | 必须启用、勾 Is Trigger，三个锚点齐全。选中梯子开 Gizmos，青色看梯面身体路径，绿色看平台站位与上翻，黄色看下梯。 |

调整顺序为先改共同站点，再调身体距梯面和挂点，最后调 T2 中间路径。只在底部提前吸附就先查 Trigger 和入口容差。实体碰撞会限制下移，不能靠负偏移强行穿地。

### 7.3 触发条件和状态交接

- 只有装备 1＋2 移动跳跃组合后才提交攀爬输入。从同一物理场景的有效梯子中按水平距离选最近的合格项。转身未结束、胶囊禁用、尚未释放上次退出方向时不重新进入。
- **底部 W → Climb**　接地，脚底上方 0.12 m 的脚踝中心转进 Box 本地坐标后必须在实际范围内。距梯底高度不超过 0.35 m，离身体路线水平不超过 0.65 m。胶囊擦边不足以触发。直接播爬升，贴梯和转向默认 0.15 s。两架过水梯子可取可站立水面为临时梯底，隐身穿水时尊重原碰撞忽略。
- **顶部 S → TopIn**　站稳，距 Stand 水平不超过 0.65 m、高度差不超过 0.30 m，仍在平台侧（外侧容差 0.04 m）。已面朝悬崖则直接播 T2。否则先进 TopTurn 默认 0.20 s 原地转向悬崖，再衔接 T2。
- **空中 W → AirGrab**　脚踝进入盒内、垂直速度 ≤ 0，脚底位于 LowY＋0.40 m 到 HighY 之间且水平在容差内。与地面直接爬升分开处理。
- **Climb → TopOut 或触地 → None**　入场途中松开会抓稳后待机。持续按上到挂点才翻越，向下过最后一阶只做竖直位移。实触地当帧强制切 Idle，退出后纵轴先回中才能重新抓梯。BottomReach 默认 0.65 m，悬空梯超出后转坠落。卸下组合、死亡、梯子失效或控制切换时重点检查 CancelLadder、步高、重力、姿态与输入复位。

### 7.4 正式片段和动作中对位

**梯上待机与距离修订**　ClimbIdle 原本用 0.033 s 的极短片段循环。现在只采样中点姿势，Speed 0，切换混合 0.15 s。12-mj 纵向输入默认 ≤0.10 停住，≥0.15 重新起爬。夜林新梯底端高出地面约 0.52 m，曾导致底部选旧梯、顶部选新梯。分段梯现在按 BottomReach 校准入口和第一步。上爬、下爬、待机共用 BodyOffset，骨盆微调 HipOffset 同时应用于三个状态，默认骨盆距梯面 0.455 m。详见 [梯子手册](LadderEntry.md)。

**上沿修订**　2026-12-13 的夜林测试快照同时有新旧梯子，分段梯的 TopStandPoint 低于实体平台约 0.18 m。新增 SurfaceTolerance 默认 0.30 m，仅分段梯未指定顶端地面时自动取站点附近最高支撑面。有效入口重叠时优先分段梯。下梯 T2 骨盆原本比循环偏向梯内约 0.44 m，现从起手到混合完成持续校正，直接从实际位置越缘。上翻 LiftStart 默认 0.46，在此之前胶囊留在挂点，骨架根按双腕中点补偿高度。之后再抬升、对脚。攀爬骨盆微调 HipOffset 默认 −0.055 m。

[AbilitySet](../Assets/Animation/Player/Actions/Sets/AbilitySet.asset) → [Climb 过渡 SO](../Assets/Animation/Player/Actions/Climb/) → 正式 Clips。原有爬升、下降和梯上待机循环继续使用。

| 过渡 | 片段与注意事项 |
|---|---|
| 历史 B1（已弃用） | [Ladder_B1](../Assets/Animation/Player/Actions/Clips/Ladder_B1.anim) 来自 0737 第 24 帧到第 0 帧反向采样，0.80 s。进出均无运行时引用。不要恢复退出时的反播和锚点拉回。 |
| EnterTop | [Ladder_T2](../Assets/Animation/Player/Actions/Clips/Ladder_T2.anim) 来自 0734_LadderClimbDownOnto_Facing_Slow，约 3.27 s，在约 80%（2.61 s）转出。正式片设置 `m_KeepOriginalOrientation = 0`，按动作进度只转身一次。不要再叠通用转身。 |
| ExitTop | [Ladder_Vault](../Assets/Animation/Player/Actions/Clips/Ladder_Vault.anim) 从旧崖边翻越复制，速度 1.3。保留 PlayVautingSFX 音效，去掉会额外给位移、重力或输入的旧事件。 |

Brain 在 Animancer 求值后通过 FinishFrame 统一驱动 CC.Move。上翻先抬高再横跨，预留约 0.045 m 越缘间隙，再落向站点。T2 先移出边缘再下探，按自身支撑帧重新分配时间。两向共享端点，各用自己的时间曲线。上翻按 SO 的 0.66～0.78 NorTime 区间匹配默认左脚。AlignBody 根据同一只脚的前掌、踝骨与站点偏差移动骨架根，踩实后保持 XY，转站立时约 0.151 s 释放支撑修正。排查脚底漂浮时，先看胶囊目标和碰撞，再看模型骨盆、鞋底与混合。后续加手部 IK 时避免再用手拉动胶囊。

## 8. 已有验证与下次回归

以下是此前调试留下的记录。本次只核对文档、源码、资产和已有输出，没有重跑 Unity。临时目录可能在重启或清理后消失。若要声明新版本通过，需针对当次变更重新验证。

分段梯子更新后，隔离测试另验证了 2 → 8 → 3 段、保存重载、Cube / Plane 与 SO 联动，新梯双向上下 4 条路线和原关卡 84 条路线。最新梯子细节以 [LadderEntry](LadderEntry.md) 为准。

### 怎样理解以前的数字

- 帧率测试在隔离环境里按 1/30、1/60、1/144 秒步进，比较状态切换、接触和终点误差。低帧主要暴露跨过窗口和单步过大，高帧容易放大微小位移换算成速度时的误差。部分地形问题另用 240 Hz 压测。它不能替代实际画面、输入延迟或不同硬件的性能测试。纯文档、图标替换等无需机械地跑三档。
- 梯子旧记录 `Temp/LadderWorld/routes.txt` 有 84 条通过路线。12 架 × 上下 2 向 × 3 档步长，另加两架水面变体的 12 条。上端终点最大误差约 0.005 m，下端约 0.012 m。这是胶囊结果。画面中的鞋底、背包、手掌接触需要另外看。
- 另在两个方向的代表梯子用正式角色和 Animancer 采样。曾检查错误朝向、松键、反向、取消复位、站点抬高 0.17 m 再以偏移抵消等。T2 下探早期曾出现约 0.57 m 的鞋底高度偏差，上翻末段曾低约 0.165 m，修正后代表样本在进度 0.99 附近约低 0.003 m。混合过程仍可能有差异。可查 `Temp/LadderSample/pose*.csv`，不要把某个采样点当作全关误差上限。
- 坡面旧案例中，60 Hz、9 m/s 下 20° 坡曾反复出现 12 次 Fall、11 次落地，修正后该例归零。另测正常 45° 坡、46° 陡坡停步、真悬崖和局部岩石。整理时 `Temp/SlopeCheck/check.log` 可见 REPRO 0/800、WALL CHECK PASS 31、JUMP CHECK PASS 132。覆盖特定条件，不能代表任意地形或全关通关。

### 建议按风险复测

1. **梯子**　无 12 不响应。装备后，盒外、脚踝入盒、背向梯顶先自动转、面向梯顶直接下依次试。上翻站稳后反向下梯，循环途中松开、暂停、换装，再测左右两种平台、水面与隐身。观察脚跟、手掌、路牌穿插和退出后重力。
2. **运动**　标准跑与 13 快跑分别顶墙、贴墙跳、反向离开，冲下缓坡和真悬崖。观察实际速度、可继承速度、姿态和 Fall 次数。空中反向快落地时确认转角收完。轻重移动落地分别测试 CD 就绪和未就绪。
3. **技能 UI**　两栏单击、拖动、右键、任意点击关闭、Esc 关闭后再按一次暂停。M 从右栏进入、取消、选定、装备、卸下、解除模仿。过关和读档核查配装顺序、模仿、螺栓、第五槽。
4. **表现**　GM 先 1× 观察，再慢放查接缝。对比标准与快速跑手臂、转身共用、鞋底、背包回弹与三牌错峰。退出 Play 后只保存预期的 Prefab 或单场景覆盖。

## 9. 已表达的方向与未完成事项

下表用于以后排期。未经新指示不自动启动。历史评审里的建议和玩家已确认的规则要分开看。

| 方向 | 接手时保留的决定和下一步 |
|---|---|
| 梯子手部 | 身体对位已接入。手部 IK 单独通过程序化动画处理，先观察真实梯级、抓放帧、不同梯子缩放和背包穿插，避免二次驱动身体。 |
| 关卡与判定 | 技能、装备、螺栓全程继承。目视机关被墙遮挡或玩家隐身时应断开锁定。需按实际场景验收，暂不标为全部完成。 |
| 声音 | 目标是 Mixer 分组和 SO 统一配置。先盘点 [AudioManager](../Assets/Scripts/Audio/AudioManager.cs)、[SoundDataSO](../Assets/Scripts/Audio/SoundDataSO.cs)、[AudioSFXManager](../Assets/Scripts/Audio/AudioSFXManager.cs)、[CanvasAudio](../Assets/Scripts/UI/CanvasAudio.cs) 及动作事件，再核查路由、音量、重复触发、跨场景和暂停。参考跑酷 Demo。 |
| 叙事、UI 与开场 | 优先让玩家认识角色、明白进入标示界的原因。主角身份和具体动机由用户明确暂缓，不补写设定。叙事文字排版、出入场动效和第一关到第二关硬切仍是重要改造目标。技能图标交互改造只覆盖其中一部分。 |
| 环境表现 | 粒子、雾效、天空盒、场景细节和渲染提升放在手感与交互之后，保留机关与标志的可读性。 |

## 10. 下次可直接发送的复习提示

> 先读这份《标示界 Signverse 开发上下文交接》，尤其是第 1 节的最终决定和与本次任务有关的章节。以当前工程、正式 Prefab 及场景覆盖核对快照，不要使用 Computer Use。历史任务只作背景。请继续处理我这次明确提出的内容，并在完成时告诉我改动、调参位置、实测范围和剩余风险。

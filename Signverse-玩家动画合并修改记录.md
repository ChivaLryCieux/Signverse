# 标示界玩家动画合并修改记录

2026-12-12 · PC 键鼠 · Unity 2022.3.62f2c1 · Animancer 7.4.2

正式入口是两关共用的 [Player Bundle更新版](<Assets/Prefabs/Player/Player Bundle更新版.prefab>) 内的 PlayerModel。下表按照“会不会改变解谜能力、会不会中断操作、是否影响观感”排序。每项的复核动作都可以单独执行。

| 优先级 | 核心改动 | 在 Unity 中复核 | 通过表现 |
|---|---|---|---|
| P0 · 1 | UI 配方和原技能资产继续决定玩法权限。技能运行时副本隔离各玩家的跳数、冷却和蓄力 | 在两关分别试空槽、仅 Move、仅 Jump、两者同时装备。用模仿槽替换技能，再读已有存档 | 空槽可原地转身、从平台掉落。仅 Move 能跑，只有 Jump 时按方向跳仍是竖直起跳。模仿和读档得到原配方 |
| P0 · 2 | 取消正式玩家按左右键直接写模型 forward。地面转身提取动画根旋转，提前切出时平滑收余角 | 无 Move 轻点反向；有 Move 时按住反向；跑动中 D→A、D+A→A，停步后快速反按。转到一半释放蓄力跳或冲刺 | 空槽转身时胶囊留在原处。跑动反向使用 Inside 衔接。已开始的转身可平滑收尾，发射取操作时已确定的目标方向 |
| P0 · 3 | 普通助跑跳锁当前 Move 档的空速；被动离台继承实测水平速度。重力和碰顶仍由 PlayerCC 处理 | 标准和高速档分别跑跳，空中立刻反向；再走下边缘、贴墙跳、顶低天花板 | 标准 / 高速起跳锁 6 / 9 m/s。空中反向输入不产生新转身。被动离台没有额外起跳冲量，撞墙后没有持续穿墙推进 |
| P0 · 4 | 主动起跳、常驻空中表现、落地四格分开；地面起跳冷却计时挂在玩家上 | 空槽从低台、高台落下；再装备 Move 按住方向落地。将地面起跳冷却设为 2 秒，在窗口前后分别按跳，再试三段跳 | 无 Jump 也会进下落和落地。先前片段结束仍在空中时接 Fall_Loop，触地可提前结束腾空动作。轻重以触地前向下速度分类。早按不缓存，空中续跳看剩余次数 |
| P0 · 5 | 冲刺、万向移动、蓄力前进、喷气仍由各自技能控制位移，表现改为动作 SO。替身取得正式基础 Move 和 Jump ID，缺少预置 Stand 的玩家使用现有角色 FBX，并把 Animancer 播放切到替身骨架 | 试 21 / 22 / 23、11、八方向冲刺、持续冲刺和替身进出；再在空中死亡重生 | 蓄力取消不触发发射音效。冲刺和蓄力前进不叠加普通空速。替身交还后能继续移动，重生后不会接上死前的动作回调 |
| P1 · 6 | 翻越、上爬、停留、下爬沿用原片段。翻越音效、重力、输入、根运动和完成事件接回 PlayerCC | 装备 12，试已有梯子的上行、停留、下行与梯顶翻越，再正常起跳、摔落、读档 | 原关卡路线仍可走通；手接近原锚点，出口没有两份根位移。离梯后重力和输入恢复。未制作新上下梯动作 |
| P1 · 7 | 蓄力使用遮罩层。脚步由跑步片段的两个落脚事件驱动；落地沿用原 PlayerSFX | 连续短按跳、长按取消、成功喷气、切换高速跑；在自然地面与水面落地 | 发射声音和喷气粒子只随成功发射触发；普通跑和高速跑的脚步跟随播放速度。原落地音仍按表面选择 |
| P2 · 8 | 档位、动作参数和过渡矩阵可以从项目窗口直接定位 | 选中两种转身 SO，查看补角和收尾时间；再打开移动轻落地 SO 核对停步与转身窗口 | 编辑一个动作只影响引用它的动作集。角色上的运行时进度不会写回共享动作资产 |

## 跑步、转身、跳跃、空中与落地重烘焙

### 1. 正式动作与源动画

使用 [校准后的 Inside 男孩源 Avatar](Assets/Animation/Player/IdleComparison/Source/BoyAvatar_BindFootPitch.asset)，在 Unity 2022.3.62f2c1 中从 Inside 的原始骨骼帧重新生成 Humanoid 动作。14 个正式动作 SO 对应 13 个 [正式片段](Assets/Animation/Player/Actions/Clips)。每个片段回写左右小腿扭转、脚踝屈伸和脚部扭转，共 78 条肌肉曲线、2,070 个关键帧。旧源 Avatar 对照烘焙能重现原版，包含派生循环在内，六条曲线原版键值的最大复算误差小于 0.000001。逐片检查了动画 GUID、根平移与旋转、播放区间、循环设置及事件，正式动作 SO 继续引用原片段。

| 动作 | Inside 原始来源 |
|---|---|
| 起跑、标准／高速跑、停步 | 0612 IdleRun_C、1059 RunA、1100 RunStop_OnePace。两个速度档共用 RunA |
| 原地转身、反向转跑 | 0617 IdleTurn、0620 IdleTurnRun_B |
| 原地跳、助跑跳 | 0710 JumpUp_D、0679 JumpForward_B |
| 被动离台、下落循环 | 0482 FallStraight_A；循环从 0679 的第 16 帧起取样，沿用原有 30 fps 的 31 个键及首尾平滑，保留正式片段已校正的根位移 |
| 原地轻／重落地 | 0683 JumpLand、0691 JumpLandHard |
| 移动轻／重落地 | 0700 JumpLandSoftRun_A、0699 JumpLandRun_Frantic |

### 2. 正式玩家的动作衔接

两关分别在工程副本的 Play Mode 中使用场景原有的 [正式玩家 prefab](<Assets/Prefabs/Player/Player Bundle更新版.prefab>)。通过装备接口装入正式 Move、Jump 和高速档，通过玩家共用的移动与跳跃输入入口驱动。先在出生点地面完成起跑、循环和停步，再用仅存在于测试运行时的平台复现转身、跑跳、6 米落差与持续下落。固定 60 fps，跨两关每版记录 3,014 帧。逐帧比较修复前后的动作名称、切换帧和播放进度，两个版本一致。

- 地面轻点反向完成原地转身并回到 Idle；跑中反按完成转跑并回到跑步循环。
- 原地跳接原地轻落地，高速助跑跳锁定 9 m/s 并接移动轻落地。释放支撑后经过 Fall_Entry、Fall_Loop，松键与持方向分别进入原地和移动重落地。移动重落地完成后实际经过 RunStart 回到 RunLoop。
- 另设长距离下落，实际播放跨过 Fall_Loop 首尾接缝。接缝前一帧、接缝帧和后一帧，左脚踝趾骨俯角约为 40.68°、40.54°、40.70°，右脚约为 68.85°、68.84°、68.93°。该项在空中完成取样，四格落地单独验证。

### 3. 脚部姿态与仍可见的接地误差

在每只鞋的鞋跟和前掌区域跟踪同一组蒙皮顶点，并垂直射线到脚下实际碰撞面。地面动作选两脚中鞋底较低的那只比较跟掌高差；它是姿态指标，一只鞋仍可能整体离地或穿地。统计取当前动作混合权重至少 0.75 的帧。[各关各动作采样结果](Docs/LocomotionRetarget/FootPose.csv) · [正式玩家前后截图](Docs/LocomotionRetarget/PlayerActions.png)

| 观测 | 修复前 | 校准后 |
|---|---:|---:|
| 夜林出生点跑步循环，鞋跟高于前掌的中位数 | 14.57 cm | 0.15 cm |
| 第二关出生点跑步循环，同一指标 | 14.68 cm | 0.31 cm |
| 测试平台原地转身，同一指标 | 13.08 cm | −1.02 cm |
| 测试平台移动轻落地，同一指标 | 15.18 cm | 2.09 cm |

校准后，两关出生点跑步循环的鞋底最低点仍分别有约 3.5 和 3.7 cm 穿入碰撞面。在测试平台，原地转身最深约 8.5 cm，原地重落地最深约 12.9 cm。验收时请分别看转身支撑脚和重落地承重帧；后续处理接地高度时要保留腾空时的脚部自由姿态。

## 默认 Idle 踮脚修正与复核

1. **正式片段**　从 Inside 的 94 帧原始 IdleB 重烘焙，使用保留男孩绑定姿势踝趾俯角的源 Avatar。将左右 `Lower Leg Twist In-Out`、`Foot Up-Down`、`Foot Twist In-Out` 共六条曲线写回原 [0587_IdleB_Loop](Assets/Animation/Player/Actions/Clips/0587_IdleB_Loop.anim)。[Grounded_Idle](Assets/Animation/Player/Actions/Ground/Grounded_Idle.asset) 仍通过原 GUID 播放该片段，沿用既有循环、朝向偏移和根运动设置。本次取代了上一轮仅调左右踝屈伸的处理。上一轮把鞋上两组顶点调到等高，玩家在关卡中仍然看到了踮脚。
2. **来源与复现**　Inside 的 `Assets/InsideStudy/Editor/InsideStudyHumanoid.cs` 在 `CreateAvatar` 中把两侧 Ankle → Ball 的参考轴对准 `Vector3.forward`。校准版先读取原始绑定姿势该轴的垂直分量，再在角色朝前的矢状面上重建方向，保留约 42° 的向下倾角。用同一份源动画、同一目标 Avatar 采样第 0.80 秒，原校准实时映射与原烘焙片段的左踝趾骨俯角均为 79.2°，校准后实时映射与新正式片段均为 40.1°。此角度描述踝骨到趾骨的连线。[原源 Avatar](Assets/Animation/Player/IdleComparison/Source/BoyHumanoidAvatar.asset) · [校准版源 Avatar](Assets/Animation/Player/IdleComparison/Source/BoyAvatar_BindFootPitch.asset)
3. **并排对照**　打开 [IdleRetargetComparison](Assets/Animation/Player/IdleComparison/IdleRetargetComparison.unity)，进入 Play，点“看脚部”。左侧在男孩骨架上采样原始局部骨骼曲线，中间用源 Avatar 读取 HumanPose 并写入标示界模型，右侧通过 Playable 播放正式片段。暂停后可拖时间轴，分别切换中间的 Avatar、右侧的原烘焙。横线表示模型原点所在的 y = 0 平面，关卡接地距离另以碰撞面实测。[Unity 脚部截图](Docs/IdleRetarget/ThreeRigs.png)

### 正式玩家关卡复核

使用 Unity 2022.3.62f2c1，在工程独立副本的 Play Mode 中分别载入两关。两关均实例化 [Player Bundle更新版](Assets/Prefabs/Player/Player%20Bundle更新版.prefab)，进入 `Grounded_Idle`、权重超过 0.995 且角色接地后开始计时。旧版与修复版各运行超过片段的 9.27 秒周期，各关各取 20 帧，对同一批鞋跟、前掌蒙皮顶点按正式骨骼权重求世界坐标，再向下射线测到脚下实际碰撞面。正数表示离地，负数表示穿入，单位为厘米。[逐帧采样表](Docs/IdleRetarget/SoleSamples.csv)

| 出生点与版本 | 左跟 | 左前掌 | 右跟 | 右前掌 |
|---|---:|---:|---:|---:|
| 第二关平地 · 上一版 | 1.4 ～ 2.6 | −6.7 ～ −4.1 | 1.5 ～ 3.5 | −5.5 ～ −2.8 |
| 第二关平地 · 本次 | 0.3 ～ 0.9 | 0.9 ～ 1.6 | 0.6 ～ 1.5 | 1.9 ～ 2.6 |
| 夜林石面 · 上一版 | 7.1 ～ 9.8 | −3.8 ～ 4.2 | 3.7 ～ 4.4 | −7.6 ～ −2.9 |
| 夜林石面 · 本次 | 6.5 ～ 7.5 | 6.1 ～ 11.0 | 1.8 ～ 2.8 | −0.1 ～ 2.2 |

夜林出生点双脚下方的石面高度不同。正式 Idle 已恢复脚掌朝向，左脚跟仍有约 7 厘米悬空。若要求两脚随起伏路面贴合，需要独立验收地面适配。直接整体下移片段会让已经接近石面的右前掌穿入更深。[夜林正式玩家前后对照](Docs/IdleRetarget/ForestPlayer.png)

## 已执行的验证

最终一轮无界面 Unity 回归通过 70 项断言，涵盖资产、场景和玩法。

| 验证 | 结果 |
|---|---|
| 编辑器与 PC 编译 | 用工程所用 Unity 2022.3.62f2c1 的编译器和引用编译 Animancer、玩家脚本、编辑器工具及 Windows Standalone 脚本，均通过 |
| 原有引用 | 对照 Git 中合并前的 .meta，20 个技能 GUID 全部一致。Unity 实际加载全部 23 个动作 SO，并验证每个 Transition 可播放。两个正式关卡各引用一份更新后的玩家 prefab |
| 正式 Avatar | 在正式玩家的 Humanoid Avatar 上重新采样裁切后的转身根旋转，原地为 162.77°，转跑为 157.94°，与迁入 SO 的补角基准一致。原地待机禁用根位移与旋转，消除了测试中观察到的站立偏航 |
| 真实播放与移动 | 在独立副本用 Unity Play Mode 注入键盘输入。60 FPS 验证了空装备原地转身无水平位移、纯 Jump、标准 Move 锁速和空中反向。30 与 120 FPS 均验证了高速档 9 m/s、助跑起跳、移动轻落地和奔跑反转 |
| 落地与伤害 | 验证无技能从高台下落、进入空中循环和落地四格。超过正式玩家摔死高度时，死亡优先于落地动画。重生后验证了朝向和状态恢复 |
| 技能与打断 | 验证三段跳在地面 CD 期间仍能空中续两次，第四次被拒。地面换装不能刷新 CD。蓄力跳使用专属横向推进，释放时刚给反方向也能按照目标朝向发射并收完转角。验证低天花板碰顶、喷气释放、八向斜冲、万向移动、A/D 重叠转跑、落地窗口前按跳不缓存，以及替身接管和交还、旧翻越片段与重力恢复 |
| 正式场景 | 夜晚林间和进入标示界均在独立副本进入 Play Mode，确认关卡实例的 Brain 可以选中并播放动作。验证使用隔离的存档目录 |

**仍需人工确认的观感与路线**　请先看原地和跑中反向的脚底接触，再看高低台落地的承重、真实梯顶的手部锚点与出口，最后用自己的一份旧档完整走一次配装、模仿和两关衔接。自动检查覆盖了状态和位移；这几项保留为你的手感、关卡与存档验收。

## 资产与调参入口

| 位置 | 管什么 |
|---|---|
| [技能资产](Assets/SkillAssets) | 按 Move、Jump、Dash、Cloak 分类。原有 20 个技能资产随各自 .meta 移动，保留现有 GUID。SkillDatabase 仍在上一级 |
| [动作集](Assets/Animation/Player/Actions/Sets) | GroundedSet_Normal / Fast 管地面；TakeoffSet 管主动起跳；AirAndLandingSet 管被动离台、空中循环及四格落地；AbilitySet 管技能动作和腿部遮罩 |
| [地面](Assets/Animation/Player/Actions/Ground)、[主动起跳](Assets/Animation/Player/Actions/Takeoff)、[空中](Assets/Animation/Player/Actions/Air)、[落地](Assets/Animation/Player/Actions/Landing) | 单动作 SO 管片段、混合时间、播放区间和打断窗口。轻重阈值在 AirAndLandingSet，初值 19.3 m/s |
| [技能动作](Assets/Animation/Player/Actions/Abilities)、[旧攀爬动作](Assets/Animation/Player/Actions/Climb)、[片段](Assets/Animation/Player/Actions/Clips) | 冲刺、万向移动、蓄力和攀爬表现。独立死亡标牌、UI 和机关继续使用原来的 Animator |
| 正式 prefab → PlayerModel → PlayerCC | Gravity 为 −25 m/s²，Fall Multiplier 为 1.6，向下加速度为 −40 m/s²。Ground Jump Cooldown 初值 0 秒。Inside 实验场景对应值为 −20 和 3 |
| [跳跃技能](Assets/SkillAssets/Jump) | 普通跳高 4 m、蓄力跳高 2 m、三段跳单次 3 m。23 的喷气高度和横移限制在自己的技能上 |
| 正式 prefab → PlayerModel → PK_PlayerControllerBrain | 加速时间 0.12 秒，原地反向长按阈值 0.15 秒，跑停反向窗口 0.12 秒。两种转身 SO 的退出补角平滑时间为 0.08 秒 |
| Tools → Signverse → Animation → Measure Selected Turn Root Rotation | 更换转身剪辑或起止帧后，按正式玩家的 Humanoid Avatar 重测所选动作的根旋转，结果写回选中的 SO |

## 联调时发现的关卡问题

第二关有一处电地板缺少可选 AudioSource。原脚本在安全阶段播放声音时抛出空引用，导致通电协程中断。现仅在音源与片段有效时播放音效，危险区仍按原时序切换；可在第二关观察一次完整的安全、通电、安全循环。[ElectricFloor](Assets/Scripts/Enemy/ElectricFloor.cs)

## 代码入口

- [PlayerCC](Assets/Scripts/Player/PlayerCC.cs) 接收唯一一套正式玩家输入，维护重力、起跳冷却、碰撞与控制对象。[SkillController](Assets/Scripts/Player/SkillController.cs) 依据原装备快照调度各角色的技能实例。
- [Brain](Assets/Scripts/Player/Animation/Core/PK_PlayerControllerBrain.cs) 协调地面转身、实际起跳、空速、触地和动作选择。[状态机](Assets/Scripts/Player/Animation/Core/PK_StateMachine.cs) 处理可打断窗口与带版本的片段结束事件。
- [身体表现](Assets/Scripts/Player/Animation/Core/PlayerBodyPresentation.cs) 将技能执行结果接到冲刺、蓄力、粒子和旧翻越事件。旧测试 prefab 的 Animator 驱动保留作历史兼容，两关正式玩家走新的 Brain。


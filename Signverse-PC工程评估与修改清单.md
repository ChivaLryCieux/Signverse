# 标示界 Signverse · PC 版工程评估与分批修改清单

**先修一件影响所有谜题的事：让玩家看见的规则、按键产生的动作、存档保存的结果彼此一致。** 夜林里可以得到一套能力，进下一关却按场景初始配置重建；指示牌显示禁止换装时，脚下实际可能允许；三段跳甚至会在空中按住空格时逐帧重播起跳音。光靠换动作库、换字体或加粒子，这三种体验都改善不了。

本轮依据是磁盘上的当前工程，含夜林场景现有本地修改。核对了 Build Settings 启用的主菜单、夜晚林间、进入标示界【最终】，以及它们引用的玩家、画布、声音和机关预制体、技能资产、动画事件及 URP 设置。参考工程是指定的 3C_Pro_Version。以下“现状”来自源码、资源或原画检查。冲刺距离是公式复算；听感、帧时、碰撞边界和镜头观感仍需 PC Play Mode 或独立包验收。引擎为 Unity 2022.3.62f2c1，URP 14.0.12，Cinemachine 2.10.7，Timeline 1.7.7。[构建入口](ProjectSettings/EditorBuildSettings.asset) · [包版本](Packages/manifest.json)

**已确认设计**　只考虑 PC。过关重在读懂标志与搭配技能，动作给容错。技能、装备、螺栓全程继承。瞄准机关靠目视，实体遮挡或隐身打断锁定。开场优先服务于认识角色和理解入界原因；本轮只评估演出手法，人物与剧情留给作者。本次交付供挑选批次。

## 选哪一批

| 批次 | 可单独交付的结果 | 依赖与工作量判断 |
|---|---|---|
| A · 优先 | 第一次从夜林进标示界，前一关的装备和螺栓可直接使用；关掉游戏再进仍一致 | 中。先定数据归属，再动传送门与关卡初始配置 |
| B · 优先 | 一条可重复验证的机关路线，换装、攀爬、出水、狙击都能解释成功或失败原因 | 换装提示小，攀爬与水体中，狙击中。可按 B1–B5 单选 |
| C · 优先体验 | 跑→跳→落→冲→翻越能连续输入，不同帧率跨过同一缺口 | 冲刺与输入窗口可先做；Animancer 迁翻越工作量中至大，依赖中断测试 |
| D · 可独立做 | 在 Mixer 里拉低音乐，仍听清一次起跳、机关预警与界面反馈 | 中。先接实际声源，再上线设置滑条 |
| E · 可独立做 | 用同一套文字与按键规则读研究纪要、看教学、理解装配失败 | 中。先做三份真实内容样张，再铺两关 |
| F · 演出与画面 | 用原画和实景衔接开场，用粒子提示接触、碰撞与能力变化 | 开场样片中；单项粒子小。完整版在 C/D/E 的接口稳定后整合 |

**如果只选一个小改动**，选 B1，能直接纠正教学与交互反馈。**如果只选一个完整里程碑**，选 A，加上 B1、C1，在两关之间跑通一次真实解谜流程。随后用同一段路线做动作与声音 A/B，比另开一个展示场景更能看出体验差异。这里的工作量按牵涉系统估计，未做工期承诺。

## A · 跨关、读档与技能资源

| 编号 | 当前证据及体验影响 | 修改方案 | 验收 |
|---|---|---|---|
| A1 | 传送门离场前写档；新场景仅在 Continue 模式恢复。正常过关没有“继承但从新关出生”的路径。夜林用调试字段给 1，最终关给 1,2,3，容易掩盖继承失败。[传送门](Assets/Scripts/切换Scene/TriggerScenePortal.cs) · [SaveManager 的 OnSceneLoaded 与 ApplyLoadedSave](Assets/Scripts/Save/SaveManager.cs) | 封装本次游玩的全局状态：已获能力、五槽占用、组合/模仿目标、第五槽与螺栓总额。过关带入这份状态，在目的关出生点落位，再提交目的关存档。继续游戏恢复同一份背包及存档关的检查点。正式起始能力显式配置，调试解锁限开发入口 | 夜林用非默认组合，保留已占用和空槽，带一枚未花螺栓过门；过门前、刚过门和重启后三份快照逐项核对；出生位置属于目的关 |
| A2 | 螺栓保存数量，恢复时禁用列表只覆盖能力拾取和第五槽。门卡在 PlayerCC 上，门锁状态在门实例上；检查点编号写入存档，恢复时只传坐标。重载会产生重复拿螺栓、门卡状态回退、继续标签丢编号等风险。[存档模型](Assets/Scripts/Save/SaveData.cs) · [螺栓](Assets/Scripts/Pickup/BoltPickupTrigger.cs) · [门锁](Assets/Scripts/Pickup/DoorUnlock.cs) · [放回检查点](Assets/Scripts/Player/PlayerDeath.cs) | 关卡按稳定对象 ID 保存已拾取螺栓、门卡、已开门；明确全局能力与各关已收集实体的区别。恢复坐标时一起恢复检查点编号。给旧档加版本及默认值；旧档缺具体螺栓 ID 时保留已有数量，明确采用兼容规则。先写临时文件，成功后替换主档 | 同一颗螺栓重载后不能再加；已经打开的门重载仍开；读档后原地退出，检查点编号不丢。读一次旧档并再保存 |
| A3 | 配方 24-jc 已入库，但动作为空；41-cm 的自动装备项填 10-xx、20-xx，基础移动和跳跃实际 ID 为 10-StdMove、20-StdJump，数据库只匹配精确 ID 或资产名。缺乏其它来源动作时，替身拿不到预期基础能力。[占位配方](Assets/Scripts/SkillSystem/SkillSO/24-jc.cs) · [替身资产](Assets/SkillAssets/41-cm.asset) · [数据库](Assets/Scripts/SkillSystem/SkillDatabase.cs) | 24-jc 先在拖放预览显示未开放，保持先前装配和螺栓；41-cm 改用实际技能资产引用。给数据库补一个编辑器检查，列出重复、缺失与未开放配方。保留旧存档 ID 映射 | 穷举四主×四副及四个单技能；每个可装备项都有可演示效果；单独用替身时也能走、跳，收回后不残留附赠技能 |
| A4 | 装备 UI 的 SyncLinkedSkills 同时更改角色解锁表、装备快照、联动特效与存档；替身等技能把活动计时器和角色引用存在共享技能资产里。卸下后调度仅更新当前装备，依靠下一次 OnUpdate 做退出清理并不可靠。[装备同步](Assets/Scripts/UI/PickupUIController.cs) · [调度](Assets/Scripts/Player/SkillController.cs) · [替身运行状态](Assets/Scripts/SkillSystem/SkillSO/41-cm.cs) | 先把一次装备操作做成“校验→提交→通知”；技能配置归资产，替身接管、剩余时间等归当前角色。移除技能、死亡、切关均调用退出清理。UI 读同一结果描述，存档只记持久数据 | 在允许换装地面释放替身，运行中换装；重生、切关、重新装备后玩家能控制本体，临时能力及冷却按各自规则恢复 |

## B · 判定、可解释性与交互

| 编号 | 当前证据及后果 | 修改与验收 |
|---|---|---|
| B1 换装地面 | HUD 从角色中心向下发射射线，只查命中物本身的 Nature/Water；真正的换装许可用球扫和可配遮罩，还沿父节点查标签。在边缘、父物体带标签或两层地板叠放处，两套规则会给出相反反馈。[HUD 的 TickForbidSymbols](Assets/Scripts/UI/PickupUIController.cs) · [SkillController 的 GetSkillLoadoutSurfaceHits](Assets/Scripts/Player/SkillController.cs) | 控制器给出当前支撑面、能否换装和原因；HUD、拖放和拒绝提示读同一次结果。两层地面取实际承重面。测中心、半脚踩边、父标签子碰撞体、合法地面上方的金属板、空中五处；图标与操作逐项相符 |
| B2 攀爬与摔落 | 攀爬接近地面置免摔，离开攀爬直接返回，暴露的 0.2 秒没有使用；摔落分支提前返回还会漏记本帧着地。相邻攀爬区在 Stay 轮流登记只记“当前区”，可导致计数积累、选中已离开的区域。[免摔](Assets/Scripts/Player/ClimbGroundInvincibility.cs) · [着地](Assets/Scripts/Player/PlayerDeath.cs) · [触发区](Assets/Scripts/Player/ClimbTransitionTrigger.cs) · [区域计数](Assets/Scripts/Player/PlayerCC.cs) | 保护限定为本次攀爬落地或短窗口，着地历史每次更新。按区域和实际接触碰撞体登记，退出、禁用、死亡均清理。从 A→A+B→A→外，区集最后为空；梯脚安全落下后再走下高台，按该高台正常判定 |
| B3 隐身出水 | 精确穿透查询失败后仍回退到轴对齐包围盒相交，结果可触发 ForceDie；开关隐身还遍历全场碰撞体。斜水体的空角最容易出现“看着已经出来却死了”。[CloakEffectController 的 IsOverlappingWater](Assets/Scripts/Player/CloakEffectController.cs) | 用水层局部查询筛候选，限定参与判死的玩家胶囊和实际水体；为现有水体形状选可验证的精确重叠检测。水中、贴边已出、斜面包围盒空角和邻近两水体分别解隐，只有真正处于水内才触发该规则 |
| B4 目视机关 | 狙击者只用半径与 Player 标签，射手据此积累蓄力。检测不查遮挡和隐身，正式发射脚本还保留直接射击的测试键。[索敌](Assets/Scripts/Enemy/EnemyLookAtPlayer.cs) · [蓄力](Assets/Scripts/Enemy/HS_SimpleProjectileShooter.cs) | 从镜头/枪口定义的观察点向实际目标取样，按遮挡层和隐身状态计算可见性。用同一个结果驱动抬头、预警线、蓄力和开火；断视立即清蓄力与预警。测试键移入开发入口。可见→蓄到一半→躲墙/隐身→再出现，每次须重新蓄满；替身单独做测试，避免误认本体 |
| B5 交互与镜头重叠 | 门卡在 OnTriggerStay 读 E，没验证本次回调的 other 就使用缓存玩家；叙事、螺栓、传送门也各自读同一帧 E。相机触发区退出时会重设它所引用的多台相机优先级。重叠时有一次按键触发两事或退出 A 影响 B 的风险。[门卡](Assets/Scripts/Pickup/DoorPickup.cs) · [叙事](Assets/Scripts/UI/InteractionPanelTrigger.cs) · [镜头](Assets/Scripts/Camera/CameraSwitch.cs) | 触发器只登记候选，角色在 Update 按可见提示选一个交互对象；模态面板优先消费 E。相机区退出只撤销自己的请求，再选仍有效的区。测门卡与说明牌重叠、NPC/子碰撞体入区、折返镜头交界、快速连按和重生 |

**Gizmo 应该回答“刚才为什么这样判”。** 新 Demo 已把探测结果记录和绘制开关拆开。沿用这个方法，为 B1–B4 分别画出本帧的脚底球扫与支撑法线、有效攀爬区与落脚点、出水重叠形状、视线与第一遮挡物。选中玩家或机关再显示；命中、拒绝、最终选中用不同线型/颜色，旁边写原因。暂停在错误帧时，画面应与该帧记录一致。无需从绘制回调另跑一套物理查询。[参考 Demo 的检测记录](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Scripts/Parkour Demo/Runtime/Detection/PK_EnvironmentDetector.cs>) · [Gizmo 开关](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Scripts/Parkour Demo/Runtime/Core/PK_GizmoManager.cs>)

**机关扩展验收。** 电地板用通电状态切材质、声音和 Hazardous 标签，玩家又有独立的脚下电地板查询。把“安全、预警、通电”做成可观察的三个阶段，由同一危险状态驱动命中与表现；预警可用地板上的窄流光，正式通电才做铺满面的闪光。分别测中央、只踩半脚、站在边上、通电时已离地。活塞已有冲击、回弹、等待、返回阶段，可在冲击前加一小段机械收紧声和移动方向标记，落点出短尘；先逐帧对照现有伤害体与活塞面，再调特效时机。[电地板](Assets/Scripts/Enemy/ElectricFloor.cs) · [玩家危险判定](Assets/Scripts/Player/PlayerDeath.cs) · [活塞](Assets/Scripts/Enemy/StampingPiston.cs)

## C · 动作连贯性与 Animancer

1. **C1　先让距离可重复。** 标准冲刺资产配置 9 米、0.2 秒，代码用每帧末端的速度值近似整段位移。按现有曲线复算，无墙、无其它移动时，15/30/60 FPS 约为 7.69/8.76/8.97 米；若首个位移步就跨完整段，取到末端零速度。预积分成累计距离，每帧提交前后两时刻的差，撞墙继续截断。用场景标尺同时测固定帧率和人工插入长帧，无阻挡终点误差建议先控制在 0.05 米内。[冲刺实现](Assets/Scripts/SkillSystem/SkillSO/30-StdDash.cs) · [实际曲线](Assets/SkillAssets/30-StdDash.asset)
2. **C2　让玩家能提前一点按键。** 基础跳跃只在按下那一帧且姿态已着地时生效，基础移动直接按输入给速度。在解谜关里，先给普通地面跳试 100 毫秒落地前输入缓存、80 毫秒离台宽限；这是试调值。保留小平台急停能力，跑姿由实际水平位移驱动，转身先调模型混合。三段跳、蓄力、喷气分别测试，避免一个缓存重复触发多段。用同一落点测试“略早按、脚尖离边、靠墙按方向、松键停”，记录成功窗口和停步距离。[基础跳](Assets/Scripts/SkillSystem/SkillSO/20-StdJump.cs) · [基础移动](Assets/Scripts/SkillSystem/SkillSO/10-StdMove.cs)
3. **C3　翻越作为 Animancer 首个迁移对象。** 正式玩家用 AnimatorStateDebugger。攀爬技能反读 Animator 布尔值；翻越剪辑在起点关输入和重力并启用根位移，约 3.53 秒通知完成，约 3.83 秒才恢复。这段值得逐帧看手握边、髋过边、脚掌站稳三个时刻。角色动作状态统一持有输入、根位移与重力权限；剪辑只报接触点和表现事件。脚站稳后接缓存的下一动作。照新 Demo 的进入、退出和过期回调校验接一段，验证死亡、重生和中断后只剩当前动作有权移动。原动作时长能否缩短，由落脚画面与通关测试决定。[翻越剪辑](Assets/Animation/Player/崖边翻越复制.anim) · [现有根位移](Assets/Scripts/Player/AnimatorStateDebugger.cs) · [新 Demo 切动作](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Scripts/Parkour Demo/Runtime/Core/PK_StateMachine.cs>) · [动作配置](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Scripts/Parkour Demo/Runtime/Transitions/PK_ClipTransition.cs>)
4. **C4　一次动作只有一次成功反馈。** 装备 22-jj 在空中按住跳，表现脚本会每帧停声、重新播跳声。由技能成功消耗跳数时发一次起跳通知；同理，着地、冲刺撞墙、翻越落脚各有唯一来源，动画、声效与粒子共用。录像慢放三段跳：成功几次，起跳声就几次；一直按住不会重播，贴墙空转不会出跑步反馈。[HandleJumpFromPlayerCC](Assets/Scripts/Player/AnimatorStateDebugger.cs)

## D · Mixer 与声音制作

旧工程带第三方 UI Mixer，正式关卡的全局 SFX 预制体却未分组。直接序列化在主菜单的 5 个、最终关的 35 个 AudioSource 输出也都是空引用，此计数不包含继承自 prefab 的声源。区域 BGM 的循环与一次性声音共用 AudioSFXManager.sfxSource；换区调整其 volume、淡出和 Stop 都会影响同源提示音。最终关音乐区设了不同音量，正好拿同一个“退出异变”提示做对照。[关卡全局声源](<Assets/Audio/Audio SFX Manager.prefab>) · [触发入口](Assets/Scripts/Audio/BGMTrigger.cs) · [淡出实现](Assets/Scripts/Audio/AudioSFXManager.cs)

| 步骤 | Unity 内的实际修改 | 通过条件 |
|---|---|---|
| D1 接线 | 建 Signverse Mixer。Master 下有 Music、SFX、UI；SFX 下可细调 Player、Mechanism、Ambience。音乐用两条独立源交叉淡入淡出，机关保留空间定位，UI 用 2D 声源。逐条接实际 prefab、场景直接源、动态创建源与拾取音播放路径。最后统一区域切歌入口 | Solo/Mute 每组，主菜单→夜林→最终关没有串组或漏管声音；折返相同音乐区时乐曲进度连续；收起拾取物后声音尾部仍完整 |
| D2 用户设置与演出 | 音量滑条控制父组暴露的增益，线性滑条转 dB，零值作静音并持久化。演出用下级组的游戏、阅读、暂停快照，压低背景，保留界面与关键信号。淡出使用适合暂停流程的时钟 | 玩家 Music 设 30%，经过阅读、暂停、死亡、重启仍是 30%；三个音乐区分别触发同一提示，响度一致 |
| D3 步态与动作音 | 旧跑步剪辑已有脚步事件。沿用踩点，引入新 Demo 的左右脚探测、材质选择、固定/随机音高声源池；漏检先核查接触状态，落地和大动作各发一次。开发时统计请求数及丢弃数 | 一只脚跨材质边界时可听出相应脚触地材质；悬空无脚步，三段跳与机关警告可同时听见，快速跑跳没有循环尾音 |

新 Demo 已把 Music、PlayerSFX、MechanismSFX 接入实际预制体，Mixer 暴露参数列表仍为空。可直接借鉴的是路由、探测和声音事件设计；玩家滑条、UI、异变区和阅读时的混音需要本项目补齐。[新 Demo Mixer](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Scripts/Parkour Demo/Data/Audio/PK_Audio.mixer>) · [声源预制体](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Prefab/SFX Manager.prefab>) · [脚步与事件](<D:/private/My_Unity_file/3C_Pro_Version/Assets/Scripts/Parkour Demo/Runtime/Audio/PK_PlayerSFX.cs>) · [Unity Audio Mixer](https://docs.unity3d.com/2022.3/Documentation/Manual/AudioMixer.html)

## E · 文字、装备与菜单

**先用三份真实内容定版式。** 森林教学里的一句操作指令、最终关最长的一条研究纪要、现有带 shake/wave 的一句对话，分别代表“现在做什么”“我想慢慢读”“这个人是什么情绪”。正式叙事已经接入 Febucci Text Animator，工程也有汉仪大黑简与书宋的 TMP 字体资产。可以直接做以下三种预设。[交互面板](Assets/Scripts/UI/InteractionPanelController.cs) · [叙事交互](Assets/Scripts/UI/InteractionPanelTrigger.cs) · [现有字体](Assets/Text)

| 显示场景 | 具体方案 | 验收 |
|---|---|---|
| E1 操作与失败 | 操作提示用黑体、按键帽、动词，立即完整出现。换装预览在目标槽旁显示“可得组合／消耗／阻挡原因”；螺栓不足时实际显示缺几枚。失败用槽位短回弹加文字，允许观察原装备 | 第一次拾取、拖错槽、地面非法、螺栓不足时，不看控制台就能说出下一步；同屏只有一个当前交互提示 |
| E2 纪要与对话 | 日期和说话人单独一行，正文试用书宋。1080p 先试正文 32–38 px、每行 22–30 个全角字符、最多 3–4 行，长纪要按语义分页。背景渐暗只覆盖文字区域。用已有打字器补全当前页，E 再翻页或关闭；短语才用 shake/wave，提供瞬显与减弱动效。字号是样张起点 | 720p、1080p、16:10 和超宽屏读同一条长文本；检查缺字、标点断行、快速 E、退出重进；关闭动效仍有说话人和重点提示 |
| E3 装备可读性 | 槽 1 独立，2+3、4+5 配对。把主副槽顺序、结果图标和能力动词做在一条预览上，右键详情解释效果；现有菱形联动动画在实际提交成功后播放，拒绝时保留拖前状态 | 新玩家能在一次尝试内分清“移动+跳跃”和“跳跃+移动”，少一枚螺栓时不会误以为配方不存在 |
| E4 存档菜单 | 主菜单实际由 3D Collider 接新游戏、继续、清档；现有清档命中就删。保留路牌的空间感，有档时清档/覆盖显示确认，无档时继续牌显式不可用；键盘与鼠标都能完成返回 | 新建、继续、取消清档、返回菜单再进四条路径；测试时用临时测试档。确认被取消后档案内容逐项一致 |

**E1 有一个可以马上复现的算例。** 螺栓余量为 0，槽内装备价值 1，再拖入另一枚价值 1 的标识。拖起时 PreviewBoltCost 按总价报不足，松手提交时却把旧装备返还的 1 枚计入可用额。悬停具体槽位后，让预览和提交共同使用净成本；尚未选槽时只显示标称价格。等价替换应显示“额外消耗 0”，换成价值 2 才提示“还差 1 枚”。第五槽拒绝的类型也在同一位置解释。[预览与提交所在脚本](Assets/Scripts/UI/PickupUIController.cs)

## F · 开场、粒子、渲染

**F1　开场先做一段能接回夜林的样片。** 最终画布把漫画覆写成 10 张，淡入 0.7 秒。实际画面有六张黑底小字、四张红黑米黄插画，字幕在贴图内。按 E 可向前翻，末页改靠开始按钮；读档已有跳过开场的判断。素材目录另有符号目录、四向标牌、红色折路、实验者控制台的无字原画。后者让镜头推进与字幕排版可以独立做。[正式画布](Assets/Prefabs/UI/RootCanvasFinal.prefab) · [漫画控制器](Assets/Scripts/UI/CartoonPanelController.cs) · [原画](Assets/Images/UI/过场动画)

| 样片节拍（试剪） | 镜头、声音与操作 |
|---|---|
| 0–5 秒 | 从现有控制台画面选一个人物清晰的构图。将前景、人物、背景拆两到三层，轻推镜；给一个可辨认的环境声。主角相关的既有文字独立用 TMP 显示 |
| 5–12 秒 | 从原画裁一枚符号做遮罩，切向已有红色路径。只让一个视觉重点运动；字幕可停留补读。这里为作者已有的入界原因留位置 |
| 12–18 秒 | 接现有林间巨响与环境底声，按道路/林线方向匹配切到夜林真实镜头。交还左右移动，玩家踏出第一步后再出操作提示 |

Timeline 编排画面、声音与信号，Cinemachine 负责实景构图；自然结束和长按跳过走同一完成函数，一次性恢复镜头、输入、光标及 HUD。暂停阅读、跳过、直接继续分别验。主菜单和门另有独立倒计时，现有过门可设零延迟，需把切景改成“遮罩到黑→目的关与背包准备好→揭幕”，并测回主菜单第二次继续。18 秒为样片预算，按实际原文阅读时间调整。[转场控制](Assets/Scripts/切换Scene/MainMenuTransitionController.cs) · [主菜单入口](Assets/Scripts/Save/SavePanelController.cs) · [Unity Timeline](https://docs.unity3d.com/Packages/com.unity.timeline@1.7/manual/index.html)

**F2　先加三处读得出规则的特效。**

- **接地。** 共用脚步探针的接触点和法线。硬地落脚给窄尘，水面给低矮扩散环，强度随实际落地速度变化。验收斜坡、台沿、空中二段跳，粒子须贴合可站位置。
- **冲刺。** 尾迹跟随实际位移，被墙截断时在接触点给短促亮边并结束尾迹。现有 Dash Boost 粒子已绑到玩家并用于特定技能分支，先做普通冲刺与该分支的辨识；不让尾迹画出玩家不能穿过的路径。[玩家预制体](<Assets/Prefabs/Player/Player Bundle更新版.prefab>)
- **获取与模仿。** 首次成功模仿时，取牌面符号作少量碎片，向对应 HUD 槽收束，落槽再亮一次。已有技能、被拒、螺栓不足时用各自反馈，避免庆祝粒子暗示成功。

**F3　把渲染预算花在轮廓和落点。** 最终关已有高度雾与全局 Volume，高画质 renderer 有 SSAO、CelLook 和模板处理，低档 renderer 的扩展列表为空。CelLook 启用时会用全尺寸中间纹理，按配置还可多一次滤镜处理。选择夜林亮牌、异变门、最终关枪线各一个固定机位：先在同一台 PC 切三档看牌面轮廓、危险边缘和落点；再逐项开关雾、CelLook、粒子，用 Frame Debugger 看实际绘制，用 Profiler 记 CPU/GPU 帧时及尖峰。初版建议以 1080p/60 FPS 的 16.7 毫秒整帧预算做记录，具体目标机待实测。低档以美术底色、图形和明暗保留危险信息。高档可用局部背光与雾层分开前后景。[高档 Renderer](Assets/Settings/URP-HighFidelity-Renderer.asset) · [低档 Renderer](Assets/Settings/URP-Performant-Renderer.asset) · [CelLook 渲染实现](Assets/CelLookPostProcess/Scripts/CelLookRenderFeature.cs)

## 最终验收路线

从主菜单新建临时测试档，进夜林并跳过或看完开场；拾取、读说明、在合法/非法地面各换装一次；带着非默认组合和螺栓过门。在标示界用墙体和隐身各解除一次锁定，走交叠攀爬区、出水边、连续跳冲和一次死亡重生；最后保存、回菜单、继续。记录槽位、资源、落点、Mix 分组与焦点状态，再用 30/60/120 FPS 重跑动作段，另做 15 FPS 和长帧的冲刺边界测试。验收目标是玩家能预测操作结果，遇到失败能从画面或声音说明原因。

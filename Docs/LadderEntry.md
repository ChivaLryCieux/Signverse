# 12-mj 梯子入场与身体对位

[并排比较入口](LadderPreview.html) · [候选动画目录](../Assets/Animation/Player/Actions/Climb/Candidates)

正式使用 B1 和 T2。下方预览保留选片时的原始数据，未叠加运行时对位。

## 选片存档

Inside 工程的来源目录为 `Assets/InsideStudy/GeneratedHumanoid/Animations`。原片保留源曲线，在标示界使用独立 GUID。用同版本标示界最终角色 FBX 和 PlayerAvatar 在隔离 Unity 工程采样，关闭脚 IK，保留原片根位移。预览中的 30 帧/秒为采样频率。

| 编号 | 片段 | 原速时长 | 建议 |
|---|---|---|---|
| B1 | 9001_GrabFromFloor_0737_Reverse | 0.80 秒 | 优先。由 0737 第 24 帧到第 0 帧反向采样 Humanoid 曲线，正播即可。站立、左手上探、左脚抬起。可在第 16 至 20 帧附近开始收紧身体对位。 |
| B2 | 1348_SuperLadder_L_Grab | 1.27 秒 | 原片。双手先抓，双脚仍在地面。建议约第 12 帧转入第一步，余段适合停顿。 |
| T1 | 0731_LadderClimbDownOntoA | 1.00 秒 | 备选。开头面朝平台内侧，蹲低退下。需要在片前完成朝向准备。 |
| T2 | 0734_LadderClimbDownOnto_Facing_Slow | 3.27 秒 | 已采用。面向平台外侧开始，片内有转身。约第 78 帧转出。不要叠加通用 180° 转身。 |

参考目录保留 0737 原片、0739 下爬、0740 上爬和 0750 梯上待机。0742、0745 起始已双手高举。0732 与 0731 的采样姿态几乎相同。上述三条未复制。B1 是本轮制作的衍生剪辑，未改源工程。源片没有再用校准后的男孩 Avatar 重烘。正式副本已用标示界角色做动态对位，背包和手部接触仍需在完整场景中观察。

## 运行配置

- 正式梯子使用 [Climbable](../Assets/Prefabs/Climbable.prefab)。夜林 4 架，第二关 7 架，另有 1 架引用 TestLuo 下的同名 Prefab。每个场景实例都配置了独立锚点及触发范围。
- [AbilitySet](../Assets/Animation/Player/Actions/Sets/AbilitySet.asset) 引用 EnterBottom、EnterTop、ExitBottom、ExitTop 四个过渡 SO。下方离梯反播 B1。上方翻越复用旧 Vault 的动作和音效，正式副本去掉旧的强制位移、重力和输入事件。T2 副本按身体方向提取根旋转，代码根据动作进度完成一次转身。T2 在约 80% 处转入循环。现有爬升、下降与待机循环保留。
- [LadderController](../Assets/Scripts/Player/LadderController.cs) 负责场景标记和范围。[PlayerLadderMotion](../Assets/Scripts/Player/Animation/Core/PlayerLadderMotion.cs) 按玩家保存当前梯子和阶段。12-mj 提交纵向输入，Brain 在 Animancer 求值后按动画进度移动胶囊，避免与普通贴地、翻越根位移和旧手部拉动重复计算。手部 IK 留待后续。
- 角色脚底用胶囊最低点减 Skin Width 计算。胶囊先避开平台棱边，身体在动作中补偿上下高度差。翻越收脚和转入站立时用脚踝与前掌高度修正骨盆。T2 下蹲时先保持支撑，再按原片高度曲线下降。两个方向共用平台站点和挂梯点。

## 在 Scene 里摆梯子

1. 选中梯子根物体，打开 Gizmos。设好模型和梯子整体缩放，再摆三个独立子物体。青色为身体轨迹，绿色为上翻和站位，黄色为下梯。旧 VaultTrigger、HandsTarget 和 ClimbTransitionTrigger 不负责新路径。
2. BottomRung 放在梯面与梯底站立地面的交点。TopRung 放在梯面上端。TopStandPoint 放在实际平台的可站立位置，Y 对齐脚底，X 放在平台内侧。平台在左就摆在 TopRung 左面，平台在右就摆在右面。角色在世界 XY 平面移动。
3. BoxCollider 勾选 Is Trigger。梯底入场时必须接地、按上、脚踝中心进入真实 Box 范围，同时靠近梯底和轨迹。脚踝检测点在胶囊底部上方 0.12 m。下降中抓梯也要在范围内。没有配装 12-mj 不会提交攀爬输入。
4. 梯顶按下必须已站稳且面朝悬崖。转身中、身体还朝平台内侧或离站位过远均不触发。进入后松开方向会在抓稳时停住，继续按住则接上爬或下爬。翻越后持续按原方向不会反复触发。
5. 遇到实体水面时，梯子会在水面形成临时梯底。已有隐身规则允许穿过水面时按实际梯底计算。梯子不会主动关闭水面碰撞。

## 调整顺序

| 现象 | 调整项 |
|---|---|
| 两个方向的站位都不对 | 先移动 TopStandPoint。最终脚底 Y 等于该点世界 Y 加顶部脚底 Y 偏移。正值抬高，负值降低。实体平台仍阻止胶囊穿地。 |
| 只在向下转身时贴边或离梯过远 | 微调 Descent Offset，X 正值朝悬崖外，Y 正值向上。首尾不变。Clear Edge At 默认 0.25，决定何时越过边缘开始下探。 |
| 身体离梯不合适 | Body Offset 默认 0.40 m，沿世界 X 偏移。倾斜梯面按上下锚点插值。 |
| 翻越起点太低或太高 | Hang Depth 默认 2.05 m。数值越大，开始上翻位置越低，T2 结束时也越低。第一步抬脚高度默认 0.23 m。 |
| 站姿与鞋底之间有细小误差 | 前掌骨到鞋底默认 0.068 m。只在换角色或改鞋底后调整。 |
| 过早吸附 | 先调整 BoxCollider，再缩小 Max Align Distance。默认水平容差 0.65 m，底部高度容差 0.35 m，顶部 0.30 m。 |

优先在单个场景实例微调，退出 Play 后保存场景。避免将单架梯子的锚点覆盖应用到所有 Prefab 实例。

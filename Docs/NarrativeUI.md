# 叙事 UI 调参和输入

打开 [NarrativeStyle](../Assets/Prefabs/UI/NarrativeStyle.asset)，所有 StoryPanel 共用这一份设置。运行时可直接观察改动。打开时长、淡入和放大需重新打开观察完整过程。原文与标识图片仍在各叙事点的 InteractionPanelTrigger 上。

![隔离测试中的平静标识和示例文字](NarrativePreview.png)

## 建议先调这几项

| 目标 | Inspector 字段 | 初值 |
| --- | --- | --- |
| 更轻快地打开和关闭 | 整页淡入、整页淡出 | 0.18、0.16 秒 |
| 标识从更小的位置放大 | 起始比例、停留比例 | 0.64、1 |
| 标识浮现节奏 | 标识延迟、标识淡入、放大时长 | 0.04、0.48、0.78 秒 |
| 正文更清楚 | 降低标识不透明度或光线强度，加大内圈留白 | 0.46、0.23、0.15 |
| 调整光线范围 | 外圈半径、边缘羽化、中心偏移 | 0.82、0.32、(0,0)，按背光矩形高度计算 |
| 调整光束疏密 | 宽束密度、细束密度、光束宽度、细束占比 | 17、53、0.64、0.34 |
| 调慢流动 | 两组角速度靠近 0，增大呼吸周期 | 0.82、−0.5 度/秒，周期 6.5 秒 |
| 仅保留静态光线 | 两组角速度与明暗起伏都设为 0 | 原明暗起伏 0.28 |

光线淡入默认 0.9 秒。无标识图片时自动隐藏光线。当前景是长段落时，优先扩大留白。光线使用独立的 RawImage，不接收鼠标事件。

## 输入与扩展

- 在 [PlayerControls.inputactions](../Assets/PlayerControls.inputactions) 中改绑定。保存后 Unity 自动更新 PlayerControls.cs。三个正式场景的 EventSystem 引用 UI 组，修改时保留原有动作 ID。
- 靠近显示提示时仍可移动，离开范围会收起提示。按 E 或自动打开正文后，即使离开触发区也会保持阅读和输入锁，按 E 收起后恢复操作。Esc 打开暂停，返回时继续阅读。重力、平台和已发出的动作照常运行。
- UI/Interact 对应 E，Cancel 对应 Esc，ToggleHUD 对应 Tab，Mimic 对应 M。Point、Click 和 ScrollWheel 用于指针、单击、拖放和滚动。开场漫画、教学确认、拾取和门共用交互入口。移动、跳跃、冲刺和隐身均留在 Player 组。
- 新增独占界面时调用 GameInput.SetModal(this, true)，关闭与 OnDisable 时调用 GameInput.SetModal(this, false)。最后一层释放后，仍需角色本身允许输入。交互触发器使用 GameInput.WorldInteractPressed()，需要独占本帧按键时用 GameInput.ConsumeInteract()。
- 跳跃保留空格，使用 Button 并关闭初始状态检查。读完时还按着空格，需要松开重按才会起跳。方向键依然会在恢复控制后重新采样。

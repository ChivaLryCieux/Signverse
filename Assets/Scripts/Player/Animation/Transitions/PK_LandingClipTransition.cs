using System;
using UnityEngine;

/// <summary>落地动作在自然结束时由 Brain 选择后继。</summary>
[Serializable]
public class PK_LandingClipTransition : PK_ClipTransition
{
    public override void OnEnd(PK_PlayerControllerBrain brain)
    {
        brain.CompleteLanding();
    }
}

[Serializable]
public sealed class PK_MovingLandingClipTransition : PK_LandingClipTransition
{
    [Tooltip("松开移动键时使用独立时间点切入 RunStop。关闭后沿用共用 AS，两个开关都关闭时等到 End Time。")]
    public bool UseReleaseAS;

    [PK_ActionTime, Tooltip("松键停步最早可触发的片段时间，可按归一化时间、秒或帧编辑。持续同向续跑使用 End Time。")]
    public float ReleaseAS;

    [InspectorName("启用奔跑转身 AS"), Tooltip("移动落地按住反方向时，使用下方的奔跑转身 AS。关闭时使用共用 AS 或 End Time。")]
    public bool UseTurnAS = true;

    [InspectorName("奔跑转身 AS"), PK_ActionTime]
    [Tooltip("按住反方向时，最早从这一帧切入奔跑转身（TurnRun）。按完整 Clip 的归一化时间、秒或帧编辑。")]
    public float TurnAS = 0.2f;
}

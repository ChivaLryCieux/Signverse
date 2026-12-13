using System;
using UnityEngine;

/// <summary>单次空中动作结束仍未接地时进入循环；不按 VV 正负拆段。</summary>
[Serializable]
public sealed class PK_AirborneClipTransition : PK_ClipTransition
{
    [Header("跳跃段计时")]
    [Tooltip("主动起跳时，用 SO 的 Start/End 播放区间匹配固定跳高的同高飞行时间。只调整角色播放状态的速度，不修改共享 SO；关闭后使用 Speed。被动掉落忽略本项。")]
    public bool MatchJumpFlightTime = true;

    public override void OnEnd(PK_PlayerControllerBrain brain)
    {
        brain.CompleteAirborneAnimation();
    }
}

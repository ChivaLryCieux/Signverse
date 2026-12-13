using System;
using Animancer.Units;
using UnityEngine;

/// <summary>转身开始后锁定目标朝向；结束时由 Brain 按最新输入选择下一动作。</summary>
[Serializable]
public sealed class PK_Turn180ClipTransition : PK_ClipTransition
{
    [Header("动画内转身补偿")]
    [Tooltip("当前 Start/End 播放区间内实测的根旋转总角度，带正负号。用于平滑补足目标轴向。修改 Clip 或裁切区间后，请重新执行根旋转测量菜单。")]
    public float RootMotionTurnAngle = 180f;

    [Header("可修正区间")]
    [AnimationTime(AnimationTimeAttribute.Units.Normalized)]
    [Tooltip("补偿开始的片段时间；与 Animancer Start/End 一样，以完整 Clip 的归一化时间存储，并显示归一化、秒、帧三列。")]
    public float CorrectionStartTime;
    [AnimationTime(AnimationTimeAttribute.Units.Normalized)]
    [Tooltip("到达此片段时间时完成 100% 缺角补偿。缩短区间只会加快补偿，不会减少总补角；之后只保留动画原本的根旋转。")]
    public float CorrectionEndTime = 0.8f;

    [Min(0f), InspectorName("旋转收尾平滑时间（秒）")]
    [Tooltip("大于 0 时独立提取转身的根旋转。切出后 Brain 以此游戏时间平滑对齐模型，可跨越后继动作。0 使用原对齐方式。")]
    public float ExitYawSmoothTime;

    public PK_Turn180ClipTransition()
    {
        ApplyRootMotion = true;
        FadeDuration = 0f;
    }

    public override bool CanEnter(PK_PlayerControllerBrain brain)
    {
        // 短按是在松键后才确认，不能再要求当前仍有反向输入。
        return base.CanEnter(brain) && brain.IsGrounded &&
            (brain.HasTurnRequest || brain.WantsMovingLandingTurn || brain.WantsImmediateRunningTurn);
    }

    public override void OnEnter(PK_PlayerControllerBrain brain)
    {
        brain.BeginTurn();
    }

    public override void OnEnd(PK_PlayerControllerBrain brain)
    {
        brain.CompleteTurn();
    }
}

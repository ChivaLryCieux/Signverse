using System;
using Animancer;
using UnityEngine;

/// <summary>动作配置。运行时进度、输入和速度由角色持有，不写回本配置。</summary>
[Serializable]
public class PK_ClipTransition : ClipTransition, PK_IActionTransition
{
    [Header("姿态与位移")]
    [Tooltip("成功进入此动作后使用的控制姿态。")]
    public PK_PlayerPosture Posture = PK_PlayerPosture.Grounded;
    [Tooltip("使用动画根位移和根旋转，替代对应程序位移。地面与落地尊重此开关；空中仍由程序控制。实际执行者始终是 Brain。")]
    public bool ApplyRootMotion;

    [Header("切换规则")]
    public bool AllowEnter = true;
    [Tooltip("未配置 SO 的 Default Next Action 时，非循环动作结束后尝试回 Idle。")]
    public bool ReturnToIdleOnEnd;

    PK_PlayerPosture PK_IActionTransition.Posture { get => Posture; set => Posture = value; }
    bool PK_IActionTransition.ApplyRootMotion { get => ApplyRootMotion; set => ApplyRootMotion = value; }
    bool PK_IActionTransition.AllowEnter { get => AllowEnter; set => AllowEnter = value; }
    bool PK_IActionTransition.ReturnToIdleOnEnd { get => ReturnToIdleOnEnd; set => ReturnToIdleOnEnd = value; }

    #region 切换判断与生命周期
    public virtual bool CanEnter(PK_PlayerControllerBrain brain)
    {
        return AllowEnter;
    }

    public virtual void OnEnter(PK_PlayerControllerBrain brain) { }
    public virtual void OnExit(PK_PlayerControllerBrain brain) { }

    /// <summary>动作结束扩展入口；默认衔接由状态机统一处理。</summary>
    public virtual void OnEnd(PK_PlayerControllerBrain brain) { }
    #endregion
}

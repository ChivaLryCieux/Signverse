using Animancer;

/// <summary>PK 动作的共同契约，让单 Clip 和 Mixer 共用姿态、切换与生命周期规则。</summary>
public interface PK_IActionTransition : ITransitionDetailed, IHasEvents
{
    PK_PlayerPosture Posture { get; set; }
    bool ApplyRootMotion { get; set; }
    bool AllowEnter { get; set; }
    bool ReturnToIdleOnEnd { get; set; }
    bool CanEnter(PK_PlayerControllerBrain brain);
    void OnEnter(PK_PlayerControllerBrain brain);
    void OnExit(PK_PlayerControllerBrain brain);
    void OnEnd(PK_PlayerControllerBrain brain);
}

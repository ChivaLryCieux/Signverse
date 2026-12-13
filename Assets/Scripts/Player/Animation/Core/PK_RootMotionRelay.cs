using UnityEngine;

/// <summary>挂在 Animator 所在物体，转交根运动；自身不移动角色。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class PK_RootMotionRelay : MonoBehaviour
{
    public PK_PlayerControllerBrain Brain;
    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        // 始终提取根运动，由当前 SO 决定是否接收，切换动作时不反复重建 Animator。
        animator.applyRootMotion = true;
    }

    private void OnAnimatorMove()
    {
        if (Brain != null && Brain.isActiveAndEnabled && Brain.Animancer != null && Brain.Animancer.Animator == animator)
            Brain.ReceiveRootMotion(animator.deltaPosition, animator.deltaRotation);
    }
}

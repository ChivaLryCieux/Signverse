using UnityEngine;

/// <summary>每种地面模式使用的动作配置；不保存角色运行时状态。</summary>
[CreateAssetMenu(fileName = "PK_GroundedAnimations", menuName = "PK Animation/Grounded Animation Set")]
public sealed class PK_GroundedAnimationSetSO : ScriptableObject
{
    [Header("地面动作")]
    public PK_ClipTransitionSO Idle;
    [Tooltip("从 Idle 或 RunStop 同向起跑，以及重落地恢复同向跑步时播放。留空时直接接 Move。")]
    public PK_ClipTransitionSO RunStart;
    [Tooltip("当前只有一种移动速度，不区分走跑。")]
    public PK_ClipTransitionSO Move;
    [Tooltip("移动后松键使用的停步动作；留空则直接回 Idle。可用根位移迈完一步，输入打断时机在停步动作 SO 上设置。")]
    public PK_ClipTransitionSO RunStop;
    public PK_ClipTransitionSO Turn180;
    [Tooltip("反向长按使用的转身奔跑动作。需使用 PK_Turn180ClipTransition；留空时回退 Turn180。")]
    public PK_ClipTransitionSO TurnRun;
}

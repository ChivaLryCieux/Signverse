using UnityEngine;

/// <summary>主动起跳动作。跳高、重力和次数由技能与 PlayerCC 决定。</summary>
[CreateAssetMenu(fileName = "TakeoffSet", menuName = "PK Animation/Jump Animation Set")]
public sealed class PK_JumpAnimationSetSO : ScriptableObject
{
    public PK_ClipTransitionSO StationaryJump;
    public PK_ClipTransitionSO MovingJump;
}

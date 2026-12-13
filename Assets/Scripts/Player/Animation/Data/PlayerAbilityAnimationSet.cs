using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/Animation/Ability Animation Set")]
public sealed class PlayerAbilityAnimationSet : ScriptableObject
{
    public PK_ClipTransitionSO Dash, UltraDash, Flight;
    public PK_ClipTransitionSO ClimbUp, ClimbIdle, ClimbDown, Vault;
    [Header("梯子 · 对位过渡")]
    public PK_ClipTransitionSO EnterBottom, EnterTop, ExitBottom, ExitTop;
    public PK_ClipTransitionSO Charge;
    public AvatarMask ChargeMask;
}

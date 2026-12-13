using UnityEngine;

// A substitute rig evaluates the same clips. Route their Unity animation events to the controlling player.
public sealed class ProxyAnimationEvents : MonoBehaviour
{
    private PlayerCC owner;
    private PlayerBodyPresentation body;
    private PlayerSFX sounds;

    public void Bind(PlayerCC player, PlayerBodyPresentation presentation)
    {
        owner = player;
        body = presentation;
        sounds = player.GetComponent<PlayerSFX>();
    }

    public void PlayFootstep() => sounds?.PlayFootstep();
    public void PlayClimbingSFX() => sounds?.PlayClimbingSFX();
    public void PlayVautingSFX() => sounds?.PlayVautingSFX();
    public void ApplyRootMotion() => body?.ApplyRootMotion();
    public void LockRootMotion() => body?.LockRootMotion();
    public void DisablePlayerGravity() => body?.DisablePlayerGravity();
    public void RestorePlayerGravity() => body?.RestorePlayerGravity();
    public void OnClimbExitUpFinished() => body?.OnClimbExitUpFinished();
    public void EnableInput() => owner?.EnableInput();
    public void DisableInput() => owner?.DisableInput();
}

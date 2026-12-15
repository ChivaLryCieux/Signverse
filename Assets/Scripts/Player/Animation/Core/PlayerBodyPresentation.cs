using Animancer;
using UnityEngine;

// Actual skill execution requests presentation. Equipment or a held key alone cannot launch effects.
public sealed class PlayerBodyPresentation : MonoBehaviour
{
    public PlayerAbilityAnimationSet actions;
    private SVAudio.Handle chargeLoop, flightLoop;
    [SerializeField] private ParticleSystem jumpBoostVFX;
    [SerializeField, Min(0.01f)] private float maxChargeAnimTime = 0.5f;
    [SerializeField, Min(0.01f)] private float chargeReleaseReturnTime = 0.08f;
    [SerializeField, Min(0f)] private float longPressThreshold = 0.15f;
    private int dashFrame = -1, chargeFrame = -1, flightFrame = -1;
    private bool ultraDash, dashPlaying, flightPlaying, chargeSound, vaultRoot, vaultGravity, finishedVault;
    private bool preferLocomotionDuringCharge;
    private float chargeTime, previousHandProgress;
    private Transform handTarget;
    private AnimancerLayer chargeLayer;
    private PlayerCC owner;
    public bool Vaulting { get; private set; }
    public bool UseVaultRoot => vaultRoot;
    public bool SuppressVaultGravity => vaultGravity;

    public void RequestDash(bool ultra) { dashFrame = Time.frameCount; ultraDash = ultra; }
    public void RequestFlight() => flightFrame = Time.frameCount;
    public void RequestCharge(bool preferLocomotion = false)
    {
        chargeFrame = Time.frameCount;
        preferLocomotionDuringCharge = preferLocomotion;
    }
    public void SetHandTarget(Transform target) => handTarget = target;

    private void Awake() => owner = GetComponent<PlayerCC>();

    public void OnJump(bool boosted)
    {
        SVAudio.Play(SVCue.Jump);
        if (chargeSound) SVAudio.Play(SVCue.ChargeRelease);
        if (!boosted) return;
        SVAudio.Play(SVCue.Boost);
        if (jumpBoostVFX != null) jumpBoostVFX.Play();
    }

    public PK_ClipTransitionSO Resolve(PK_PlayerControllerBrain brain, PlayerCC player)
    {
        UpdateCharge(brain);
        bool dash = dashFrame == Time.frameCount;
        bool flight = flightFrame == Time.frameCount;
        if (dash && !dashPlaying) SVAudio.Play(ultraDash ? SVCue.UltraDash : SVCue.Dash);
        if (flight && !flightPlaying)
        {
            SVAudio.Play(SVCue.Flight);
            flightLoop = SVAudio.Play(SVCue.FlightLoop, transform);
        }
        else if (!flight && flightPlaying) flightLoop.Stop();
        dashPlaying = dash;
        flightPlaying = flight;

        if (player.ConsumeClimbExitUpAnimationRequest() && !Vaulting)
        {
            Vaulting = true;
            finishedVault = false;
            previousHandProgress = 0f;
        }
        if (Vaulting)
        {
            if (vaultGravity) player.RequestGravitySuppressed();
            var current = brain.StateMachine.CurrentAnimation;
            if (brain.StateMachine.CurrentAction == actions.Vault && current != null &&
                current.NormalizedTime >= current.NormalizedEndTime)
            {
                OnClimbExitUpFinished();
                Vaulting = vaultRoot = vaultGravity = false;
                handTarget = null;
            }
            else return actions.Vault;
        }
        bool enterDown = player.ConsumeClimbExitDownAnimationRequest();
        if (enterDown || player.isClimbing)
            return enterDown || player.ClimbInput < -0.1f ? actions.ClimbDown :
                player.ClimbInput > 0.1f ? actions.ClimbUp : actions.ClimbIdle;
        if (dash) return ultraDash ? actions.UltraDash : actions.Dash;
        if (flight && (!player.isGrounded || brain.MoveInput == 0 || brain.MoveInput == (int)brain.Facing))
            return actions.Flight;
        return null;
    }

    private void UpdateCharge(PK_PlayerControllerBrain brain)
    {
        bool charging = chargeFrame == Time.frameCount;
        bool started = charging && chargeTime <= 0f;
        chargeTime = charging ? chargeTime + Time.deltaTime : 0f;
        if (!charging && chargeSound) { chargeSound = false; chargeLoop.Stop(); }
        if (chargeTime >= longPressThreshold && charging && !chargeSound)
        {
            chargeSound = true;
            SVAudio.Play(SVCue.Charge);
            chargeLoop = SVAudio.Play(SVCue.ChargeLoop, transform);
        }
        if (!charging && chargeLayer == null) return;
        if (chargeLayer == null)
        {
            chargeLayer = brain.Animancer.Layers[1];
            chargeLayer.SetMask(actions.ChargeMask);
            chargeLayer.Weight = 0f;
        }
        if (started)
        {
            float weight = chargeLayer.Weight;
            chargeLayer.Play(actions.Charge).NormalizedTime = 0f;
            chargeLayer.Weight = weight;
        }
        // 只淡出覆盖层，让底层起跑、跑步和转身继续播放。蓄力计时和音效不随移动重置。
        bool showPose = charging && !(preferLocomotionDuringCharge && brain.HasGroundMoveInput);
        float target = showPose ? Mathf.Clamp01(chargeTime / maxChargeAnimTime) : 0f;
        float blendTime = charging && !preferLocomotionDuringCharge ? maxChargeAnimTime : chargeReleaseReturnTime;
        chargeLayer.Weight = Mathf.MoveTowards(chargeLayer.Weight, target, Time.deltaTime / blendTime);
    }

    // Existing vault clip's events. Root motion is always extracted by the relay.
    public void ApplyRootMotion() { if (Vaulting) vaultRoot = true; }
    public void LockRootMotion() => vaultRoot = false;
    public void DisablePlayerGravity() { if (Vaulting) vaultGravity = true; }
    public void RestorePlayerGravity() => vaultGravity = false;
    public void OnClimbExitUpFinished()
    {
        if (!Vaulting || finishedVault) return;
        finishedVault = true;
        owner.CompleteClimbExitUpAnimation();
        owner.EnableInput();
    }

    public void AlignHand(PK_PlayerControllerBrain brain, ref Vector3 delta)
    {
        if (handTarget == null || brain.StateMachine.CurrentAnimation == null || !brain.Animancer.Animator.isHuman) return;
        float progress = Mathf.Clamp01(brain.StateMachine.CurrentAnimation.NormalizedTime / 0.3f);
        if (progress <= previousHandProgress) return;
        Transform hand = brain.Animancer.Animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (hand == null) return;
        float fraction = (progress - previousHandProgress) / (1f - previousHandProgress);
        Vector3 error = handTarget.position - (hand.position + delta);
        delta += new Vector3(error.x, error.y, 0f) * fraction;
        previousHandProgress = progress;
    }

    private void OnDisable() { chargeLoop.Stop(); flightLoop.Stop(); }

    public void Cancel(PlayerCC player)
    {
        if (Vaulting && player != null) { player.FinishClimbExitUpAnimationLock(); player.EnableInput(); }
        chargeLoop.Stop();
        flightLoop.Stop();
        Vaulting = vaultRoot = vaultGravity = dashPlaying = flightPlaying = chargeSound = false;
        dashFrame = chargeFrame = flightFrame = -1;
        chargeTime = 0f;
        handTarget = null;
        if (chargeLayer != null) chargeLayer.Weight = 0f;
        chargeLayer = null;
    }
}

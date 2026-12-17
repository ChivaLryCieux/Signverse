using UnityEngine;

// 保留原有 Nature / Water / Other 三类和玩家中心探测。
public class PlayerSFX : MonoBehaviour
{
    public PlayerCC controller;
    [Min(0)] public float landingCooldown = .15f;
    public float rayDistance = 1.5f;
    public LayerMask groundLayer;
    private float lastLanding = -100;

    void Awake()
    {
        if (!controller) controller = GetComponentInParent<PlayerCC>();
    }

    public void Step(float gain)
    {
        if (!controller || controller.IsDead || !controller.isGrounded) return;
        Contact(SVCue.StepOther, gain);
    }

    public void StopFriction(float gain)
    {
        if (!controller || controller.IsDead || !controller.isGrounded) return;
        Contact(SVCue.StopOther, gain);
    }

    public void Land(bool heavy)
    {
        if (!controller || controller.IsDead || Time.time-lastLanding < landingCooldown) return;
        lastLanding=Time.time;
        Contact(heavy ? SVCue.HeavyOther : SVCue.LandOther, 1);
    }

    void Contact(SVCue first, float gain)
    {
        if (!Physics.Raycast(transform.position+Vector3.up*.1f, Vector3.down, out var hit,
            rayDistance, groundLayer, QueryTriggerInteraction.Ignore)) return;
        string tagName=hit.collider.tag;
        int index=tagName=="Nature" ? 1 : tagName=="Water" ? 2 : 0;
        if (SVAudio.Instance) SVAudio.Instance.Surface=index==0 ? "Other" : tagName;
        SVAudio.Play((SVCue)((int)first+index),transform,gain);
    }

    // 尚未迁移的外部旧剪辑兼容。
    public void PlayFootstep() => Step(1);
    public void PlayClimbingSFX() => SVAudio.Play(SVCue.Climb);
    public void PlayVautingSFX() => SVAudio.Play(SVCue.Vault);
}

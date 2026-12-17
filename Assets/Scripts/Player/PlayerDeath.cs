using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerCC))]
[RequireComponent(typeof(CharacterController))]
public class PlayerDeath : MonoBehaviour
{

    private const string HazardousTag = "Hazardous";

    [Header("摔落与重生")]
    [Tooltip("从离地到落地的高度差超过此值时摔死（米）。轻重落地动画另由 AirAndLandingSet 的触地速度阈值决定。")]
    public float deathDistance = 8.0f;
    public float respawnDelay = 3.0f;

    [Header("带电地板检测")]
    public float groundCheckDistance = 0.3f;
    public LayerMask groundLayer;

    private Vector3 currentCheckpoint;
    private bool isDead;

    private PlayerCC controller;
    private CharacterController characterController;
    private PlayerCameraRespawnReset cameraRespawnReset;
    private float airStartY;
    private bool wasGrounded;
    private float invincibleUntil;
    private int deathBlockRequestFrame = -1;
    private bool deathBlockedThisFrame;

    public bool IsDead => isDead;
    public bool IsInvincible => Time.time < invincibleUntil ||
                                (deathBlockRequestFrame >= 0 && Time.frameCount - deathBlockRequestFrame <= 1);
    public bool WasDeathBlockedThisFrame => deathBlockedThisFrame;

    private void Awake()
    {
        controller = GetComponent<PlayerCC>();
        characterController = GetComponent<CharacterController>();
        cameraRespawnReset = GetComponent<PlayerCameraRespawnReset>();
        if (cameraRespawnReset == null)
        {
            cameraRespawnReset = gameObject.AddComponent<PlayerCameraRespawnReset>();
        }

        currentCheckpoint = transform.position;
    }

    private void LateUpdate()
    {
        if (controller.AnimationBrain == null) ResolveMovementDeath();
    }

    // The animated body calls this after its last capsule move and before choosing a landing.
    public void ResolveMovementDeath()
    {
        deathBlockedThisFrame = false;

        if (isDead)
        {
            return;
        }

        CheckElectricFloor();
        HandleFallDeath();
    }

    private int lastCheckpointIndex = -1;

    // 最后触发检查点的标号（-1 表示未分配），供存档与 UI 使用。
    public int LastCheckpointIndex => lastCheckpointIndex;

    public void SetCheckpoint(Vector3 checkpointPosition, int index = -1)
    {
        currentCheckpoint = checkpointPosition;
        lastCheckpointIndex = index;
        Debug.Log($"<color=green>已更新存档点：</color>{currentCheckpoint} (标号 {index})");
        SaveManager.Instance?.CaptureAndSave(controller);
    }

    // 当前存档点位置（供存档系统采集）。
    public Vector3 CurrentCheckpoint => currentCheckpoint;

    // 「继续游戏」时把玩家直接放到指定存档点（不走死亡重生流程，不触发存档写入）。
    public void PlaceAtCheckpoint(Vector3 position)
    {
        currentCheckpoint = position;

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.position = new Vector3(position.x, position.y, 0f);

        if (characterController != null)
        {
            characterController.enabled = true;
            // 强制 CharacterController 同步到新的 transform 位置，否则在场景刚加载时传送可能不生效
            Physics.SyncTransforms();
        }

        controller.SetVerticalVelocity(-2f);
        controller.SetClimbState(false, 0f);
        controller.ClearMovementLocks();

        controller.ResetAnimation(controller.GetFacing());
        airStartY = position.y;
        wasGrounded = false;

        Debug.Log($"[PlayerDeath] 继续游戏：传送到存档点 {position}，传送后位置 {transform.position}");
    }

    public void Die()
    {
        Die(false);
    }

    public void ForceDie()
    {
        Die(true);
    }

    public void RespawnAtLastCheckpoint()
    {
        StopAllCoroutines();
        RespawnAtCheckpoint();
    }

    private void Die(bool ignoreInvincibility)
    {
        if (isDead)
        {
            return;
        }

        if (!ignoreInvincibility && IsInvincible)
        {
            deathBlockedThisFrame = true;
            return;
        }

        isDead = true;
        if (SVAudio.Instance) SVAudio.Instance.Dead = true;
        SVAudio.Play(SVCue.Death);
        controller.SetVerticalVelocity(0f);
        controller.SetClimbState(false, 0f);
        controller.isGrounded = false;
        controller.ClearMovementLocks();
        controller.SetInputEnabled(false);
        if (InteractionPanelController.Instance != null && InteractionPanelController.Instance.IsShowingDetail)
            InteractionPanelController.Instance.Hide();
        controller.SetDeathPresentationActive(true);
        characterController.enabled = false;

        Debug.Log($"<color=red>角色死亡！{respawnDelay:F1} 秒后将在存档点复活。</color>");
        StartCoroutine(RespawnAfterDelay());
    }

    public void Kill()
    {
        Die();
    }

    public void RequestDeathBlock()
    {
        deathBlockRequestFrame = Time.frameCount;
    }

    public void GrantInvincibility(float duration)
    {
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + Mathf.Max(0f, duration));
    }

    public void ResetFallDeathHeight()
    {
        airStartY = controller.GetControlTransform().position.y;
        var active = controller.GetCharacterController();
        wasGrounded = active != null && active.isGrounded;
    }

    public bool ConsumeDeathBlockedThisFrame()
    {
        if (!deathBlockedThisFrame)
        {
            return false;
        }

        deathBlockedThisFrame = false;
        return true;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        TryDieFromHazard(hit.collider);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryDieFromHazard(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryDieFromHazard(collision.collider);
    }

    private void TryDieFromHazard(Collider hazardCollider)
    {
        if (isDead || hazardCollider == null || !hazardCollider.CompareTag(HazardousTag))
        {
            return;
        }

        Die();
    }

    private void CheckElectricFloor()
    {
        if (!Physics.Raycast(controller.GetControlTransform().position, Vector3.down, out RaycastHit hit, groundCheckDistance, groundLayer))
        {
            return;
        }

        ElectricFloor floor = hit.collider.GetComponent<ElectricFloor>();
        if (floor != null && floor.isElectrified)
        {
            Die();
        }
    }

    private void HandleFallDeath()
    {
        var active = controller.GetCharacterController();
        bool isGrounded = controller.AnimationBrain != null ? controller.isGrounded : active != null && active.isGrounded;
        float currentY = controller.GetControlTransform().position.y;

        // 下梯已走过的高度不计为坠落。中途失去攀爬能力时从最后一次抓稳处计距。
        if (controller.AnimationBrain != null && controller.AnimationBrain.OnLadder)
        {
            airStartY = currentY;
            wasGrounded = false;
            return;
        }

        if (wasGrounded && !isGrounded)
        {
            airStartY = currentY;
        }

        if (!wasGrounded && isGrounded)
        {
            float fallHeight = airStartY - currentY;
            if (fallHeight > deathDistance && !controller.isClimbInvincible)
            {
                Die();
            }
        }

        wasGrounded = isGrounded;
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);
        RespawnAtCheckpoint();
    }

    private void RespawnAtCheckpoint()
    {
        Vector3 previousPosition = transform.position;
        Vector3 respawnPosition = new Vector3(currentCheckpoint.x, currentCheckpoint.y, 0f);
        bool wasCharacterControllerEnabled = characterController != null && characterController.enabled;
        bool wasDead = isDead;

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.position = respawnPosition;
        //确保没有交互状态残留问题
        InteractionPanelTrigger[] triggers = FindObjectsOfType<InteractionPanelTrigger>(true);

        for (int i = 0; i < triggers.Length; i++)
        {
            triggers[i].ForceExit();
        }
        //确保结束
        transform.forward = Vector3.right;

        controller.ResetAnimation(Vector3.right);
        controller.SetFacing(Vector3.right);
        controller.SetVerticalVelocity(-2f);
        controller.SetClimbState(false, 0f);
        controller.ClearMovementLocks();

        airStartY = respawnPosition.y;
        wasGrounded = false;
        isDead = false;
        if (SVAudio.Instance) SVAudio.Instance.Dead = false;
        invincibleUntil = 0f;
        deathBlockRequestFrame = -1;
        deathBlockedThisFrame = false;

        if (characterController != null)
        {
            characterController.enabled = wasCharacterControllerEnabled || wasDead;
        }

        controller.SetDeathPresentationActive(false);
        controller.SetInputEnabled(true);
        ResetRespawnCamera(previousPosition, respawnPosition);

        Debug.Log("<color=cyan>角色已在存档点复活。</color>");
    }

    private void ResetRespawnCamera(Vector3 previousPosition, Vector3 respawnPosition)
    {
        if (cameraRespawnReset == null)
        {
            cameraRespawnReset = GetComponent<PlayerCameraRespawnReset>();
        }

        if (cameraRespawnReset != null)
        {
            cameraRespawnReset.ResetAfterRespawn(previousPosition, respawnPosition);
        }
    }
}

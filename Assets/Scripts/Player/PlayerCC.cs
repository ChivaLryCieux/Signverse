using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using Skills; 
using System;

// ===== PlayerCC 12大功能分区总览（部分技能相关已迁移） =====
// 01. 基础配置、引用与运行时缓存
// 02. 技能脚本访问接口
// 03. 技能拥有、装备与装配限制
// 04. 技能解锁、朝向、检查点、死亡与调试绘制
// 05. 技能装配地面检测
// 06. 朝向、移动与控制代理
// 07. 攀爬状态、翻越请求与过渡触发器
// 08. 姿态、隐身与重力状态刷新
// 09. 死亡表现控制
// 10. 死亡标志、渲染器与碰撞体显隐
// 11. Unity 生命周期与主循环
// 12. 每帧移动、技能更新与物理辅助

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerDeath))]
[RequireComponent(typeof(SkillController))]
public class PlayerCC : MonoBehaviour
{
    // ===== 01. 基础配置、引用与运行时缓存 =====

    [NonSerialized] public bool isClimbInvincible;
    private const float MinClimbExitUpInputLockDuration = 3f;
    public AudioSource audioSource;
    public AudioClip deathSFX;
    public bool hasDoorPickup;

    public enum Posture
    {
        Grounded,
        Airborne,
        Climbing
    }

    public event Action<SkillBase> SkillUnlocked
    {
        add => EnsureSkillController().SkillUnlocked += value;
        remove => EnsureSkillController().SkillUnlocked -= value;
    }

    private CharacterController cachedController;
    public CharacterController cc => cachedController != null ? cachedController : cachedController = GetComponent<CharacterController>();
    private bool acceptsInput;
    public bool CanReadInput => acceptsInput && !GameInput.UIOnly && playerActions.enabled;
    private PlayerControls.PlayerActions playerActions;
    private PlayerDeath playerDeath;
    private SkillController skillController;
    private CloakEffectController cloakEffect;
    private CharacterController controlProxy;
    private Transform controlProxyTransform;
    private readonly List<Collider> disabledOwnerCollidersForProxy = new List<Collider>();
    private bool ownerControllerEnabledBeforeProxy;
    private readonly Dictionary<Renderer, bool> rendererVisibilityBeforeDeath = new Dictionary<Renderer, bool>();
    private readonly List<Collider> disabledCollidersForDeath = new List<Collider>();
    private bool deathPresentationActive;

    [SerializeField] private Transform deathSign;
    [SerializeField] private string deathSignName = "DeathSign";
    [SerializeField] private bool hideDeathSignOnAwake = true;

    [Tooltip("单位 m/s²，必须为负数。越负，上升和下落都越快。起跳速度会按技能的目标高度重新计算。")]
    public float gravity = -25f;
    [Tooltip("仅在竖直速度小于 0 时生效。倍率越大下落越快，也越容易触发重落地。")]
    public float fallMultiplier = 1.6f;
    [SerializeField, Min(0), Tooltip("从成功地面起跳开始计时，包含腾空时间。0 表示无额外冷却。空中续跳独立。")]
    private float groundJumpCooldown;
    [SerializeField] private float turnInputThreshold = 0.1f;

    [SerializeField] private float ceilingHitFallVelocity = -0.5f;
    [SerializeField] private PlayerObstacleProbe obstacleProbe = new PlayerObstacleProbe();

    private float verticalVelocity;
    private Vector3 facingDirection = Vector3.right;
    private float moveXDisableTimer;
    private int gravitySuppressedFrame = -1;
    private bool climbExitMoveActive;
    private float climbExitMoveTimer;
    private Vector3 climbExitMoveVelocity;
    private LayerMask climbExitGroundMask;
    private float climbExitGroundSnapDistance;

    [NonSerialized] public bool isGrounded;
    [NonSerialized] public bool isClimbing;
    private bool isCloaked;
    private Posture currentPosture;
    public Posture CurrentPosture 
    { 
        get => currentPosture; 
        private set => currentPosture = value; 
    }
    public PK_PlayerControllerBrain AnimationBrain { get; private set; }
    private PlayerBodyPresentation bodyPresentation;
    private float lastGroundJump = float.NegativeInfinity;
    public bool GroundJumpReady => Time.time - lastGroundJump >= groundJumpCooldown;
    public bool HorizontalLocked => moveXDisableTimer > 0f || climbExitUpAnimationLock;
    internal int GroundJumpCount { get; private set; }
    internal void RecordGroundJump()
    {
        lastGroundJump = Time.time;
        GroundJumpCount++;
    }
    public bool TryJump(float height, bool continuation = false, bool ownHorizontal = false, bool boosted = false)
    {
        if (height <= 0f || gravity >= 0f || IsDead || CurrentPosture == Posture.Climbing) return false;
        if (AnimationBrain != null)
        {
            if (!AnimationBrain.TryTakeoff(height, continuation, ownHorizontal)) return false;
            bodyPresentation.OnJump(boosted);
        }
        else
        {
            if (!continuation && (!isGrounded || !GroundJumpReady)) return false;
            if (!continuation) RecordGroundJump();
            SetJumpType(Mathf.Abs(GetMoveInput().x) > 0.1f ? 1 : 0);
            SetVerticalVelocity(Mathf.Sqrt(-2f * gravity * height));
        }
        return true;
    }

    public void ShowCharge(bool preferLocomotion = false) => bodyPresentation?.RequestCharge(preferLocomotion);
    public void SignalDash(bool ultra) => bodyPresentation?.RequestDash(ultra);
    public void SignalFlight() => bodyPresentation?.RequestFlight();
    public void ResetAnimation(Vector3 direction)
    {
        groundSupport = null;
        skillController?.ClearRuntime(this);
        SetDashPosture(0f);
        lastGroundJump = float.NegativeInfinity;
        facingDirection = direction;
        AnimationBrain?.ResetPose(direction);
    }

    public float VerticalVelocity => verticalVelocity;
    public int JumpType { get; private set; }
    public float DashPosture { get; private set; }
    public bool UltraDashActive { get; private set; }
    public float ClimbInput { get; private set; }
    public bool IsCloaked => isCloaked;
    public bool IsClimbExitMoveActive => climbExitMoveActive;
    public bool UsesEquippedSkillLoadout => EnsureSkillController().UsesEquippedSkillLoadout;
    public bool IsInClimbTransitionTrigger => climbTransitionTriggerCount > 0;
    public ClimbTransitionTrigger ActiveClimbTransitionTrigger { get; private set; }
    public bool IsInClimbVolume => ActiveClimbTransitionTrigger != null && ActiveClimbTransitionTrigger.ActsAsClimbVolume;
    private int climbTransitionTriggerCount;
    private bool climbExitUpRequested;
    private bool climbExitDownRequested;
    private bool climbExitUpAnimationLock;
    private float climbExitUpAnimationLockTimer;
    private bool hasQueuedClimbExitUpForcedMove;
    private Vector2 queuedClimbExitUpForcedOffset;
    private float queuedClimbExitUpForcedMoveDuration;

    [SerializeField, HideInInspector, FormerlySerializedAs("startingSkills")]
    private List<SkillBase> legacyStartingSkills = new List<SkillBase>();
    [SerializeField, HideInInspector, FormerlySerializedAs("unlockedSkills")]
    private List<SkillBase> legacyUnlockedSkills = new List<SkillBase>();
    [SerializeField, HideInInspector, FormerlySerializedAs("equippedSkills")]
    private List<SkillBase> legacyEquippedSkills = new List<SkillBase>();
    [SerializeField, HideInInspector, FormerlySerializedAs("masterDatabase")]
    private SkillDatabase legacyMasterDatabase;

    [SerializeField] private bool drawGroundedGizmo = true;
    [SerializeField] private float groundedGizmoOffsetY;

    [SerializeField, HideInInspector, FormerlySerializedAs("skillLoadoutSurfaceTags")]
    private List<string> legacySkillLoadoutSurfaceTags = new List<string>()
    {
        "Nature",
        "Water"
    };
    [SerializeField, HideInInspector, FormerlySerializedAs("skillLoadoutSurfaceMask")]
    private LayerMask legacySkillLoadoutSurfaceMask = ~0;
    [SerializeField, HideInInspector, FormerlySerializedAs("skillLoadoutSurfaceCheckDistance")]
    private float legacySkillLoadoutSurfaceCheckDistance = 0.25f;

    [SerializeField] private float climbExitUpInputLockDuration = 3f;

    // ===== 02. 技能脚本访问接口 =====

    public CharacterController GetCharacterController() => controlProxy != null ? controlProxy : cc;
    public Transform GetControlTransform() => controlProxyTransform != null ? controlProxyTransform : transform;
    public Vector2 GetRawMoveInput()
    {
        if (!CanReadInput) return Vector2.zero;
        Vector2 kb = playerActions.Move.ReadValue<Vector2>();
        Vector2 mobile = MobileInputManager.MoveInput;
        Vector2 combined = kb + mobile;
        return Vector2.ClampMagnitude(combined, 1f);
    }

    public Vector2 GetMoveInput()
    {
        Vector2 input = GetRawMoveInput();
        if (moveXDisableTimer > 0f || climbExitUpAnimationLock)
        {
            input.x = 0f;
        }

        return input;
    }

    public bool IsJumpPressed() => CanReadInput && CurrentPosture != Posture.Climbing &&
        (playerActions.Jump.IsPressed() || MobileInputManager.JumpHeld);
    public bool WasJumpPressed()
    {
        if (!CanReadInput || CurrentPosture == Posture.Climbing) return false;
        bool kb = playerActions.Jump.WasPressedThisFrame();
        bool mobile = MobileInputManager.JumpPressed;
        MobileInputManager.JumpPressed = false; // 消费后重置，不依赖执行顺序
        return kb || mobile;
    }

    public bool WasJumpReleased()
    {
        if (!CanReadInput || CurrentPosture == Posture.Climbing) return false;
        bool kb = playerActions.Jump.WasReleasedThisFrame();
        bool mobile = MobileInputManager.JumpReleased;
        MobileInputManager.JumpReleased = false;
        return kb || mobile;
    }

    public bool IsDashPressed() => CanReadInput && CurrentPosture != Posture.Climbing &&
        playerActions.Dash.IsPressed();
    public bool WasDashPressed()
    {
        if (!CanReadInput || CurrentPosture == Posture.Climbing) return false;
        bool kb = playerActions.Dash.WasPressedThisFrame();
        bool mobile = MobileInputManager.DashPressed;
        MobileInputManager.DashPressed = false;
        return kb || mobile;
    }

    public bool IsHidePressed() => CanReadInput && (playerActions.Hide.IsPressed() || MobileInputManager.HideHeld);
    public bool WasHidePressed()
    {
        if (!CanReadInput) return false;
        bool kb = playerActions.Hide.WasPressedThisFrame();
        bool mobile = MobileInputManager.HidePressed;
        MobileInputManager.HidePressed = false;
        return kb || mobile;
    }

    public Vector3 GetFacing() => AnimationBrain != null ? Vector3.right * AnimationBrain.AimDirection : facingDirection;
    internal void ResolveMovementDeath() => playerDeath?.ResolveMovementDeath();
    public bool IsDead => playerDeath != null && playerDeath.IsDead;
    public bool IsPosture(Posture posture) => CurrentPosture == posture;
    public void SetVerticalVelocity(float val) => verticalVelocity = val;
    public void RequestGravitySuppressed()
    {
        gravitySuppressedFrame = Time.frameCount;
        verticalVelocity = 0f;
    }
    public void SetJumpType(int type) => JumpType = Mathf.Max(0, type);
    public void SetDashPosture(float posture)
    {
        DashPosture = Mathf.Clamp01(posture);
        if (DashPosture <= 0.01f)
        {
            UltraDashActive = false;
        }
    }
    public void SetUltraDashActive(bool active) => UltraDashActive = active;
    public void DisableMoveXFor(float duration)
    {
        moveXDisableTimer = Mathf.Max(moveXDisableTimer, duration);
    }

    public void ClearMovementLocks()
    {
        moveXDisableTimer = 0f;
        climbExitUpAnimationLock = false;
        climbExitUpAnimationLockTimer = 0f;
        hasQueuedClimbExitUpForcedMove = false;
    }

    public void SetInputEnabled(bool enabled)
    {
        acceptsInput = enabled && isActiveAndEnabled;
        GameInput.SetPlayerEnabled(this, acceptsInput);
    }
    public void EnableInput()
    {
        SetInputEnabled(true);
    }
    public void DisableInput()
    {
        SetInputEnabled(false);
    }

    // ===== 03. 技能拥有、装备与装配限制 =====

    public List<SkillBase> startingSkills
    {
        get => EnsureSkillController().StartingSkills;
        set => EnsureSkillController().StartingSkills = value;
    }

    public List<SkillBase> unlockedSkills
    {
        get => EnsureSkillController().UnlockedSkills;
        set => EnsureSkillController().UnlockedSkills = value;
    }

    public List<SkillBase> equippedSkills
    {
        get => EnsureSkillController().EquippedSkills;
        set => EnsureSkillController().EquippedSkills = value;
    }

    public SkillDatabase masterDatabase
    {
        get => EnsureSkillController().MasterDatabase;
        set => EnsureSkillController().MasterDatabase = value;
    }

    public bool HasUnlockedSkill(string id)
    {
        return EnsureSkillController().HasUnlockedSkill(id);
    }

    public bool HasUnlockedSkill<T>() where T : SkillBase
    {
        return EnsureSkillController().HasUnlockedSkill<T>();
    }

    public bool HasEquippedSkill(string id)
    {
        return EnsureSkillController().HasEquippedSkill(id);
    }

    public bool HasEquippedSkill<T>() where T : SkillBase
    {
        return EnsureSkillController().HasEquippedSkill<T>();
    }

    public bool IsStandingOnRestrictedSurface() => EnsureSkillController().IsStandingOnRestrictedSurface(this);

    public bool CanModifySkillLoadout()
    {
        return EnsureSkillController().CanModifySkillLoadout(this);
    }

    // 检测脚下是否有任意碰撞体（不限标签），用于判断玩家是否站在地面上（而非空中）。
    public bool IsStandingOnAnySurface()
    {
        return EnsureSkillController().IsStandingOnAnySurface(this);
    }

    public void SetEquippedSkills(IList<SkillBase> skills)
    {
        EnsureSkillController().SetEquippedSkills(skills);
    }

    private SkillController EnsureSkillController()
    {
        if (skillController == null)
        {
            skillController = GetComponent<SkillController>();
        }

        if (skillController == null)
        {
            skillController = gameObject.AddComponent<SkillController>();
        }

        MigrateLegacySkillData();
        return skillController;
    }

    private void MigrateLegacySkillData()
    {
        if (skillController == null)
        {
            return;
        }

        skillController.InitializeFromLegacy(
            legacyStartingSkills,
            legacyUnlockedSkills,
            legacyEquippedSkills,
            legacyMasterDatabase,
            legacySkillLoadoutSurfaceTags,
            legacySkillLoadoutSurfaceMask,
            legacySkillLoadoutSurfaceCheckDistance);
    }

    // ===== 04. 技能解锁、朝向、检查点、死亡与调试绘制 =====

    public void UnlockNewSkill(string id)
    {
        EnsureSkillController().UnlockNewSkill(id);
    }

    private void HandleIntrinsicFacing()
    {
        if (PausePanelController.IsPaused)
        {
            return;
        }

        if (CurrentPosture == Posture.Climbing)
        {
            return;
        }

        float horizontal = GetMoveInput().x;

        if (Mathf.Abs(horizontal) <= turnInputThreshold)
        {
            return;
        }

        SetFacing(horizontal > 0f ? Vector3.right : Vector3.left);
    }

    public void UnlockSkill(SkillBase skill)
    {
        EnsureSkillController().UnlockSkill(skill);
    }

    private void InitializeStartingSkills()
    {
        EnsureSkillController().InitializeStartingSkills();
    }

    public void SetCheckpoint(Vector3 checkpointPosition, int index = -1)
    {
        if (playerDeath != null)
        {
            playerDeath.SetCheckpoint(checkpointPosition, index);
        }
    }

    public void Die()
    {
        if (playerDeath != null)
        {
            if (isClimbInvincible)
            {
                Debug.Log("[PlayerCC] 无敌状态，死亡被拦截");
                return;
            }
            playerDeath.Die();
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        var active = GetCharacterController();
        if (obstacleProbe == null || active == null || !active.gameObject.scene.IsValid()) return;
        int direction = Application.IsPlaying(this) ? (GetFacing().x < 0f ? -1 : 1) :
            (active.transform.forward.x < 0f ? -1 : 1);
        obstacleProbe.DrawSelected(active, transform, direction);
    }
#endif

    private void OnDrawGizmos()
    {
        if (!drawGroundedGizmo)
        {
            return;
        }

        CharacterController debugCc = cc;
        if (debugCc == null)
        {
            return;
        }

        Gizmos.color = isGrounded ? Color.green : Color.red;

        Vector3 worldCenter = transform.TransformPoint(debugCc.center);
        float bottomOffset = Mathf.Max(0f, debugCc.height * 0.5f - debugCc.radius);
        Vector3 bottomSphereCenter = worldCenter + Vector3.down * bottomOffset + Vector3.up * groundedGizmoOffsetY;

        Gizmos.DrawWireSphere(bottomSphereCenter, debugCc.radius);
        Gizmos.DrawLine(worldCenter, bottomSphereCenter);
    }

    // ===== 05. 技能装配地面检测 =====

    // 地面检测实现已迁移到 SkillController，PlayerCC 通过 CanModifySkillLoadout 保留统一入口。

    // ===== 06. 朝向、移动与控制代理 =====

    public void SetFacing(Vector3 dir)
    {
        if (dir.sqrMagnitude <= 0.01f)
        {
            return;
        }

        facingDirection = dir;
        if (AnimationBrain != null) AnimationBrain.AimGroundAction(dir.x < 0f ? -1 : 1);
        else GetControlTransform().forward = dir.normalized;
    }

    // 攀爬和翻越已有贴合、离梯逻辑，保持其位移路径。
    private bool CheckObstacles => !isClimbing && !climbExitMoveActive &&
        (AnimationBrain == null || !AnimationBrain.IsVaulting);

    internal bool IsPathBlocked(int direction) => direction != 0 && CheckObstacles &&
        obstacleProbe.FreeDistance(GetCharacterController(), transform, direction, 0f, grounded: isGrounded) <= 0f;

    // Brain 完成本帧最后一次移动后提交接地。下一帧技能和动画沿用同一结果。
    private CharacterController groundSupport;

    internal CollisionFlags MoveLocomotion(Vector3 delta, bool followGround)
    {
        var body = GetCharacterController();
        groundSupport = body;
        float offset = obstacleProbe.GroundOffset;
        if (!followGround || !CheckObstacles || offset <= 0f || delta.y >= 0f)
        {
            float startY = body.transform.position.y;
            var contact = MoveCharacter(delta);
            // 下落擦过陡面也可能收到 Below。只有确实站稳或脚下存在可行走面才触发落地。
            if (CheckObstacles && delta.y < 0f && (contact & CollisionFlags.Below) != 0 &&
                body.enabled && body.transform.position.y < startY - 0.001f &&
                !obstacleProbe.TryGroundDistance(body, transform, 0f, 0.02f, out _, out _))
                contact &= ~CollisionFlags.Below;
            return contact;
        }

        // 快跑或低帧率时分段走坡，避免单帧跨度超过贴地范围。失去支撑后不再捕获远端地面。
        // 单步水平跨度还要容纳最大可走坡度带来的抬升，防止在低帧率下跨过坡脚。
        float maxGrade = Mathf.Tan(Mathf.Min(body.slopeLimit, 85f) * Mathf.Deg2Rad);
        float stride = Mathf.Min(body.bounds.extents.x * 0.5f, offset / Mathf.Max(1f, maxGrade));
        int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(delta.x) / Mathf.Max(0.05f, stride)), 1, 6);
        Vector3 step = delta / steps;
        float followDistance = obstacleProbe.GroundFollowSpeed * Time.deltaTime / steps;
        CollisionFlags flags = CollisionFlags.None;
        for (int i = 0; i < steps; i++)
        {
            Vector3 start = body.transform.position;
            flags = (flags & ~CollisionFlags.Below) | MoveCharacter(step, followGround);
            if (!body.enabled || IsDead) break;
            if ((flags & CollisionFlags.Sides) != 0) step.x = 0f;
            if ((flags & CollisionFlags.Below) != 0 || !followGround) continue;

            Vector3 moved = body.transform.position - start;
            float remaining = Mathf.Max(0f, offset + Mathf.Min(0f, moved.y));
            if (!obstacleProbe.TryGroundDistance(body, transform, 0f, remaining, out float gap, out float grade))
            {
                followGround = false;
                continue;
            }

            float down = Mathf.Max(followDistance, -grade * moved.x) + moved.y;
            if (down > 0f && gap >= 0f)
            {
                flags |= body.Move(Vector3.down * Mathf.Min(down, gap + 0.002f));
                if (!body.enabled || IsDead) break;
            }
            // 缓降尚未贴到表面时，实测可行走支撑仍然有效。
            flags |= CollisionFlags.Below;
        }
        return flags;
    }

    public CollisionFlags MoveCharacter(Vector3 delta) => MoveCharacter(delta, false);

    private CollisionFlags MoveCharacter(Vector3 delta, bool followGround)
    {
        CharacterController activeController = GetCharacterController();
        if (activeController == null || !activeController.enabled)
        {
            return CollisionFlags.None;
        }

        // 输入可已反向或松开，惯性、根运动和冲刺仍须按本次实际位移方向检测。
        bool stopped = false;
        float stepRise = 0f;
        if (delta.x != 0f && CheckObstacles)
        {
            int direction = delta.x > 0f ? 1 : -1;
            float travel = Mathf.Abs(delta.x);
            float available = obstacleProbe.FreeDistance(activeController, transform, direction, travel, out stepRise,
                grounded: followGround || (isGrounded && delta.y <= 0f));
            if (available <= travel)
            {
                delta.x = direction * available;
                stopped = true;
            }
        }
        float beforeX = activeController.transform.position.x;
        float requestedX = delta.x;
        CollisionFlags liftFlags = CollisionFlags.None;
        bool mountingStep = followGround && !stopped && stepRise > 0f;
        bool supportedStep = false;
        // 预先沿可行走坡面抬脚，避免临界坡度的浮点误差被 CC 当成侧撞。上方仍受胶囊碰撞限制。
        if (followGround && !stopped && delta.x != 0f && stepRise <= 0f &&
            obstacleProbe.TryGroundDistance(activeController, transform, delta.x, 0f, out float gap, out float grade) &&
            grade * delta.x > 0f && gap < -0.001f && -gap <= obstacleProbe.GroundOffset + 0.001f)
            stepRise = -gap;
        if (followGround && !stopped && stepRise > 0f)
        {
            float rise = mountingStep ? Mathf.Min(stepRise, Mathf.Abs(delta.x) * 1.5f) : stepRise;
            liftFlags = activeController.Move(Vector3.up * (rise + 0.002f));
            if (!activeController.enabled || IsDead) return CollisionFlags.None;
            // 上坡把水平推进和向下压地分开，避免一次斜向 Move 在坡度上限被当成撞墙。
            liftFlags |= activeController.Move(Vector3.right * delta.x);
            if (!activeController.enabled || IsDead) return CollisionFlags.None;
            delta.x = 0f;
            // 只有脚下还有真实支撑时才保留预抬高度，碰顶、侧撞和悬空仍正常执行重力。
            if (mountingStep && (liftFlags & (CollisionFlags.Above | CollisionFlags.Sides)) == 0 &&
                obstacleProbe.TryGroundDistance(activeController, transform, 0f, obstacleProbe.GroundOffset, out _, out _))
            {
                supportedStep = true;
            }
        }
        CollisionFlags moveFlags = supportedStep ? liftFlags | CollisionFlags.Below :
            activeController.Move(delta) | (liftFlags & ~CollisionFlags.Below);
        if (stopped) moveFlags |= CollisionFlags.Sides;
        // 同帧技能位移和 Brain 的重力位移可能分别调用 Move。逐次核算，避免把挤出量算作惯性。
        if (AnimationBrain != null && (moveFlags & CollisionFlags.Sides) == 0)
            AnimationBrain.RecordHorizontalTravel(requestedX, activeController.transform.position.x - beforeX);
        HandleMoveCollisionFlags(moveFlags, delta);
        return moveFlags;
    }


    public void PlaceCapsuleBottomAt(Vector3 bottomPosition)
    {
        groundSupport = null;
        if (cc == null)
        {
            transform.position = new Vector3(bottomPosition.x, bottomPosition.y, 0f);
            return;
        }

        Vector3 targetPosition = bottomPosition;
        targetPosition.y = bottomPosition.y - cc.center.y + cc.height * 0.5f;

        bool wasEnabled = cc.enabled;
        cc.enabled = false;
        transform.position = new Vector3(targetPosition.x, targetPosition.y, 0f);
        cc.enabled = wasEnabled;
    }


    public void BeginControlProxy(CharacterController proxy)
    {
        if (proxy == null)
        {
            return;
        }

        ownerControllerEnabledBeforeProxy = cc != null && cc.enabled;
        if (cc != null)
        {
            cc.enabled = false;
        }

        DisableOwnerCollidersForProxy(proxy.transform);
        controlProxy = proxy;
        controlProxyTransform = proxy.transform;
        controlProxy.enabled = true;
        Vector3 direction = GetFacing();
        controlProxyTransform.forward = direction;
        AnimationBrain?.ChangeControlBody(proxy, direction);
        playerDeath?.ResetFallDeathHeight();
    }

    public void EndControlProxy(bool teleportPlayerToProxy)
    {
        if (controlProxy == null)
        {
            return;
        }

        Vector3 proxyPosition = controlProxy.transform.position;
        Vector3 proxyForward = GetFacing();

        controlProxy = null;
        controlProxyTransform = null;

        if (teleportPlayerToProxy)
        {
            if (cc != null)
            {
                cc.enabled = false;
            }

            transform.position = new Vector3(proxyPosition.x, proxyPosition.y, 0f);
            transform.forward = proxyForward.sqrMagnitude > 0.01f ? proxyForward.normalized : facingDirection;
        }

        if (cc != null)
        {
            cc.enabled = ownerControllerEnabledBeforeProxy;
        }

        RestoreOwnerCollidersForProxy();

        if (proxyForward.sqrMagnitude > 0.01f)
        {
            facingDirection = proxyForward.normalized;
            AnimationBrain?.ChangeControlBody(null, facingDirection);
            playerDeath?.ResetFallDeathHeight();
        }
    }

    private void DisableOwnerCollidersForProxy(Transform proxyRoot)
    {
        RestoreOwnerCollidersForProxy();

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider targetCollider = colliders[i];
            if (targetCollider == null || !targetCollider.enabled)
            {
                continue;
            }

            if (proxyRoot != null && targetCollider.transform.IsChildOf(proxyRoot))
            {
                continue;
            }

            targetCollider.enabled = false;
            disabledOwnerCollidersForProxy.Add(targetCollider);
        }
    }

    private void RestoreOwnerCollidersForProxy()
    {
        for (int i = 0; i < disabledOwnerCollidersForProxy.Count; i++)
        {
            Collider targetCollider = disabledOwnerCollidersForProxy[i];
            if (targetCollider != null)
            {
                targetCollider.enabled = true;
            }
        }

        disabledOwnerCollidersForProxy.Clear();
    }

    // ===== 07. 攀爬状态、翻越请求与过渡触发器 =====

    public void SetClimbState(bool climbing, float input)
    {
        isClimbing = climbing;
        if (!climbing) isClimbInvincible = false;
        ClimbInput = climbing ? Mathf.Clamp(input, -1f, 1f) : 0f;


        RefreshPosture();
    }

    public void EnterClimbTransitionTrigger()
    {
        EnterClimbTransitionTrigger(null);
    }

    public void EnterClimbTransitionTrigger(ClimbTransitionTrigger trigger)
{
    // 已经在 Trigger 内时，不重复计数
    if (trigger != null && ActiveClimbTransitionTrigger == trigger)
    {
        return;
    }

    climbTransitionTriggerCount++;

    if (trigger != null)
    {
        ActiveClimbTransitionTrigger = trigger;
    }

    if (trigger != null && trigger.DebugLogs)
    {
        Debug.Log($"[PlayerCC] EnterClimbTransitionTrigger count={climbTransitionTriggerCount}, active={trigger.name}", this);
    }
}

    public void ExitClimbTransitionTrigger()
    {
        ExitClimbTransitionTrigger(null);
    }

    public void ExitClimbTransitionTrigger(ClimbTransitionTrigger trigger)
    {
        climbTransitionTriggerCount = Mathf.Max(0, climbTransitionTriggerCount - 1);
        if (trigger == null || ActiveClimbTransitionTrigger == trigger)
        {
            ActiveClimbTransitionTrigger = climbTransitionTriggerCount > 0 ? ActiveClimbTransitionTrigger : null;
        }

        if (trigger != null && trigger.DebugLogs)
        {
            Debug.Log($"[PlayerCC] ExitClimbTransitionTrigger count={climbTransitionTriggerCount}, active={(ActiveClimbTransitionTrigger != null ? ActiveClimbTransitionTrigger.name : "null")}", this);
        }
    }


    public void RequestClimbExitUpAnimation()
    {
        climbExitUpRequested = true;
        BeginClimbExitUpAnimationLock();
    }

    public void RequestClimbExitDownAnimation()
    {
        climbExitDownRequested = true;
    }

    public bool ConsumeClimbExitUpAnimationRequest()
    {
        if (!climbExitUpRequested)
        {
            return false;
        }

        climbExitUpRequested = false;
        return true;
    }

    public void BeginClimbExitUpAnimationLock()
    {
        climbExitUpAnimationLock = true;
        float lockDuration = Mathf.Max(MinClimbExitUpInputLockDuration, climbExitUpInputLockDuration);
        climbExitUpAnimationLockTimer = Mathf.Max(climbExitUpAnimationLockTimer, lockDuration);
    }

    public void FinishClimbExitUpAnimationLock()
    {
        climbExitUpAnimationLock = false;
        climbExitUpAnimationLockTimer = 0f;
    }

    public void QueueClimbExitUpForcedMove(Vector2 offset, float duration)
    {
        hasQueuedClimbExitUpForcedMove = true;
        queuedClimbExitUpForcedOffset = offset;
        queuedClimbExitUpForcedMoveDuration = Mathf.Max(0.01f, duration);
    }

    public void CompleteClimbExitUpAnimation()
    {
        FinishClimbExitUpAnimationLock();

        if (hasQueuedClimbExitUpForcedMove)
        {
            hasQueuedClimbExitUpForcedMove = false;
            BeginClimbExitMove(queuedClimbExitUpForcedOffset, queuedClimbExitUpForcedMoveDuration);
            return;
        }

        RequestGravitySuppressed();
        SetClimbState(false, 0f);
    }

    public bool ConsumeClimbExitDownAnimationRequest()
    {
        if (!climbExitDownRequested)
        {
            return false;
        }

        climbExitDownRequested = false;
        return true;
    }


    public void BeginClimbExitMove(Vector2 offset, float duration)
    {
        BeginClimbExitMove(offset, duration, default, 0f);
    }

    public void BeginClimbExitMove(Vector2 offset, float duration, LayerMask groundMask, float groundSnapDistance)
    {
        if (climbExitMoveActive)
        {
            return;
        }

        Vector3 facing = GetFacing().sqrMagnitude > 0.01f ? GetFacing().normalized : Vector3.right;
        Vector3 totalDelta = new Vector3(facing.x * offset.x, offset.y, 0f);
        float safeDuration = Mathf.Max(0.01f, duration);

        climbExitMoveActive = true;
        climbExitMoveTimer = safeDuration;
        climbExitMoveVelocity = totalDelta / safeDuration;
        climbExitGroundMask = groundMask;
        climbExitGroundSnapDistance = Mathf.Max(0f, groundSnapDistance);
        SetVerticalVelocity(0f);
        SetClimbState(true, 0f);
    }


    public bool CanAutoExitUpFromActiveClimbTrigger()
    {
        return ActiveClimbTransitionTrigger != null && ActiveClimbTransitionTrigger.CanAutoExitUp(this);
    }

    // ===== 08. 姿态、隐身与重力状态刷新 =====

    private void RefreshCloakState(bool resolveIfMissing = true)
    {
        if (cloakEffect == null && resolveIfMissing)
        {
            cloakEffect = GetComponent<CloakEffectController>();
        }

        isCloaked = cloakEffect != null && cloakEffect.IsCloaked;
    }

    private void HandleGravity()
    {
        if (gravitySuppressedFrame == Time.frameCount)
        {
            verticalVelocity = 0f;
            return;
        }

        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }

        if (CurrentPosture != Posture.Climbing)
        {
            float gravityMultiplier = verticalVelocity < 0f ? fallMultiplier : 1f;
            verticalVelocity += gravity * gravityMultiplier * Time.deltaTime;
        }
        else
        {
            verticalVelocity = 0;
        }
    }

    private void RefreshPosture()
    {
        CharacterController activeController = GetCharacterController();
        if (groundSupport == null || activeController != groundSupport || isClimbing || AnimationBrain == null)
            isGrounded = activeController != null && activeController.enabled && activeController.isGrounded;

        if (isClimbing)
        {
            CurrentPosture = Posture.Climbing;
            return;
        }


        CurrentPosture = isGrounded ? Posture.Grounded : Posture.Airborne;
    }

    void LateUpdate()
    {
        AnimationBrain?.FinishFrame();
        Transform activeTransform = GetControlTransform();
        activeTransform.position = new Vector3(activeTransform.position.x, activeTransform.position.y, 0);
    }

    // ===== 09. 死亡表现控制 =====

    public void SetDeathPresentationActive(bool active)
    {
        if (deathPresentationActive == active)
        {
            return;
        }

        if (active && AnimationBrain != null)
        {
            AnimationBrain.ResetPose(GetFacing());
            SetInputEnabled(false);
        }
        deathPresentationActive = active;

        if (active)
        {
            ShowDeathSign(true);
            HidePlayerRenderersForDeath();
            DisablePlayerCollidersForDeath();
        }
        else
        {
            RestorePlayerCollidersAfterDeath();
            RestorePlayerRenderersAfterDeath();
            ShowDeathSign(false);
        }
    }

    // ===== 10. 死亡标志、渲染器与碰撞体显隐 =====

    private void ResolveDeathSign()
    {
        if (deathSign != null)
        {
            return;
        }

        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];
            if (child != null && string.Equals(child.name, deathSignName, StringComparison.OrdinalIgnoreCase))
            {
                deathSign = child;
                return;
            }
        }
    }

    private void ShowDeathSign(bool visible)
    {
        ResolveDeathSign();
        if (deathSign != null)
        {
            if (visible && audioSource != null && deathSFX != null)
            {
                audioSource.PlayOneShot(deathSFX);
            }

            deathSign.gameObject.SetActive(visible);
        }
    }

    private void HidePlayerRenderersForDeath()
    {
        rendererVisibilityBeforeDeath.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer targetRenderer = renderers[i];
            if (targetRenderer == null || IsPartOfDeathSign(targetRenderer.transform))
            {
                continue;
            }

            rendererVisibilityBeforeDeath[targetRenderer] = targetRenderer.enabled;
            targetRenderer.enabled = false;
        }
    }

    private void RestorePlayerRenderersAfterDeath()
    {
        foreach (KeyValuePair<Renderer, bool> entry in rendererVisibilityBeforeDeath)
        {
            if (entry.Key != null)
            {
                entry.Key.enabled = entry.Value;
            }
        }

        rendererVisibilityBeforeDeath.Clear();
    }

    private void DisablePlayerCollidersForDeath()
    {
        disabledCollidersForDeath.Clear();

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider targetCollider = colliders[i];
            if (targetCollider == null || !targetCollider.enabled || IsPartOfDeathSign(targetCollider.transform))
            {
                continue;
            }

            targetCollider.enabled = false;
            disabledCollidersForDeath.Add(targetCollider);
        }
    }

    private void RestorePlayerCollidersAfterDeath()
    {
        for (int i = 0; i < disabledCollidersForDeath.Count; i++)
        {
            Collider targetCollider = disabledCollidersForDeath[i];
            if (targetCollider != null)
            {
                targetCollider.enabled = true;
            }
        }

        disabledCollidersForDeath.Clear();
    }

    private bool IsPartOfDeathSign(Transform target)
    {
        ResolveDeathSign();
        return deathSign != null && target != null && target.IsChildOf(deathSign);
    }

    // ===== 11. Unity 生命周期与主循环 =====

    private void OnValidate()
    {
        if (skillController == null)
        {
            skillController = GetComponent<SkillController>();
        }

        if (skillController == null && gameObject != null)
        {
            skillController = gameObject.AddComponent<SkillController>();
        }

        MigrateLegacySkillData();
    }

    void Awake()
    {
        // 移动端：确保 MobileInputManager 单例存在
        if (MobileInputManager.IsMobilePlatform && MobileInputManager.Instance == null)
        {
            GameObject mobileObj = new GameObject("MobileInputManager");
            mobileObj.AddComponent<MobileInputManager>();
        }

        playerDeath = GetComponent<PlayerDeath>();
        if (playerDeath == null)
        {
            playerDeath = gameObject.AddComponent<PlayerDeath>();
        }
        skillController = EnsureSkillController();

        AnimationBrain = GetComponent<PK_PlayerControllerBrain>();
        bodyPresentation = GetComponent<PlayerBodyPresentation>();
        playerActions = GameInput.Player;
        cloakEffect = GetComponent<CloakEffectController>();
        ResolveDeathSign();
        if (hideDeathSignOnAwake)
        {
            ShowDeathSign(false);
        }

        isGrounded = false;
        CurrentPosture = Posture.Airborne;
        SetClimbState(false, 0f);
        InitializeStartingSkills();
    }

    void OnEnable()
    {
        if (AnimationBrain != null)
        {
            playerActions.Move.performed += AnimationBrain.OnMove;
            playerActions.Move.canceled += AnimationBrain.OnMove;
        }
        SetInputEnabled(!IsDead);
    }

    void OnDisable()
    {
        AnimationBrain?.CancelLadder();
        if (AnimationBrain != null)
        {
            playerActions.Move.performed -= AnimationBrain.OnMove;
            playerActions.Move.canceled -= AnimationBrain.OnMove;
        }
        SetInputEnabled(false);
    }

    void Update()
    {
#if UNITY_EDITOR
        obstacleProbe?.BeginProbeFrame();
#endif
        if (IsDead)
        {
            return;
        }

        if (Time.timeScale <= 0f || PausePanelController.IsPaused) return;
        TickMovementLocks(Time.deltaTime);
        RefreshPosture();
        RefreshCloakState(false);
        if (AnimationBrain != null) AnimationBrain.PrepareInput(skillController.GroundMoveSpeed());
        else HandleIntrinsicFacing();
        UpdateActiveSkills();
        UpdateClimbExitMove();
        RefreshCloakState();
        if (AnimationBrain != null) AnimationBrain.SelectActions();
        else HandleGravityMove();
    }

    // ===== 12. 每帧移动、技能更新与物理辅助 =====

    private void TickMovementLocks(float deltaTime)
    {
        if (moveXDisableTimer > 0f)
        {
            moveXDisableTimer -= deltaTime;
        }

        if (!climbExitUpAnimationLock)
        {
            return;
        }

        climbExitUpAnimationLockTimer -= deltaTime;
        if (climbExitUpAnimationLockTimer <= 0f)
        {
            FinishClimbExitUpAnimationLock();
        }
    }

    private void UpdateActiveSkills()
    {
        EnsureSkillController().UpdateSkills(gameObject, this, CurrentPosture);
    }

    internal float AdvanceGravity()
    {
        HandleGravity();
        return verticalVelocity;
    }

    private void HandleGravityMove()
    {
        HandleGravity();

        Vector3 gravityDelta = new Vector3(0, verticalVelocity, 0) * Time.deltaTime;
        CharacterController activeController = GetCharacterController();
        if (activeController == null)
        {
            return;
        }

        CollisionFlags gravityFlags = activeController.Move(gravityDelta);
        HandleMoveCollisionFlags(gravityFlags, gravityDelta);
    }

    private void UpdateClimbExitMove()
    {
        if (!climbExitMoveActive)
        {
            return;
        }

        float step = Mathf.Min(Time.deltaTime, climbExitMoveTimer);
        SetVerticalVelocity(0f);
        SetClimbState(true, 0f);
        MoveCharacter(climbExitMoveVelocity * step);

        climbExitMoveTimer -= step;
        if (climbExitMoveTimer > 0f)
        {
            return;
        }

        climbExitMoveActive = false;
        climbExitMoveTimer = 0f;
        climbExitMoveVelocity = Vector3.zero;
        SnapClimbExitMoveToGround();
        RequestGravitySuppressed();
        SetClimbState(false, 0f);
    }

    private void SnapClimbExitMoveToGround()
    {
        if (cc == null || climbExitGroundMask.value == 0 || climbExitGroundSnapDistance <= 0f)
        {
            return;
        }

        Vector3 worldCenter = transform.TransformPoint(cc.center);
        float bottomOffset = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
        float centerToBottom = bottomOffset + cc.radius;
        Vector3 rayOrigin = worldCenter + Vector3.up * 0.25f;

        if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, climbExitGroundSnapDistance, climbExitGroundMask))
        {
            return;
        }

        Vector3 snappedPosition = transform.position;
        snappedPosition.y = hit.point.y - cc.center.y + centerToBottom;

        bool wasEnabled = cc.enabled;
        cc.enabled = false;
        transform.position = new Vector3(snappedPosition.x, snappedPosition.y, 0f);
        cc.enabled = wasEnabled;
    }

    private void HandleMoveCollisionFlags(CollisionFlags flags, Vector3 attemptedMove)
    {
        if ((flags & CollisionFlags.Above) == 0)
        {
            return;
        }

        if (attemptedMove.y <= 0f && verticalVelocity <= 0f)
        {
            return;
        }

        verticalVelocity = ceilingHitFallVelocity < 0f ? ceilingHitFallVelocity : -0.5f;
    }

}

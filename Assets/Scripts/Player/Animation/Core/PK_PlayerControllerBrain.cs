using Animancer;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>单轴角色控制。输入只记录意图，Brain 选择动作并统一通过 CC 应用位移。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PK_StateMachine), typeof(PlayerCC), typeof(PlayerBodyPresentation))]
public sealed class PK_PlayerControllerBrain : MonoBehaviour
{
    [Header("引用")]
    public AnimancerComponent Animancer;
    public PK_StateMachine StateMachine;
    public CharacterController CC;
    private AnimancerComponent ownerAnimancer;
    private PlayerCC owner;
    private PlayerBodyPresentation presentation;
    private PK_ClipTransitionSO special;
    private readonly PlayerLadderMotion ladder = new PlayerLadderMotion();
    private bool suppressAirTravel;
    private float frameStartX;
    private float frameTravelX;
    private bool tickPrepared;
    public bool IsVaulting => ladder.Current == PlayerLadderMotion.Phase.TopOut || presentation != null && presentation.Vaulting;
    public bool OnLadder => ladder.Active;
    public int AimDirection => pendingTurnDirection != 0 ? pendingTurnDirection : (int)InputFacing;
    private bool CanRun => MoveSpeed > 0f;
    private bool moveBlocked;
    private bool CanAdvance => CanRun && !moveBlocked;
    internal bool HasGroundMoveInput => IsGrounded && CanAdvance && MoveInput != 0;

    [Header("地面动画配置")]
    public PK_GroundedAnimationSetSO NormalAnimations;
    public PK_GroundedAnimationSetSO FastAnimations;
    private bool fastMove;

    [Header("跳跃与落地配置")]
    public PK_JumpAnimationSetSO JumpAnimations;
    public PK_AirLandingSetSO AirAnimations;

    [Header("单轴移动")]
    [Tooltip("世界空间的水平移动轴。D 沿正向、A 沿负向；默认世界 X 轴。")]
    public Vector3 MoveAxis = Vector3.right;
    public float MoveSpeed { get; private set; }
    [Min(0f), Tooltip("从静止加速到跑速的秒数。程序驱动的移动落地继承空中水平速度，同向按住时用相同的加减速度回到跑速。0 表示立即达到目标。")]
    public float AccelerationTime = DefaultAccelerationTime;
    private const float DefaultAccelerationTime = 0.12f;
    public PK_PlayerFacing InitialFacing = PK_PlayerFacing.Right;

    [Header("空中移动")]
    [Range(0f, 1f), InspectorName("空中控制力")]
    [Tooltip("空中水平加速度相对地面的比例。0 保留离地惯性，0.5 用两倍时间加到跑速，1 与地面相同。松键滑行，反向先刹车再折返。地面瞬时加速时按 0.12 秒计算基准。")]
    public float AirControl = 0.5f;

    [Header("反向输入分类")]
    [Min(0f), Tooltip("反向按住小于该秒数便松开：定点转身；达到该秒数：转身奔跑。判定期间停止水平移动。0 表示直接判为长按。")]
    public float TurnHoldThreshold = 0.15f;
    [Min(0f), InspectorName("转身反向输入死区")]
    [Tooltip("单位为真实秒。从 Run Loop 松键或双键抵消起计，这段时间内单独输入反方向，可立即从 RunStop 转为奔跑转身。0 关闭停步改判。")]
    public float RunStopReverseWindow = 0.12f;

    [Header("空中转向")]
    [Min(0.01f), InspectorName("空中转身 180° 用时（秒）")]
    [Tooltip("反向输入立即更新瞄准朝向，模型独立旋转。落地后继续转完，飞行轨迹由移动和技能控制。")]
    public float AirTurnDuration = 0.14f;

    [Header("转身纠偏")]
    [Tooltip("按转身 SO 的补偿区间修正模型朝向，退出后的余角可在后继动作中平滑收完。")]
    public bool CorrectTurnFacing = true;

    [Header("启动播放")]
    public bool PlayIdleOnEnable = true;

    public PK_ClipTransitionSO Idle => CurrentGroundedAnimations?.Idle;

    public PK_PlayerPosture Posture { get; private set; }
    public PK_PlayerFacing Facing { get; private set; }
    public int MoveInput { get; private set; }
    public float CurrentMoveSpeed { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool HasTurnRequest => turnInputType == TurnInputType.Tap || turnInputType == TurnInputType.Hold;
    public bool IsTurning => IsAirTurning || IsAnimationTurn;
    public bool IsAirTurning => airTurnElapsed < airTurnTime;
    private bool IsAnimationTurn => StateMachine != null && StateMachine.CurrentAction != null &&
        StateMachine.CurrentAction.Transition is PK_Turn180ClipTransition;

    // 只读调试数据：落地分类在接触瞬间锁存，不受贴地速度覆盖。
    public float VerticalSpeed => owner.VerticalVelocity;
    public float FallMultiplier => owner.fallMultiplier;
    public float ActualHorizontalSpeed { get; private set; }
    public float InheritableHorizontalSpeed { get; private set; }
    public float AirHorizontalSpeed => airHorizontalSpeed;
    public float LockedAirHorizontalSpeed => AirHorizontalSpeed;
    public float LastLandingVerticalSpeed { get; private set; }
    public float LastLandingHorizontalSpeed { get; private set; }
    public bool LastLandingWasMoving { get; private set; }
    public bool LastLandingWasHeavy { get; private set; }

    private PK_PlayerFacing InputFacing => IsTurning ? turnTargetFacing : Facing;

    private bool releasedDuringMovingLanding;
    private bool heldForwardDuringLanding;
    private InputAction moveAction;

    internal bool WantsMovingLandingTurn => Posture == PK_PlayerPosture.Landing &&
        CanAdvance && LastLandingWasMoving && heldForwardDuringLanding &&
        (MoveInput == -(int)Facing || (MoveInput == 0 && BothMoveDirectionsHeld()));

    // 1DAxis 在 A、D 同时按下时返回 0。只在移动落地时区分换向重叠与真正松键。
    private bool BothMoveDirectionsHeld()
    {
        if (moveAction == null || !moveAction.enabled) return false;
        bool negative = false;
        bool positive = false;
        foreach (var control in moveAction.controls)
        {
            if (!control.IsPressed()) continue;
            int index = moveAction.GetBindingIndexForControl(control);
            if (index < 0) continue;
            var binding = moveAction.bindings[index];
            if (!binding.isPartOfComposite) continue;
            negative |= (binding.name == "negative" || binding.name == "left");
            positive |= (binding.name == "positive" || binding.name == "right");
        }
        return negative && positive;
    }
    private float airHorizontalSpeed;
    private float landingHorizontalSpeed;
    private bool horizontalBlocked;
    private float defaultStepOffset;
    private bool initializePending;
    private bool runStopRequested;
    private double moveEventTime;
    private double runStopReverseDeadline = double.NegativeInfinity;
    private Vector3 rootMotionPosition;
    private Quaternion rootMotionRotation = Quaternion.identity;
    private PK_PlayerFacing turnTargetFacing;
    private Vector3 turnTargetForward;
    private Quaternion airTurnStart;
    private float airTurnAngle;
    private float airTurnElapsed;
    private float airTurnTime;
    private float turnCorrectionAngle;
    private float turnCorrectionApplied;
    private float turnStartNormalizedTime;
    private float turnEndNormalizedTime;
    private bool turnCorrectionFinished;
    private Transform modelRoot;
    private float exitYawSmoothTime;
    private float yawVelocity;
    private bool releasedDuringTurn;
    private float moveInputStartedTime = float.NegativeInfinity;
    private float turnInputStartedTime = float.NegativeInfinity;
    private int pendingTurnDirection;
    private TurnInputType turnInputType;

    private enum TurnInputType
    {
        None,
        Pending,
        Tap,
        Hold
    }

    private Vector3 WorldMoveAxis
    {
        get
        {
            Vector3 axis = Vector3.ProjectOnPlane(MoveAxis, Vector3.up);
            return axis.sqrMagnitude > 0f ? axis.normalized : Vector3.right;
        }
    }

    private PK_GroundedAnimationSetSO CurrentGroundedAnimations => fastMove && FastAnimations != null ? FastAnimations : NormalAnimations;

    #region 初始化与每帧执行
    private void Reset()
    {
        Animancer = GetComponentInChildren<AnimancerComponent>();
        StateMachine = GetComponent<PK_StateMachine>();
        CC = GetComponent<CharacterController>();

        if (StateMachine != null) StateMachine.Brain = this;
    }

    private void Awake()
    {
        if (Animancer == null) Animancer = GetComponentInChildren<AnimancerComponent>();
        if (StateMachine == null) StateMachine = GetComponent<PK_StateMachine>();
        if (CC == null) CC = GetComponent<CharacterController>();
        owner = GetComponent<PlayerCC>();
        presentation = GetComponent<PlayerBodyPresentation>();
        ownerAnimancer = Animancer;
        StateMachine.Brain = this;
        defaultStepOffset = CC.stepOffset;
        Facing = InitialFacing;
        modelRoot = Animancer != null && Animancer.Animator != null ? Animancer.Animator.transform : transform;

    }

    private void OnEnable()
    {
        initializePending = true;
    }

    public void PrepareInput(float permittedSpeed)
    {
        if (initializePending)
        {
            initializePending = false;
            if (PlayIdleOnEnable && Idle != null && StateMachine.CurrentAction == null)
                StateMachine.SetIdleTransition(true);
        }
        MoveSpeed = permittedSpeed;
        fastMove = owner.UsesEquippedSkillLoadout ? owner.HasEquippedSkill<Skills.Skill13MDIceSlide>() : owner.HasUnlockedSkill<Skills.Skill13MDIceSlide>();
        CC = owner.GetCharacterController();
        IsGrounded = owner.isGrounded;
        frameStartX = CC.transform.position.x;
        frameTravelX = 0f;
        tickPrepared = true;
        int direction = Direction(owner.GetMoveInput().x);
        // 障碍变化不一定伴随新按键。每帧重查，但保留真实输入用于转向和瞄准。
        moveBlocked = IsGrounded && owner.IsPathBlocked(direction);
        SetMove(direction, Time.realtimeSinceStartupAsDouble);
    }

    public void ReadLadderInput(float vertical, float speed, float inputThreshold = 0.1f)
    {
        if (owner.IsDead || CC == null || !CC.enabled || presentation == null || presentation.actions == null) return;
        bool wasActive = ladder.Active;
        ladder.ReadInput(CC, ModelRoot, IsGrounded, (int)Facing, IsTurning, vertical, speed, owner.VerticalVelocity, inputThreshold);
        if (!ladder.Active) return;
        if (!wasActive)
        {
            CancelTurnSmoothing();
            ClearRootMotion();
            CC.stepOffset = 0f;
        }
        owner.SetVerticalVelocity(0f);
        owner.SetClimbState(true, ladder.ClimbInput);
    }

    public void CancelLadder()
    {
        if (!ladder.Active) { ladder.Cancel(); return; }
        ladder.Cancel();
        if (CC != null && CC.enabled) CC.stepOffset = defaultStepOffset;
        if (owner != null) owner.SetClimbState(false, 0f);
    }

    public void SelectActions()
    {
        if (ladder.Active && !IsActionReady(ladder.Action(presentation.actions, Idle))) CancelLadder();
        var nextSpecial = ladder.Active ? ladder.Action(presentation.actions, Idle) : presentation.Resolve(this, owner);
        if (nextSpecial != null)
        {
            if (special != nextSpecial) StateMachine.ForceSetTransition(nextSpecial, true);
            special = nextSpecial;
            airHorizontalSpeed = 0f;
            CurrentMoveSpeed = 0f;
            ClearTurnRequest();
            return;
        }
        if (special != null)
        {
            special = null;
            if (Posture != PK_PlayerPosture.Landing)
            {
                if (IsGrounded) StateMachine.SetIdleTransition(true);
                else EnterFallingLoop();
            }
        }
        if (!TryStopReleasedMovingLanding())
        {
            UpdateLanding();

            UpdateGroundedAction();
        }
        UpdateMoveSpeed();

    }

    public void FinishFrame()
    {
        if (!tickPrepared || owner.IsDead || Time.deltaTime <= 0f) return;
        tickPrepared = false;
        ApplyMovement();
        StateMachine.ProcessPendingEnd();
    }

    private void OnDisable()
    {
        CancelLadder();
        special = null;
        suppressAirTravel = false;
        moveAction = null;
        MoveInput = 0;
        moveInputStartedTime = float.NegativeInfinity;
        ClearTurnRequest();
        runStopRequested = false;
        CurrentMoveSpeed = 0f;

        airHorizontalSpeed = 0f;
        landingHorizontalSpeed = 0f;
        tickPrepared = false;
        ActualHorizontalSpeed = InheritableHorizontalSpeed = 0f;
        presentation?.Cancel(owner);
        if (CC != null && CC.enabled) CC.stepOffset = defaultStepOffset;
        if (StateMachine != null) StateMachine.Clear();
        ClearRootMotion();
    }
    #endregion

    #region 输入、接地与动作选择
    // PlayerCC forwards edges from its existing two-dimensional move action.
    public void OnMove(InputAction.CallbackContext context)
    {
        if (!context.performed && !context.canceled) return;
        moveAction = context.action;
        int next = context.canceled ? 0 : Direction(context.ReadValue<Vector2>().x);
        if (owner == null || owner.IsDead || Time.timeScale == 0f) return;
        SetMove(next, context.time);
    }

    private static int Direction(float x) => x < -0.1f ? -1 : x > 0.1f ? 1 : 0;

    private void SetMove(int next, double time)
    {
        // 持续按住的方向也要在离台后生效，输入系统此时可能没有新边沿。
        TryStartAirTurn(next);
        if (next == MoveInput) return;
        moveEventTime = time;

        // 保留松键边沿，避免短按在同一帧内按下又松开时丢失。
        if (turnInputType == TurnInputType.Pending && next != pendingTurnDirection)
            turnInputType = Time.unscaledTime - turnInputStartedTime < TurnHoldThreshold
                ? TurnInputType.Tap : TurnInputType.Hold;

        PK_GroundedAnimationSetSO animations = CurrentGroundedAnimations;
        // 起跑首帧也接受松键，转身判定期间的松键则属于短按转身。
        runStopRequested = next == 0 && Posture == PK_PlayerPosture.Grounded &&
            turnInputType == TurnInputType.None && animations != null && StateMachine.CurrentAction != null &&
            (StateMachine.CurrentAction == animations.RunStart || StateMachine.CurrentAction == animations.Move);
        if (next == 0)
        {
            CurrentMoveSpeed = 0f;
            if (IsAnimationTurn) releasedDuringTurn = true;
            if (Posture == PK_PlayerPosture.Landing && LastLandingWasMoving && StateMachine.IsWindowOpen(MovingLandingReleaseAS))
                releasedDuringMovingLanding = true;
        }
        MoveInput = next;
        if (Posture == PK_PlayerPosture.Landing && LastLandingWasMoving)
        {
            if (next == (int)Facing) heldForwardDuringLanding = true;
            if (WantsMovingLandingTurn) releasedDuringMovingLanding = false;
        }
        moveInputStartedTime = next == 0 ? float.NegativeInfinity : Time.unscaledTime;
        if (IsGrounded && special == null && Posture == PK_PlayerPosture.Grounded && !IsTurning && StateMachine.IsInputWindowOpen &&
            turnInputType == TurnInputType.None && next != 0 && next != (int)Facing && !WantsImmediateRunningTurn)
            StartTurnRequest();
    }

    private void UpdateGroundedAction()
    {
        if (Posture != PK_PlayerPosture.Grounded)
        {
            ClearTurnRequest();
            runStopRequested = false;
            return;
        }
        var animations = CurrentGroundedAnimations;
        var current = StateMachine.CurrentAction;
        if (IsAirTurning && MoveInput == -(int)Facing) return;
        if (WantsImmediateRunningTurn)
        {
            // 只有本次 RunLoop 松键产生的 RunStop 才有专用窗口。
            float? interruptAS = current == animations.RunStop ? 0f : (float?)null;
            StateMachine.TrySetTransition(GetRunningTurn(animations), true, interruptAS);
            return;
        }
        if (!StateMachine.IsInputWindowOpen || (IsAnimationTurn && MoveInput == 0 && !releasedDuringTurn)) return;
        bool stopFromRun = runStopRequested && current != null && current == animations?.Move;
        PK_ClipTransitionSO next = SelectGroundedAction();
        if (next != null && StateMachine.TrySetTransition(next, IsAnimationTurn && HasTurnRequest) &&
            stopFromRun && next == animations.RunStop && RunStopReverseWindow > 0f)
            runStopReverseDeadline = moveEventTime + RunStopReverseWindow;
    }

    internal bool WantsImmediateRunningTurn
    {
        get
        {
            if (!CanAdvance || Posture != PK_PlayerPosture.Grounded || MoveInput != -(int)Facing) return false;
            var current = StateMachine.CurrentAction;
            var animations = CurrentGroundedAnimations;
            return current != null && animations != null && (current == animations.Move ||
                (current == animations.RunStop && moveEventTime <= runStopReverseDeadline));
        }
    }

    private PK_ClipTransitionSO SelectGroundedAction(bool finishingRunStart = false)
    {
        PK_GroundedAnimationSetSO animations = CurrentGroundedAnimations;
        if (animations == null) return Idle;
        if (IsAirTurning && MoveInput == -(int)Facing) return animations.Idle;
        if (turnInputType == TurnInputType.None && MoveInput != 0 && MoveInput != (int)InputFacing)
            StartTurnRequest();
        if (turnInputType == TurnInputType.Pending &&
            Time.unscaledTime - turnInputStartedTime >= TurnHoldThreshold)
            turnInputType = TurnInputType.Hold;
        if (HasTurnRequest)
        {
            return CanAdvance && turnInputType == TurnInputType.Hold ? GetRunningTurn(animations) : animations.Turn180;
        }
        if (turnInputType == TurnInputType.Pending || !CanAdvance) return animations.Idle;
        if (MoveInput == 0)
        {
            PK_ClipTransitionSO runStop = animations.RunStop;
            if (runStopRequested)
            {
                runStopRequested = false;
                if (runStop != null && runStop.HasTransition && runStop.Transition.IsValid)
                    return runStop;
            }
            // 无新输入时播放完收势。
            if (runStop != null && StateMachine.CurrentAction == runStop) return runStop;
            return animations.Idle;
        }
        var current = StateMachine.CurrentAction;
        if (!finishingRunStart && IsActionReady(animations.RunStart) &&
            (current == animations.RunStart || current == animations.Idle ||
             (current != null && current == animations.RunStop) ||
             (Posture == PK_PlayerPosture.Landing && LastLandingWasHeavy)))
            return animations.RunStart;
        return animations.Move;
    }

    public void CompleteRunStart()
    {
        // End 当帧仍按当前输入选后继，避免晚到的结束事件把松键停步覆盖成跑步。
        PK_ClipTransitionSO next = SelectGroundedAction(true);
        if (next != null && StateMachine.ForceSetTransition(next, true) &&
            next == CurrentGroundedAnimations?.Move)
            StateMachine.CurrentAnimation.NormalizedTime = 0f;
    }

    private void UpdateMoveSpeed()
    {
        if (moveBlocked)
        {
            landingHorizontalSpeed = CurrentMoveSpeed = 0f;
            return;
        }
        if (Posture == PK_PlayerPosture.Landing && LastLandingWasMoving)
        {
            if (CanRun && MoveInput == (int)Facing && !StateMachine.CurrentAction.Transition.ApplyRootMotion)
                landingHorizontalSpeed = ApproachRunSpeed(landingHorizontalSpeed, MoveSpeed * MoveInput);
            CurrentMoveSpeed = Mathf.Abs(landingHorizontalSpeed);
            return;
        }
        PK_GroundedAnimationSetSO animations = CurrentGroundedAnimations;
        if (!IsGrounded || IsAnimationTurn || turnInputType != TurnInputType.None ||
            MoveInput == 0 || MoveInput != (int)Facing ||
            animations == null || StateMachine.CurrentAction == null ||
            (StateMachine.CurrentAction != animations.Move && StateMachine.CurrentAction != animations.RunStart))
        {
            CurrentMoveSpeed = 0f;
            return;
        }
        CurrentMoveSpeed = ApproachRunSpeed(CurrentMoveSpeed, MoveSpeed);
    }

    private float ApproachRunSpeed(float speed, float target)
    {
        if (AccelerationTime <= 0f) return target;
        float speedRange = MoveSpeed > 0f ? MoveSpeed : Mathf.Abs(LastLandingHorizontalSpeed);
        return Mathf.MoveTowards(speed, target, speedRange / AccelerationTime * Time.deltaTime);
    }

    private static bool IsActionReady(PK_ClipTransitionSO action)
    {
        return action != null && action.HasTransition && action.Transition.IsValid;
    }

    public bool TryTakeoff(float height, bool continuation, bool ownHorizontal)
    {
        if (JumpAnimations == null || height <= 0f || owner.gravity >= 0f || IsVaulting || owner.isClimbing) return false;
        if (!continuation && (!IsGrounded || !owner.GroundJumpReady)) return false;
        // 轻、重移动落地从第 0 帧即可接跳。停步和转身仍使用各自的窗口。
        float? jumpAS = Posture == PK_PlayerPosture.Landing && LastLandingWasMoving ? 0f : (float?)null;
        if (!continuation && !IsAnimationTurn && !StateMachine.IsWindowOpen(jumpAS)) return false;
        // 继承上一帧有效移动，松键或反向瞄准不改变已经获得的惯性。
        float takeoffSpeed = continuation ? airHorizontalSpeed : InheritableHorizontalSpeed;
        if (!continuation && moveBlocked && takeoffSpeed * MoveInput > 0f) takeoffSpeed = 0f;
        if (ownHorizontal || !CanRun || owner.HorizontalLocked || special != null) takeoffSpeed = 0f;
        bool moving = Mathf.Abs(takeoffSpeed) > 0.01f;
        var action = moving ? JumpAnimations.MovingJump : JumpAnimations.StationaryJump;
        if (!IsActionReady(action)) return false;
        if (!continuation && pendingTurnDirection != 0) AimGroundAction(AimDirection);
        bool started = continuation || IsAnimationTurn
            ? StateMachine.ForceSetTransition(action, true)
            : StateMachine.TrySetTransition(action, true, jumpAS);
        if (!started) return false;
        if (!continuation) owner.RecordGroundJump();
        special = null;
        suppressAirTravel = ownHorizontal;
        ClearTurnRequest();
        runStopRequested = false;
        CurrentMoveSpeed = 0f;
        airHorizontalSpeed = takeoffSpeed;
        owner.SetVerticalVelocity(PK_JumpMotion.TakeoffSpeed(height, owner.gravity));
        owner.SetJumpType(moving ? 1 : 0);
        IsGrounded = false;
        Posture = PK_PlayerPosture.Airborne;
        if (CC.enabled) CC.stepOffset = 0f;

        if (action.Transition is PK_AirborneClipTransition jump && jump.MatchJumpFlightTime)
        {
            AnimancerState state = StateMachine.CurrentAnimation;
            float flightTime = PK_JumpMotion.FlightTime(height, owner.gravity, FallMultiplier);
            float clipRange = state.NormalizedEndTime - state.NormalizedTime;
            if (flightTime > 0f && clipRange > 0f)
                state.Speed = state.Length * clipRange / flightTime;
        }
        return true;
    }

    private void BeginPassiveFall(float actualHorizontalSpeed)
    {
        airHorizontalSpeed = actualHorizontalSpeed;
        CurrentMoveSpeed = 0f;
        IsGrounded = false;
        suppressAirTravel = false;
        ClearTurnRequest();
        runStopRequested = false;
        ClearRootMotion();
        CC.stepOffset = 0f;
        PK_ClipTransitionSO entry = AirAnimations != null ? AirAnimations.FallEntry : null;
        if (!IsActionReady(entry) || !StateMachine.ForceSetTransition(entry, true))
            EnterFallingLoop();
        Posture = PK_PlayerPosture.Airborne;
    }

    public void CompleteAirborneAnimation()
    {
        if (Posture == PK_PlayerPosture.Airborne) EnterFallingLoop();
    }

    private void EnterFallingLoop()
    {
        PK_ClipTransitionSO loop = AirAnimations != null ? AirAnimations.FallingLoop : null;
        if (IsActionReady(loop)) StateMachine.ForceSetTransition(loop, true);
    }

    private void BeginLanding(float incomingVerticalSpeed, float incomingHorizontalSpeed)
    {
        LastLandingVerticalSpeed = incomingVerticalSpeed;
        LastLandingHorizontalSpeed = incomingHorizontalSpeed;
        if (CC.enabled) CC.stepOffset = defaultStepOffset;
        moveBlocked = owner.IsPathBlocked(MoveInput);
        LastLandingWasMoving = CanAdvance && MoveInput != 0;
        suppressAirTravel = false;
        heldForwardDuringLanding = MoveInput == (int)Facing;
        releasedDuringMovingLanding = false;
        LastLandingWasHeavy = AirAnimations != null &&
            -incomingVerticalSpeed >= AirAnimations.HeavyLandingSpeed;
        landingHorizontalSpeed = LastLandingWasMoving ? incomingHorizontalSpeed : 0f;

        IsGrounded = true;
        CurrentMoveSpeed = Mathf.Abs(landingHorizontalSpeed);
        PK_ClipTransitionSO action = AirAnimations != null
            ? AirAnimations.SelectLanding(LastLandingWasMoving, LastLandingWasHeavy) : null;
        Posture = PK_PlayerPosture.Landing;
        if (TryGetComponent<PlayerSFX>(out var feet)) feet.Land(LastLandingWasHeavy);
        if (!IsActionReady(action) || !StateMachine.ForceSetTransition(action, true)) CompleteLanding();
    }

    private float? MovingLandingReleaseAS =>
        StateMachine.CurrentAction?.Transition is PK_MovingLandingClipTransition landing && landing.UseReleaseAS
            ? landing.ReleaseAS : (float?)null;

    // 技能先处理起跳。仍在移动落地时才处理停步，保留同帧松开又按下的边沿。
    private bool TryStopReleasedMovingLanding()
    {
        if (Posture != PK_PlayerPosture.Landing || !LastLandingWasMoving ||
            (MoveInput != 0 && !releasedDuringMovingLanding) || WantsMovingLandingTurn) return false;
        if (!StateMachine.TrySetTransition(CurrentGroundedAnimations?.RunStop, true, MovingLandingReleaseAS)) return false;
        releasedDuringMovingLanding = false;
        landingHorizontalSpeed = 0f;
        CurrentMoveSpeed = 0f;
        return true;
    }

    private void UpdateLanding()
    {
        if (Posture != PK_PlayerPosture.Landing) return;
        if (WantsMovingLandingTurn)
        {
            TryTurnFromMovingLanding();
            return;
        }
        // 移动落地的同向续跑由 OnEnd 衔接，只有新的输入打断才检查 AS。
        if (LastLandingWasMoving) return;
        if (!StateMachine.IsInputWindowOpen) return;
        if (MoveInput == 0) landingHorizontalSpeed = 0f;

        if (MoveInput == 0) return;
        FinishLanding(true);
    }

    public void CompleteLanding()
    {
        // End 回调也可能在下一次 Update 前执行，沿用同一优先级。
        if (TryStopReleasedMovingLanding()) return;
        if (WantsMovingLandingTurn && TryTurnFromMovingLanding()) return;
        FinishLanding(false);
    }

    private bool TryTurnFromMovingLanding()
    {
        if (IsAirTurning) return false;
        var landing = StateMachine.CurrentAction?.Transition as PK_MovingLandingClipTransition;
        float? marker = landing != null && landing.UseTurnAS ? landing.TurnAS : (float?)null;
        if (!StateMachine.TrySetTransition(GetRunningTurn(CurrentGroundedAnimations), true, marker)) return false;
        landingHorizontalSpeed = 0f;
        return true;
    }

    private static PK_ClipTransitionSO GetRunningTurn(PK_GroundedAnimationSetSO animations)
    {
        var turnRun = animations?.TurnRun;
        return IsActionReady(turnRun) && turnRun.Transition is PK_Turn180ClipTransition
            ? turnRun : animations?.Turn180;
    }

    private void FinishLanding(bool fromInput)
    {
        if (Posture != PK_PlayerPosture.Landing) return;
        PK_ClipTransitionSO followUp = MoveInput == 0 && StateMachine.CurrentAction != null
            ? StateMachine.CurrentAction.DefaultNextAction : null;
        bool hasFollowUp = CanAdvance && IsActionReady(followUp);
        PK_ClipTransitionSO next = hasFollowUp ? followUp : SelectGroundedAction();
        if (fromInput)
        {
            if (!StateMachine.TrySetTransition(next, true)) return;
        }
        else
        {
            Posture = PK_PlayerPosture.Grounded;
            if (next != null) StateMachine.ForceSetTransition(next, true);
        }
        CurrentMoveSpeed = !IsAnimationTurn && !hasFollowUp && MoveInput == (int)Facing
            ? Mathf.Max(0f, landingHorizontalSpeed * (int)Facing) : 0f;
        landingHorizontalSpeed = 0f;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // 只清除阻挡轴向运动的墙面分量；可行走坡面不当作撞墙。
        if (Posture != PK_PlayerPosture.Airborne ||
            PlayerObstacleProbe.Walkable(hit.normal, PlayerObstacleProbe.WalkableY(CC))) return;
        if (Vector3.Dot(hit.normal, WorldMoveAxis * airHorizontalSpeed) < -0.001f)
            horizontalBlocked = true;
    }
    #endregion

    #region 模式与转身
    private void StartTurnRequest()
    {
        pendingTurnDirection = MoveInput;
        turnInputStartedTime = moveInputStartedTime;
        turnInputType = TurnInputType.Pending;
    }

    private void ClearTurnRequest()
    {
        pendingTurnDirection = 0;
        turnInputStartedTime = float.NegativeInfinity;
        turnInputType = TurnInputType.None;
    }

    // A release can arrive during the short/long press decision. Commit its ground turn
    // before the skill takes the body, so the same authored exit smoothing finishes in flight.
    public void AimGroundAction(int direction)
    {
        if (!IsGrounded || IsAirTurning || owner.isClimbing || IsVaulting || direction == 0 ||
            direction == (int)InputFacing) return;
        var turn = CurrentGroundedAnimations?.Turn180;
        if (!IsActionReady(turn)) return;
        pendingTurnDirection = direction;
        StateMachine.ForceSetTransition(turn, true);
    }

    private void SetTurnTarget(PK_PlayerFacing target)
    {
        CancelTurnSmoothing();
        turnTargetFacing = target;
        turnTargetForward = WorldMoveAxis * (int)target;
        ClearTurnRequest();
    }

    private void TryStartAirTurn(int direction)
    {
        if (direction == 0 || direction == (int)Facing || IsGrounded || IsAnimationTurn) return;
        // 冲刺和飞行也可能使用地面姿态的片段。出生时先等 CC 完成首次接地检测。
        if (Posture != PK_PlayerPosture.Airborne && special == null) return;
        if (owner.HorizontalLocked || owner.isClimbing || IsVaulting || PausePanelController.IsPaused) return;

        SetTurnTarget((PK_PlayerFacing)direction);
        // 逻辑朝向立即提交，让技能瞄准和落地选片使用同一个方向。
        Facing = turnTargetFacing;
        airTurnStart = ModelRoot.rotation;
        airTurnAngle = Vector3.SignedAngle(ModelRoot.forward, turnTargetForward, Vector3.up);
        // 正反向恰好相差半圈时与跑步转身同向。中途改向则从当前角度走最短弧。
        if (Mathf.Abs(airTurnAngle) > 179.99f) airTurnAngle = 180f;
        airTurnTime = Mathf.Max(0.01f, AirTurnDuration) * Mathf.Abs(airTurnAngle) / 180f;
    }

    private void AdvanceAirTurn(float deltaTime)
    {
        airTurnElapsed += deltaTime;
        if (!IsAirTurning)
        {
            ModelRoot.rotation = Quaternion.LookRotation(turnTargetForward, Vector3.up);
            CancelTurnSmoothing();
            return;
        }
        float yaw = Mathf.SmoothStep(0f, airTurnAngle, airTurnElapsed / airTurnTime);
        ModelRoot.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * airTurnStart;
    }

    public void BeginTurn()
    {
        releasedDuringTurn = false;
        CurrentMoveSpeed = 0f;
        SetTurnTarget(pendingTurnDirection != 0 ? (PK_PlayerFacing)pendingTurnDirection :
            (Facing == PK_PlayerFacing.Right ? PK_PlayerFacing.Left : PK_PlayerFacing.Right));
        var transition = (PK_Turn180ClipTransition)StateMachine.CurrentAction.Transition;
        float targetAngle = Vector3.SignedAngle(ModelRoot.forward, turnTargetForward, Vector3.up);
        // 正好 180 度有两个等价方向，沿动画自身的旋转方向补足，不反向拉扯。
        if (transition.RootMotionTurnAngle < 0f && targetAngle > 0f) targetAngle -= 360f;
        else if (transition.RootMotionTurnAngle >= 0f && targetAngle < 0f) targetAngle += 360f;
        turnCorrectionAngle = targetAngle - transition.RootMotionTurnAngle;
        turnCorrectionApplied = 0f;
        turnCorrectionFinished = false;
        float playStart = StateMachine.CurrentAnimation.NormalizedTime;
        float playEnd = StateMachine.CurrentAnimation.NormalizedEndTime;
        float minTime = Mathf.Min(playStart, playEnd);
        float maxTime = Mathf.Max(playStart, playEnd);
        float correctionStart = Mathf.Clamp(transition.CorrectionStartTime, minTime, maxTime);
        float correctionEnd = Mathf.Clamp(transition.CorrectionEndTime, minTime, maxTime);
        if (correctionEnd <= correctionStart)
        {
            // 空区间或倒置区间不做补偿，也不回退到整段动画补角。
            turnStartNormalizedTime = playStart;
            turnEndNormalizedTime = playStart;
        }
        else
        {
            turnStartNormalizedTime = playEnd >= playStart ? correctionStart : correctionEnd;
            turnEndNormalizedTime = playEnd >= playStart ? correctionEnd : correctionStart;
        }
    }

    private void ApplyTurnCorrection()
    {
        if (turnCorrectionFinished) return;
        float duration = turnEndNormalizedTime - turnStartNormalizedTime;
        if (Mathf.Approximately(duration, 0f)) return;
        float time = StateMachine.CurrentAnimation.NormalizedTime;
        // 将整个缺角重新分配到 SO 区间：Start = 0%，End = 100%，不是截取整段动画的补偿曲线。
        float progress = Mathf.Clamp01((time - turnStartNormalizedTime) / duration);
        if (progress <= 0f) return;
        turnCorrectionFinished = progress >= 1f;
        // 即使开关关闭也记录窗口结束，防止之后开启时在收尾阶段补做旋转。
        if (!CorrectTurnFacing) return;
        // 跨过 End 的这一帧直接取完整缺角，收齐余量；完成后不再参与旋转。
        float correction = turnCorrectionFinished ? turnCorrectionAngle :
            turnCorrectionAngle * Mathf.SmoothStep(0f, 1f, progress);
        // 只应用本帧新增的补偿，不能每帧重复叠加整个已补角度。
        float delta = correction - turnCorrectionApplied;
        turnCorrectionApplied = correction;
        if (delta == 0f) return;
        ModelRoot.rotation = Quaternion.AngleAxis(delta, Vector3.up) * ModelRoot.rotation;
    }

    // 编辑模式的预览也能在 Awake 之前驱动状态机。
    private Transform ModelRoot => owner != null && owner.GetControlTransform() != transform ? owner.GetControlTransform() : modelRoot != null ? modelRoot :
        (Animancer != null && Animancer.Animator != null ? Animancer.Animator.transform : transform);

    internal void ExitTurn(PK_Turn180ClipTransition turn, bool ended)
    {
        Facing = turnTargetFacing;
        if (!CorrectTurnFacing) return;
        exitYawSmoothTime = Mathf.Max(0f, turn.ExitYawSmoothTime);
        if (exitYawSmoothTime == 0f && !ended)
            ModelRoot.rotation = Quaternion.LookRotation(turnTargetForward, Vector3.up);
    }

    internal void CancelTurnSmoothing()
    {
        airTurnElapsed = airTurnTime = 0f;
        exitYawSmoothTime = 0f;
        yawVelocity = 0f;
    }

    private void SmoothExitYaw(float deltaTime)
    {
        // 剩余角度相对目标计算，避免 0/360 边界跳变。沿用切出前最后一帧的角速度。
        float remaining = Vector3.SignedAngle(ModelRoot.forward, turnTargetForward, Vector3.up);
        float step = Mathf.SmoothDampAngle(0f, remaining, ref yawVelocity, exitYawSmoothTime, Mathf.Infinity, deltaTime);
        if (Mathf.Abs(remaining - step) < 0.03f)
        {
            ModelRoot.rotation = Quaternion.LookRotation(turnTargetForward, Vector3.up);
            CancelTurnSmoothing();
            return;
        }
        ModelRoot.rotation = Quaternion.AngleAxis(step, Vector3.up) * ModelRoot.rotation;
    }

    public void CompleteTurn()
    {
        // 先提交逻辑朝向，后继选择和同帧位移都使用新方向。
        Facing = turnTargetFacing;
        CurrentMoveSpeed = 0f;
        // OnEnd 在最后一帧根运动应用后执行。最新输入可要求站立、移动或再次转身。
        PK_ClipTransitionSO next = SelectGroundedAction();
        if (next != null) StateMachine.ForceSetTransition(next, true);
    }

    public void EnterPosture(PK_PlayerPosture posture)
    {
        runStopReverseDeadline = double.NegativeInfinity;
        Posture = posture;
    }
    #endregion

    #region 统一位移与根运动
    public void ReceiveRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
    {
        var action = StateMachine.CurrentAction?.Transition;
        if (action == null) return;
        if (action.ApplyRootMotion) rootMotionPosition += deltaPosition;
        if (action.ApplyRootMotion || (action is PK_Turn180ClipTransition turn && turn.ExitYawSmoothTime > 0f))
            rootMotionRotation *= deltaRotation;
    }

    internal void RecordHorizontalTravel(float requestedX, float resolvedX)
    {
        // CC 会沿接触面滑动或把胶囊推出重叠区域。只继承本次指令方向内真正走完的距离。
        // 以当前 Move 的请求为准，允许转身、冲刺和空中惯性与当前按键方向不同。
        if (requestedX * resolvedX <= 0f) return;
        frameTravelX += Mathf.Abs(resolvedX) < Mathf.Abs(requestedX) ? resolvedX : requestedX;
    }

    private void MoveOnLadder(float dt)
    {
        var state = StateMachine.CurrentAnimation;
        if (state == null) { CancelLadder(); ClearRootMotion(); return; }
        Facing = (PK_PlayerFacing)ladder.Advance(CC, ModelRoot, state.NormalizedTime, dt, (int)Facing, Animancer.Animator);
        ClearRootMotion();
        if (owner.IsDead || CC == null || !CC.enabled) return;
        ActualHorizontalSpeed = (CC.transform.position.x - frameStartX) / dt;
        InheritableHorizontalSpeed = airHorizontalSpeed = landingHorizontalSpeed = 0f;
        owner.SetVerticalVelocity(0f);
        if (!ladder.Active)
        {
            CC.stepOffset = defaultStepOffset;
            if (ladder.Landed)
            {
                // 最后一次 Move 已确认支撑。跳过贴地和后续对位，当帧取消旧动作与待处理结束事件。
                owner.isGrounded = IsGrounded = true;
                owner.SetClimbState(false, 0f);
                special = null;
                ActualHorizontalSpeed = CurrentMoveSpeed = 0f;
                ClearTurnRequest();
                CancelTurnSmoothing();
                StateMachine.SetIdleTransition(true);
            }
            else
            {
                owner.SetClimbState(false, 0f);
                IsGrounded = (owner.MoveLocomotion(Vector3.down * 0.003f, true) & CollisionFlags.Below) != 0;
            }
        }
        else IsGrounded = false;
        owner.isGrounded = IsGrounded;
        owner.ResolveMovementDeath();
    }

    private void ApplyMovement()
    {
        if (CC == null || !CC.enabled) { ClearRootMotion(); return; }
        float dt = Time.deltaTime;
        if (ladder.Active) { MoveOnLadder(dt); return; }
        bool airborne = Posture == PK_PlayerPosture.Airborne;
        bool wasGrounded = IsGrounded;
        bool useRoot = StateMachine.CurrentAction?.Transition.ApplyRootMotion == true;
        Vector3 delta = Vector3.zero;
        if (IsVaulting && presentation.UseVaultRoot && !owner.IsClimbExitMoveActive)
            delta = new Vector3(rootMotionPosition.x, rootMotionPosition.y, 0f);
        else if (special == null && !owner.HorizontalLocked)
        {
            if (airborne && !suppressAirTravel)
            {
                float rampTime = AccelerationTime > 0f ? AccelerationTime : DefaultAccelerationTime;
                float acceleration = MoveSpeed * AirControl / rampTime;
                delta.x = PK_JumpMotion.AdvanceAirHorizontal(ref airHorizontalSpeed, MoveInput, MoveSpeed, acceleration, dt);
            }
            else if (!airborne && CanRun)
            {
                float speed = Posture == PK_PlayerPosture.Landing ? landingHorizontalSpeed : CurrentMoveSpeed * (int)Facing;
                delta.x = useRoot ? rootMotionPosition.x : speed * dt;
            }
        }
        if (IsVaulting) presentation.AlignHand(this, ref delta);
        if (IsVaulting && presentation.SuppressVaultGravity) owner.RequestGravitySuppressed();
        float incoming = owner.AdvanceGravity();
        delta.y += incoming * dt;
        horizontalBlocked = false;
        var flags = owner.MoveLocomotion(delta, wasGrounded && !airborne && special == null);
        IsGrounded = (flags & CollisionFlags.Below) != 0 && incoming <= 0f;
        owner.isGrounded = IsGrounded;
        owner.ResolveMovementDeath();
        if (owner.IsDead) { ClearRootMotion(); return; }
        ActualHorizontalSpeed = (CC.transform.position.x - frameStartX) / dt;
        InheritableHorizontalSpeed = frameTravelX / dt;
        if (horizontalBlocked || (flags & CollisionFlags.Sides) != 0 && Mathf.Abs(delta.x) > 0f)
        {
            airHorizontalSpeed = 0f;
            InheritableHorizontalSpeed = 0f;
        }
        if (useRoot && Posture == PK_PlayerPosture.Landing) landingHorizontalSpeed = InheritableHorizontalSpeed;
        // 本帧刚好走到障碍边缘时，即刻结束起跑或持续跑。空中保留原姿态及竖直速度。
        if (IsGrounded && special == null && !airborne && (flags & CollisionFlags.Sides) != 0 &&
            delta.x * MoveInput > 0f && owner.IsPathBlocked(MoveInput))
        {
            moveBlocked = true;
            landingHorizontalSpeed = CurrentMoveSpeed = 0f;
            var animations = CurrentGroundedAnimations;
            if (animations != null && (StateMachine.CurrentAction == animations.Move ||
                StateMachine.CurrentAction == animations.RunStart))
                StateMachine.SetIdleTransition(true);
        }
        ApplyModelYaw(dt);
        ladder.ReleaseSupport(Animancer != null ? Animancer.Animator : null, CC, IsGrounded && special == null, dt);
        if (special == null)
        {
            if (IsGrounded && airborne) BeginLanding(incoming, airHorizontalSpeed);
            else if (!IsGrounded && !airborne) BeginPassiveFall(InheritableHorizontalSpeed);
        }
        else if (!wasGrounded && IsGrounded && !owner.isClimbing && !IsVaulting)
        {
            BeginLanding(incoming, InheritableHorizontalSpeed);
        }
        ClearRootMotion();
    }

    private void ApplyModelYaw(float deltaTime)
    {
        // 与动画切换和落地分离，沿用同一目标，任意一帧只允许一条路径写入偏航。
        if (IsAirTurning)
        {
            AdvanceAirTurn(deltaTime);
            return;
        }
        if (!CorrectTurnFacing) CancelTurnSmoothing();
        if (exitYawSmoothTime > 0f)
        {
            SmoothExitYaw(deltaTime);
            return;
        }
        if (IsAnimationTurn && Posture == PK_PlayerPosture.Grounded)
        {
            Vector3 before = ModelRoot.forward;
            float yaw = Vector3.SignedAngle(Vector3.forward,
                rootMotionRotation * Vector3.forward, Vector3.up);
            ModelRoot.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * ModelRoot.rotation;
            ApplyTurnCorrection();
            yawVelocity = Vector3.SignedAngle(before, ModelRoot.forward, Vector3.up) / deltaTime;
        }
    }

    public void ChangeControlBody(CharacterController proxy, Vector3 direction)
    {
        ResetPose(direction);
        Animancer = ownerAnimancer;
        if (proxy == null) return;
        var animator = proxy.GetComponentInChildren<Animator>(true);
        if (animator == null) return;
        var output = animator.GetComponent<AnimancerComponent>();
        if (output == null) output = animator.gameObject.AddComponent<AnimancerComponent>();
        animator.runtimeAnimatorController = null;
        output.Animator = animator;
        var relay = animator.GetComponent<PK_RootMotionRelay>();
        if (relay == null) relay = animator.gameObject.AddComponent<PK_RootMotionRelay>();
        relay.Brain = this;
        var events = animator.GetComponent<ProxyAnimationEvents>();
        if (events == null) events = animator.gameObject.AddComponent<ProxyAnimationEvents>();
        events.Bind(owner, presentation);
        Animancer = output;
    }

    public void ResetPose(Vector3 direction)
    {
        CancelLadder();
        if (StateMachine == null) return;
        presentation?.Cancel(owner);
        StateMachine.Clear();
        ClearTurnRequest();
        CancelTurnSmoothing();
        special = null;
        MoveInput = 0;
        moveBlocked = false;
        airHorizontalSpeed = landingHorizontalSpeed = CurrentMoveSpeed = 0f;
        frameTravelX = ActualHorizontalSpeed = InheritableHorizontalSpeed = 0f;
        suppressAirTravel = tickPrepared = false;
        Facing = direction.x < 0f ? PK_PlayerFacing.Left : PK_PlayerFacing.Right;
        ModelRoot.rotation = Quaternion.LookRotation(WorldMoveAxis * (int)Facing, Vector3.up);
        Posture = PK_PlayerPosture.Grounded;
        initializePending = true;
        ClearRootMotion();
    }

    public void ClearRootMotion()
    {
        rootMotionPosition = Vector3.zero;
        rootMotionRotation = Quaternion.identity;
    }
    #endregion
}

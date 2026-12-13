using UnityEngine;
using UnityEngine.SceneManagement;

// 每个 Brain 独有。技能仅提交输入，唯一的胶囊位移发生在动画求值后的 FinishFrame。
internal sealed class PlayerLadderMotion
{
    internal enum Phase { None, BottomIn, TopIn, AirGrab, Climb, TopOut, BottomOut }
    internal Phase Current { get; private set; }
    internal bool Active => Current != Phase.None;
    private LadderController ladder;
    private Vector3 start;
    private Quaternion initialYaw;
    private float input, speed, elapsed, blockedTime;
    private int waitForRelease;
    private float bottomY;
    private int blockedDirection;
    private float soleHeight, releaseTime;

    internal static Vector3 Foot(CharacterController body)
    {
        Bounds b = body.bounds;
        return new Vector3(b.center.x, b.min.y - body.skinWidth, 0f);
    }

    internal void ReadInput(CharacterController body, Transform model, bool grounded, int facing,
        bool turning, float vertical, float climbSpeed, float verticalSpeed)
    {
        if (vertical * blockedDirection <= 0f) blockedDirection = 0;
        input = blockedDirection == 0 ? vertical : 0f;
        speed = climbSpeed;
        if (input * waitForRelease <= 0f) waitForRelease = 0;
        if (Active || input == 0f || waitForRelease != 0 || turning || !body.enabled) return;
        Vector3 foot = Foot(body);
        float best = float.PositiveInfinity;
        Phase entry = Phase.None;
        foreach (var item in LadderController.Active)
        {
            if (!item || !item.Ready || !body.gameObject.scene.GetPhysicsScene().Equals(item.gameObject.scene.GetPhysicsScene())) continue;
            float dx;
            float baseY = item.BottomRung.position.y;
            Phase next;
            if (input < 0f)
            {
                // 只接受已经面朝悬崖的地面角色。逻辑和实际身体朝向必须同时满足。
                if (!grounded || facing != -item.Inward || model.forward.x * -item.Inward < 0.94f ||
                    Mathf.Abs(foot.y - item.Stand.y) > item.TopEntryRange ||
                    (foot.x - item.TopRung.position.x) * item.Inward < -0.04f) continue;
                dx = Mathf.Abs(foot.x - item.Stand.x);
                next = Phase.TopIn;
            }
            else
            {
                if (!item.Inside(foot)) continue;
                if (grounded)
                {
                    if (Mathf.Abs(foot.y - baseY) > item.BottomEntryRange &&
                        !TryWaterSurface(body, foot, item.BottomEntryRange, out baseY)) continue;
                    if (baseY + item.FirstStep >= item.HighY) continue;
                    next = Phase.BottomIn;
                }
                else
                {
                    if (verticalSpeed > 0f || foot.y < item.LowY + 0.4f || foot.y > item.HighY) continue;
                    next = Phase.AirGrab;
                }
                dx = Mathf.Abs(foot.x - item.Rail(foot.y).x);
            }
            if (dx > item.MaxAlignDistance || dx >= best) continue;
            best = dx;
            ladder = item;
            bottomY = baseY;
            entry = next;
        }
        if (entry == Phase.None) return;
        initialYaw = model.rotation;
        releaseTime = 0f;
        soleHeight = ladder.SoleHeight;
        Begin(entry, foot);
    }

    // 两架梯子经过水面。只把当前实体能站立的水面当作临时梯底，尊重隐身的碰撞忽略。
    private static bool TryWaterSurface(CharacterController body, Vector3 foot, float distance, out float y)
    {
        y = 0f;
        if (!body.gameObject.scene.GetPhysicsScene().Raycast(foot + Vector3.up * 0.08f, Vector3.down,
            out var hit, distance + 0.08f, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (!hit.collider.CompareTag("Water") || hit.normal.y < 0.7f ||
            Physics.GetIgnoreLayerCollision(body.gameObject.layer, hit.collider.gameObject.layer) ||
            Physics.GetIgnoreCollision(body, hit.collider)) return false;
        y = hit.point.y;
        return true;
    }

    private void Begin(Phase next, Vector3 from)
    {
        Current = next;
        start = from;
        elapsed = blockedTime = 0f;
    }

    internal PK_ClipTransitionSO Action(PlayerAbilityAnimationSet set)
    {
        switch (Current)
        {
            case Phase.BottomIn: return set.EnterBottom;
            case Phase.TopIn: return set.EnterTop;
            case Phase.BottomOut: return set.ExitBottom;
            case Phase.TopOut: return set.ExitTop;
            case Phase.Climb: return input > 0 ? set.ClimbUp : input < 0 ? set.ClimbDown : set.ClimbIdle;
            default: return set.ClimbIdle;
        }
    }

    internal void Cancel()
    {
        ladder = null;
        Current = Phase.None;
        waitForRelease = 0;
        blockedDirection = 0;
        releaseTime = 0f;
    }

    private void End(int direction)
    {
        Cancel();
        waitForRelease = direction;
    }

    // Vault 最后是低姿态，混到直立时膝盖会继续折叠。混合阶段仍约束支撑脚，
    // 跟随实际脚下地面，绝不把胶囊锁在梯顶或影响跳跃。
    internal void ReleaseSupport(Animator animator, CharacterController body, bool grounded, float dt)
    {
        if (releaseTime <= 0f) return;
        if (!grounded || !animator || !animator.isHuman) { releaseTime = 0f; return; }
        float sole = Mathf.Min(Sole(animator, true), Sole(animator, false));
        float correction = Foot(body).y - sole;
        animator.GetBoneTransform(HumanBodyBones.Hips).position +=
            Vector3.up * (correction * LadderController.Ease(releaseTime, 0f, 0.07f));
        releaseTime -= dt;
    }

    // 返回当前身体的逻辑朝向。T2 的原转身已提取为根旋转，只在这里按采样节奏转一次。
    internal int Advance(CharacterController body, Transform model, float normalized, float dt, int facing, Animator animator = null)
    {
        if (!ladder || !ladder.Ready || !body.enabled) { Cancel(); return facing; }
        float t = Mathf.Clamp01(Current == Phase.BottomOut ? 1f - normalized : normalized);
        elapsed += dt;
        Vector3 foot = Foot(body);
        int inward = ladder.Inward;
        if (Current == Phase.Climb && input < 0f)
        {
            bottomY = ladder.BottomRung.position.y;
            if (TryWaterSurface(body, foot, ladder.FirstStep + speed * dt, out float surface))
                bottomY = Mathf.Max(bottomY, surface);
        }
        float low = Mathf.Min(ladder.HighY, bottomY + ladder.FirstStep);
        Vector3 target;
        float yaw = 1f;
        bool done = t >= 0.999f;
        switch (Current)
        {
            case Phase.TopIn:
                yaw = LadderController.Ease(t, 0f, 0.36f);
                target = ladder.TopPath(t, true, start);
                done = t >= 0.80f;
                break;
            case Phase.BottomIn:
                yaw = LadderController.Ease(t, 0f, 0.48f);
                target = Vector3.Lerp(start, ladder.Rail(low), LadderController.Ease(t, 0f, 0.72f));
                target.y = Mathf.Lerp(start.y, low, LadderController.Ease(t, 0.52f, 0.98f));
                break;
            case Phase.AirGrab:
                yaw = LadderController.Ease(elapsed, 0f, 0.16f);
                target = Vector3.Lerp(start, ladder.Rail(start.y), yaw);
                done = yaw >= 1f;
                break;
            case Phase.TopOut:
                target = ladder.TopPath(t, false, start);
                break;
            case Phase.BottomOut:
                target = Vector3.Lerp(start, ladder.Rail(bottomY), LadderController.Ease(t, 0f, 0.50f));
                break;
            default:
                float y = Mathf.Clamp(foot.y + input * speed * dt, low, ladder.HighY);
                target = ladder.Rail(y);
                done = false;
                break;
        }

        Quaternion goal = Quaternion.LookRotation(Vector3.right * inward);
        model.rotation = Quaternion.Slerp(initialYaw, goal, yaw);
        if (yaw >= 0.5f) facing = inward;

        // 分轴越过平台棱边。即使低帧率跨过转折帧，也先抬升再前进，反向先退出边缘再下探。
        Vector3 move = target - foot;
        CollisionFlags verticalContact = CollisionFlags.None;
        if (move.y > 0f) verticalContact = body.Move(Vector3.up * move.y);
        if (body.enabled && move.x != 0f) body.Move(Vector3.right * move.x);
        if (body.enabled && move.y < 0f) verticalContact = body.Move(Vector3.up * move.y);
        if (!body.enabled || !Active) return facing;
        foot = Foot(body);
        if (Current == Phase.Climb && input > 0f && (verticalContact & CollisionFlags.Above) != 0)
            blockedDirection = 1;
        if ((foot - target).sqrMagnitude > 0.07f * 0.07f)
        {
            blockedTime += dt;
            if (blockedTime < 0.12f) return facing;
            // 实体挡住轨迹时不穿墙。仍在梯面上时让玩家反向离开。
            if (Current == Phase.TopOut && Mathf.Abs(foot.x - ladder.Rail(foot.y).x) < 0.1f)
            {
                blockedDirection = 1;
                Begin(Phase.Climb, foot);
            }
            else End(input > 0 ? 1 : -1);
            return facing;
        }
        blockedTime = 0f;
        if (animator && animator.isHuman)
            AlignBody(animator, foot, t);
        if (Current == Phase.Climb)
        {
            if (input > 0f && blockedDirection == 0 && foot.y >= ladder.HighY - 0.003f) Begin(Phase.TopOut, foot);
            else if (input < 0f && foot.y <= low + 0.003f) Begin(Phase.BottomOut, foot);
        }
        else if (done)
        {
            if (Current == Phase.TopOut || Current == Phase.BottomOut)
            {
                End(Current == Phase.TopOut ? 1 : -1);
                releaseTime = 0.151f;
            }
            else Begin(Phase.Climb, foot);
        }
        return facing;
    }

    // T2 的根 Y 在踏出边缘前已下降。胶囊不能沉入平台，这一段由骨盆补足，
    // 离开支撑面后按原片的高度进度与胶囊收拢，不对手脚做 IK。
    private static readonly AnimationCurve Descent = new AnimationCurve(
        new Keyframe(0f, 0f, 2.2f, 2.2f), new Keyframe(0.16f, 0.28f, 1f, 1f),
        new Keyframe(0.31f, 0.38f, 0.5f, 0.5f), new Keyframe(0.46f, 0.58f, 1.6f, 1.6f),
        new Keyframe(0.61f, 0.87f, 2f, 2f), new Keyframe(0.73f, 1f));

    private void AlignBody(Animator animator, Vector3 foot, float t)
    {
        if (Current != Phase.TopIn && Current != Phase.TopOut) return;
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (!hips) return;
        float sole = Mathf.Min(Sole(animator, true), Sole(animator, false));
        float plant = ladder.Stand.y - sole;
        float correction;
        if (Current == Phase.TopIn)
        {
            float descent = Mathf.Lerp(ladder.Stand.y, ladder.HighY, Descent.Evaluate(t)) - foot.y
                            + ladder.DescentOffset.y * ladder.DescentWeight(t);
            float release = LadderController.Ease(t, 0.15f, 0.24f);
            correction = Mathf.Lerp(plant, descent, release) * LadderController.Ease(t, 0f, 0.035f);
        }
        else
        {
            correction = plant * LadderController.Ease(t, 0.78f, 0.88f);
        }
        hips.position += Vector3.up * correction;
    }

    private float Sole(Animator animator, bool left)
    {
        Transform toe = animator.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
        Transform ankle = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
        float heel = ankle.position.y - (left ? animator.leftFeetBottomHeight : animator.rightFeetBottomHeight);
        return toe ? Mathf.Min(heel, toe.position.y - soleHeight) : heel;
    }
}

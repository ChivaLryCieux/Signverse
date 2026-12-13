using UnityEngine;
using UnityEngine.SceneManagement;

// 每个 Brain 独有。技能仅提交输入，唯一的胶囊位移发生在动画求值后的 FinishFrame。
internal sealed class PlayerLadderMotion
{
    internal enum Phase { None, TopTurn, TopIn, AirGrab, Climb, TopOut }
    internal Phase Current { get; private set; }
    internal bool Active => Current != Phase.None;
    internal float ClimbInput => Current != Phase.Climb ? 0f : steppingOff && input <= 0f ? -1f : input;
    private LadderController ladder;
    private Vector3 start;
    private Quaternion initialYaw;
    private float input, speed, elapsed, blockedTime;
    private int waitForRelease;
    private float bottomY;
    private bool steppingOff;
    internal bool Landed { get; private set; }
    private int blockedDirection;
    private float soleHeight, releaseTime;
    private bool attaching, leftPlant;

    internal static Vector3 Foot(CharacterController body)
    {
        Bounds b = body.bounds;
        return new Vector3(b.center.x, b.min.y - body.skinWidth, 0f);
    }

    internal void ReadInput(CharacterController body, Transform model, bool grounded, int facing,
        bool turning, float vertical, float climbSpeed, float verticalSpeed, float inputThreshold = 0.1f)
    {
        // 起爬和停止使用不同阈值。方向明确的 W/S 当帧响应，不给松键或反向加延时。
        float magnitude = Mathf.Abs(vertical);
        float startThreshold = Mathf.Min(1f, inputThreshold * 1.5f);
        if (magnitude <= inputThreshold || (vertical * input <= 0f && magnitude < startThreshold))
            vertical = 0f;

        // 触地后必须先松开纵轴，持续按住或直接反向都不能把人拉回梯面。
        if (Landed)
        {
            if (vertical != 0f) return;
            Landed = false;
        }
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
            float baseY = item.BottomY;
            Phase next;
            if (input < 0f)
            {
                if (!grounded) continue;
                // 胶囊中心能越过平台边缘。仅朝悬空侧按脚底与入口的重叠判定，
                // 仍从真实脚位开始翻身，不能把人吸回站点。
                var contact = foot;
                float standX = item.Stand.x;
                if ((foot.x - standX) * item.Inward < 0f)
                    contact.x = Mathf.MoveTowards(foot.x, standX, body.bounds.extents.x);
                if (!item.InsideEntry(contact, true)) continue;
                dx = Mathf.Abs(foot.x - standX);
                next = facing == -item.Inward && model.forward.x * -item.Inward >= 0.94f
                    ? Phase.TopIn : Phase.TopTurn;
            }
            else
            {
                if (grounded)
                {
                    if (!item.Segments && !item.Inside(foot)) continue;
                    if (!item.InsideEntry(foot, false) &&
                        (!item.Inside(foot) || !TryWaterSurface(body, foot, item.Settings.BottomEntryRange, out baseY))) continue;
                    if (baseY + item.Settings.FirstStep >= item.HighY) continue;
                    next = Phase.Climb;
                }
                else
                {
                    if (!item.Inside(foot) || verticalSpeed > 0f ||
                        foot.y < item.LowY + 0.4f || foot.y > item.HighY) continue;
                    next = Phase.AirGrab;
                }
                dx = Mathf.Abs(foot.x - item.Rail(foot.y).x);
            }
            // 顶部已用入口盒限制脚底接触点，不能再次用胶囊中心裁掉边缘。
            if (input > 0f && dx > item.Settings.MaxAlignDistance) continue;
            // 新旧入口重合时优先实体分段梯，避免同一位置按 S 时随机切换梯面。
            if (entry != Phase.None)
            {
                bool sameKind = (item.Segments != null) == (ladder.Segments != null);
                if (sameKind ? dx >= best : !item.Segments) continue;
            }
            best = dx;
            ladder = item;
            bottomY = baseY;
            entry = next;
        }
        if (entry == Phase.None) return;
        initialYaw = model.rotation;
        releaseTime = 0f;
        soleHeight = ladder.Settings.SoleHeight;
        attaching = entry == Phase.Climb;
        leftPlant = ladder.Settings.PlantFoot == LadderSettings.FootSide.Left;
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

    internal PK_ClipTransitionSO Action(PlayerAbilityAnimationSet set, PK_ClipTransitionSO idle)
    {
        switch (Current)
        {
            case Phase.TopTurn: return idle;
            case Phase.TopIn: return set.EnterTop;
            case Phase.TopOut: return set.ExitTop;
            case Phase.Climb: return ClimbInput > 0 ? set.ClimbUp : ClimbInput < 0 ? set.ClimbDown : set.ClimbIdle;
            default: return set.ClimbIdle;
        }
    }

    internal void Cancel()
    {
        input = 0f;
        attaching = steppingOff = Landed = false;
        ladder = null;
        Current = Phase.None;
        waitForRelease = 0;
        blockedDirection = 0;
        releaseTime = 0f;
    }

    private void Land()
    {
        Cancel();
        Landed = true;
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
        Vector3 foot = Foot(body);
        float correction = foot.y - sole;
        float releaseX = foot.x - PlantPoint(animator).x;
        animator.GetBoneTransform(HumanBodyBones.Hips).position +=
            Vector3.up * (correction * LadderController.Ease(releaseTime, 0f, 0.07f)) +
            Vector3.right * (releaseX * LadderController.Ease(releaseTime, 0f, 0.151f));
        releaseTime -= dt;
    }

    // 返回当前身体的逻辑朝向。T2 的原转身已提取为根旋转，只在这里按采样节奏转一次。
    internal int Advance(CharacterController body, Transform model, float normalized, float dt, int facing, Animator animator = null)
    {
        if (!ladder || !ladder.Ready || !body.enabled) { Cancel(); return facing; }
        float t = Mathf.Clamp01(normalized);
        elapsed += dt;
        Vector3 foot = Foot(body);
        int inward = ladder.Inward;
        // 最后一阶只标记退出区间，不再作为落脚目标。停在实体上的下爬优先退出。
        float low = Mathf.Min(ladder.HighY, bottomY + ladder.Settings.FirstStep);
        if (Current == Phase.Climb)
        {
            if (input < 0f) attaching = false;
            if (input > 0f) steppingOff = false;
            if (!attaching && input <= 0f && body.isGrounded)
            {
                Land();
                return facing;
            }
            if (input < 0f && foot.y - speed * dt <= low) steppingOff = true;
        }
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
            case Phase.TopTurn:
                yaw = LadderController.Ease(elapsed, 0f, ladder.Settings.TurnTime);
                target = start;
                done = yaw >= 1f;
                break;
            case Phase.AirGrab:
                yaw = LadderController.Ease(elapsed, 0f, 0.16f);
                target = Vector3.Lerp(start, ladder.Rail(start.y), yaw);
                done = yaw >= 1f;
                break;
            case Phase.TopOut:
                target = ladder.TopPath(t, false, start);
                break;
            default:
                float y = Mathf.Min(foot.y + input * speed * dt, ladder.HighY);
                target = steppingOff ? foot + Vector3.down * (speed * dt) : ladder.Rail(y);
                if (attaching)
                {
                    // 直接播放爬升循环，短暂对齐位置和朝向，松键也能停在第一步。
                    yaw = LadderController.Ease(elapsed, 0f, ladder.Settings.AttachTime);
                    target = Vector3.Lerp(start, ladder.Rail(low), yaw);
                    attaching = yaw < 1f;
                }
                done = false;
                break;
        }

        int direction = Current == Phase.TopTurn ? -inward : inward;
        Quaternion goal = Quaternion.LookRotation(Vector3.right * direction);
        model.rotation = Quaternion.Slerp(initialYaw, goal, yaw);
        if (yaw >= 0.5f) facing = direction;

        // 分轴越过平台棱边。即使低帧率跨过转折帧，也先抬升再前进，反向先退出边缘再下探。
        Vector3 move = target - foot;
        CollisionFlags verticalContact = CollisionFlags.None;
        // 普通下降先试竖直位移，触地后本帧不再写 X。T2 必须先离开顶部支撑面。
        bool descending = move.y < 0f && Current == Phase.Climb && !attaching;
        if (move.y > 0f || descending) verticalContact = body.Move(Vector3.up * move.y);
        if (!body.enabled || !Active) return facing;
        if (descending && (verticalContact & CollisionFlags.Below) != 0)
        {
            Land();
            return facing;
        }
        CollisionFlags horizontalContact = CollisionFlags.None;
        if (move.x != 0f) horizontalContact = body.Move(Vector3.right * move.x);
        if (!body.enabled || !Active) return facing;
        if (move.y < 0f && !descending) verticalContact = body.Move(Vector3.up * move.y);
        if (!body.enabled || !Active) return facing;
        bool leavingTop = Current == Phase.TopIn && t > ladder.Settings.ClearEdgeAt && move.y < 0f;
        if ((descending || leavingTop || Current == Phase.AirGrab) &&
            ((horizontalContact | verticalContact) & CollisionFlags.Below) != 0)
        {
            Land();
            return facing;
        }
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
        // 梯子悬空且下方没有平台时交回普通坠落，不能沿空气无限下爬。
        if (steppingOff && foot.y < ladder.BottomRung.position.y - ladder.Settings.BottomReach)
        {
            End(-1);
            return facing;
        }
        if (animator && animator.isHuman)
            AlignBody(animator, foot, t);
        if (Current == Phase.Climb)
        {
            if (attaching) return facing;
            if (input > 0f && blockedDirection == 0 && foot.y >= ladder.HighY - 0.003f) Begin(Phase.TopOut, foot);
        }
        else if (done)
        {
            if (Current == Phase.TopTurn)
            {
                initialYaw = goal;
                Begin(Phase.TopIn, foot);
            }
            else if (Current == Phase.TopOut)
            {
                End(1);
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
        if (Current != Phase.TopIn && Current != Phase.TopOut && Current != Phase.Climb && Current != Phase.AirGrab) return;
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (!hips) return;
        int side = ladder.Inward;
        if (Current == Phase.Climb || Current == Phase.AirGrab)
        {
            // 上爬、下爬和待机使用同一个身体基准。只消除姿势在世界 X 的前后偏移。
            // 胶囊的 X 已包含 BodyOffset，底部和空中抓梯时随转身逐渐接管。
            float weight = Current == Phase.AirGrab ? LadderController.Ease(elapsed, 0f, 0.16f) :
                attaching ? LadderController.Ease(elapsed, 0f, ladder.Settings.AttachTime) : 1f;
            float hipX = foot.x + side * ladder.Settings.HipOffset;
            hips.position += Vector3.right * ((hipX - hips.position.x) * weight);
            return;
        }

        float correction;
        if (Current == Phase.TopIn)
        {
            // 从起手就让身体走胶囊的越缘路径，避免 T2 本地偏移和位移曲线叠加。
            float hipTarget = foot.x + side * Mathf.Lerp(-ladder.Settings.HipOffset, ladder.Settings.HipOffset,
                LadderController.Ease(t, 0f, ladder.Settings.ClearEdgeAt));
            hips.position += Vector3.right * (hipTarget - hips.position.x);
            float plant = ladder.Stand.y - Mathf.Min(Sole(animator, true), Sole(animator, false));
            float descent = Mathf.Lerp(ladder.Stand.y, ladder.HighY, Descent.Evaluate(t)) - foot.y
                            + ladder.DownOffset.y * ladder.DescentWeight(t);
            float release = LadderController.Ease(t, 0.15f, 0.24f);
            correction = Mathf.Lerp(plant, descent, release) * LadderController.Ease(t, 0f, 0.035f);
        }
        else
        {
            HoldLedge(animator, hips, foot, t);
            // 选定同一只支撑脚。胶囊先避障，骨架根再补本帧真实脚底误差。
            // 踩实后保持世界踩点，不能因另一只脚更低而切换目标。
            float w = LadderController.Ease(t, ladder.Settings.MatchStart, ladder.Settings.MatchEnd);
            // 胶囊必须先越过棱角，身体却要在抬升后半段前探，让另一只脚先踩住平台边。
            float lift = ladder.LiftWeight(t);
            float reach = LadderController.Ease(lift, 0.4f, 0.97f);
            if (reach <= 0f && w <= 0f) return;
            float rimX = ladder.TopRung.position.x + side * Mathf.Min(0.25f, Mathf.Abs(ladder.Stand.x - ladder.TopRung.position.x) * 0.5f);
            float approachX = Mathf.Lerp(start.x, rimX, reach);
            float rootX = Mathf.Lerp(approachX, ladder.Stand.x - (PlantPoint(animator).x - foot.x), w);
            hips.position += Vector3.right * (rootX - foot.x);
            // 摆动脚尚在抬起时不要用全部高度差把整个人压进平台。
            float errorY = ladder.Stand.y - Sole(animator, leftPlant);
            float remaining = 1f - Mathf.InverseLerp(ladder.Settings.MatchStart, ladder.Settings.MatchEnd, t);
            correction = (errorY < 0f ? Mathf.Min(0f, errorY + remaining * ladder.Settings.HangDepth) : errorY) * w;
            float rear = Mathf.Clamp(ladder.Stand.y - Sole(animator, !leftPlant), -0.08f, 0.17f);
            correction += rear * LadderController.Ease(lift, 0.75f, 1f) * (1f - LadderController.Ease(w, 0.5f, 1f));
        }
        hips.position += Vector3.up * correction;
    }

    // 胶囊保持在挂点时只补偿骨架根。用两腕中点抵消片段中的上下漂移，
    // 保留两手相对动作，不把手部误差再次累加到胶囊，也不改手臂骨骼旋转。
    private void HoldLedge(Animator animator, Transform hips, Vector3 foot, float t)
    {
        float lift = ladder.LiftWeight(t);
        float weight = LadderController.Ease(elapsed, 0f, 0.18f) * (1f - lift);
        if (weight <= 0f) return;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (!left || !right) return;
        float handsY = (left.position.y + right.position.y) * 0.5f;
        float x = foot.x + ladder.Inward * ladder.Settings.HipOffset - hips.position.x;
        float y = ladder.Stand.y - handsY + (foot.y - start.y);
        hips.position += new Vector3(x, y, 0f) * weight;
    }

    private Vector3 PlantPoint(Animator animator)
    {
        Transform toe = animator.GetBoneTransform(leftPlant ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
        return toe ? toe.position : animator.GetBoneTransform(leftPlant ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
    }

    private float Sole(Animator animator, bool left)
    {
        Transform toe = animator.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
        Transform ankle = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
        float heel = ankle.position.y - (left ? animator.leftFeetBottomHeight : animator.rightFeetBottomHeight);
        return toe ? Mathf.Min(heel, toe.position.y - soleHeight) : heel;
    }
}

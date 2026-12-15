using Animancer;
using UnityEngine;

/// <summary>角色动作的唯一切换入口；只执行通用规则，不判断具体环境动作。</summary>
[DisallowMultipleComponent]
public sealed class PK_StateMachine : MonoBehaviour
{
    [Header("引用")]
    public PK_PlayerControllerBrain Brain;

    public PK_ClipTransitionSO CurrentAction { get; private set; }
    public AnimancerState CurrentAnimation { get; private set; }

    private float afterStateCycleOffset;

    public bool IsInputWindowOpen => IsWindowOpen(null);

    internal bool IsWindowOpen(float? interruptAS)
    {
        if (CurrentAction == null || ended) return true;
        if (!interruptAS.HasValue && CurrentAction.UseAfterState)
            interruptAS = CurrentAction.AfterStateNormalizedTime;
        if (!interruptAS.HasValue && CurrentAction.Transition.Posture != PK_PlayerPosture.Landing) return true;
        if (CurrentAnimation == null) return false;
        float marker = interruptAS.HasValue ? afterStateCycleOffset + interruptAS.Value : CurrentAnimation.NormalizedEndTime;
        return CurrentAnimation.EffectiveSpeed < 0f
            ? CurrentAnimation.NormalizedTime <= marker
            : CurrentAnimation.NormalizedTime >= marker;
    }

    private int actionVersion;
    private bool changing;
    private bool ended;
    private bool endPending;

    #region 切换入口
    /// <summary>输入或玩法触发器请求动作时使用此入口，统一检查当前动作的 AS。</summary>
    public bool TrySetTransition(PK_ClipTransitionSO next, bool restart = false, float? interruptAS = null)
    {
        if (changing || !IsUsable(next)) return false;
        if (next == CurrentAction && !restart) return true;
        if (!IsWindowOpen(interruptAS)) return false;
        if (CurrentAction != null && CurrentAction.BlockedNextActions != null &&
            CurrentAction.BlockedNextActions.Contains(next)) return false;
        if (!next.Transition.CanEnter(Brain)) return false;
        return ChangeTransition(next, restart);
    }

    /// <summary>跳过 AS、禁止列表和 CanEnter，仍验证引用并完整执行退出、进入。</summary>
    public bool ForceSetTransition(PK_ClipTransitionSO next, bool restart = false)
    {
        if (changing || !IsUsable(next)) return false;
        if (next == CurrentAction && !restart) return true;
        return ChangeTransition(next, restart);
    }

    /// <summary>默认尊重退出条件；初始化和明确恢复操作可以传入 force。</summary>
    public bool SetIdleTransition(bool force = false)
    {
        return Brain != null && (force
            ? ForceSetTransition(Brain.Idle)
            : TrySetTransition(Brain.Idle));
    }

    private bool IsUsable(PK_ClipTransitionSO action)
    {
        if (!isActiveAndEnabled || Brain == null || !Brain.isActiveAndEnabled ||
            Brain.StateMachine != this || Brain.Animancer == null ||
            !Brain.Animancer.isActiveAndEnabled || Brain.Animancer.Animator == null ||
            action == null || !action.HasTransition)
            return false;

        return action.Transition.IsValid;
    }
    #endregion

    #region 生命周期
    private bool ChangeTransition(PK_ClipTransitionSO next, bool restart)
    {
        changing = true;
        try
        {
            actionVersion++;
            if (CurrentAction != null && CurrentAction.Transition is PK_Turn180ClipTransition turn)
                Brain.ExitTurn(turn, ended);
            Brain.ClearRootMotion();
            if (CurrentAction != null)
                CurrentAction.Transition.OnExit(Brain);

            CurrentAction = next;
            CurrentAnimation = null;
            ended = false;
            endPending = false;
            Brain.EnterPosture(next.Transition.Posture);

            if (next.Transition.IsValid)
            {
                AnimancerState state = Brain.Animancer.Play(next);
                // 循环动作交给 Animancer 保留尚在混合的相位，避免返回 Idle 时重置仍有权重的姿态。
                // 显式 restart、非循环动作、指定 Start Time 仍按配置重新开始。
                if (restart || !next.Transition.IsLooping ||
                    !float.IsNaN(next.Transition.NormalizedStartTime))
                    state.Time = float.IsNaN(next.Transition.NormalizedStartTime)
                        ? (state.Speed < 0f ? state.Length : 0f)
                        : next.Transition.NormalizedStartTime * state.Length;
                CurrentAnimation = state;
                // 循环可从已有相位进入。标记固定在进入时的周期，跨圈后保持开放。
                afterStateCycleOffset = !state.IsLooping ? 0f : state.Speed < 0f
                    ? Mathf.Ceil(state.NormalizedTime) - 1f : Mathf.Floor(state.NormalizedTime);

                // 播放后复制事件序列，不能把角色回调写进共享 SO 的事件对象。
                state.Events = new AnimancerEvent.Sequence(state.Events);
                int version = actionVersion;
                BindSounds(state, next, version);
                if (next.Transition.IsLooping)
                    state.Events.OnEnd = null;
                else
                    state.Events.OnEnd = () => HandleEnd(version);
            }
            else
            {
                Brain.Animancer.Stop();
            }

            next.Transition.OnEnter(Brain);
            return true;
        }
        finally
        {
            changing = false;
        }
    }

    private void BindSounds(AnimancerState state, PK_ClipTransitionSO action, int version)
    {
        if (action.soundEvents == null || action.soundEvents.Length == 0) return;
        var actor = Brain.GetComponent<PlayerCC>();
        var feet = Brain.GetComponent<PlayerSFX>();
        foreach (var marker in action.soundEvents)
        {
            if (marker == null || (marker.sound && marker.sound.loop) || marker.time < 0 || marker.time > 1 || (state.IsLooping && marker.time >= 1)) continue;
            state.Events.Add(marker.time, () =>
            {
                if (!this || !isActiveAndEnabled || !Brain || !Brain.isActiveAndEnabled ||
                    version != actionVersion || state != CurrentAnimation || ended || !actor || actor.IsDead) return;
                if ((marker.IsSurfaceEvent || marker.grounded) && !Brain.IsGrounded) return;
                if (marker.kind == PK_ClipTransitionSO.AudioEvent.Kind.Ladder && !Brain.OnLadder && !Brain.IsVaulting) return;
                if (marker.IsSurfaceEvent && !marker.sound)
                {
                    if (!feet) return;
                    if (marker.kind == PK_ClipTransitionSO.AudioEvent.Kind.SurfaceStop) feet.StopFriction(marker.gain);
                    else feet.Step(marker.gain);
                    return;
                }
                SVAudio.Play(marker.sound, actor.transform, marker.gain);
            });
        }
    }

    private void HandleEnd(int version)
    {
        if (version != actionVersion || ended || changing || CurrentAction == null ||
            CurrentAnimation == null || CurrentAction.Transition.IsLooping)
            return;

        ended = true;
        endPending = true;
        CurrentAnimation.Events.OnEnd = null;
    }

/// <summary>由 Brain 在 LateUpdate 应用完最后一帧位移后调用，避免丢失最后一帧根旋转。</summary>
    public void ProcessPendingEnd()
    {
        if (!endPending || changing || CurrentAction == null) return;
        endPending = false;
        int version = actionVersion;
        PK_ClipTransitionSO finished = CurrentAction;
        finished.Transition.OnEnd(Brain);
        // 自定义 OnEnd 已切换时，不能再用旧动作的默认衔接覆盖新动作。
        if (version != actionVersion) return;
        if (finished.DefaultNextAction != null)
        {
            if (!ForceSetTransition(finished.DefaultNextAction, true))
                Debug.LogWarning("PK 动作结束后的目标 SO 无效，未执行自动衔接：" + finished.name, finished);
        }
        else if (finished.Transition.ReturnToIdleOnEnd)
        {
            SetIdleTransition();
        }
    }

    public void Clear()
    {
        if (changing) return;
        changing = true;
        try
        {
            actionVersion++;
            endPending = false;
            ended = false;
            if (CurrentAction != null && Brain != null)
                CurrentAction.Transition.OnExit(Brain);
            CurrentAction = null;
            CurrentAnimation = null;
            if (Brain != null)
            {
                Brain.CancelTurnSmoothing();
                Brain.ClearRootMotion();
                Brain.EnterPosture(PK_PlayerPosture.Grounded);
                if (Brain.Animancer != null && Brain.Animancer.IsPlayableInitialized)
                    Brain.Animancer.Stop();
            }
        }
        finally
        {
            changing = false;
        }
    }

    private void OnDisable()
    {
        Clear();
    }
    #endregion
}

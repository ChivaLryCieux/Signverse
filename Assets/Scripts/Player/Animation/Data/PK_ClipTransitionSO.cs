using Animancer;
using System.Collections.Generic;
using UnityEngine;

/// <summary>动作资产容器。单 Clip 和 Mixer 共用同一个 SO，动画和规则在 Transition 中配置。</summary>
[CreateAssetMenu(fileName = "PK_Action", menuName = "PK Animation/Clip Action")]
public class PK_ClipTransitionSO : AnimancerTransitionAsset<PK_IActionTransition>
{
    [InspectorName("启用 AS"), Tooltip("共用 AS 控制普通输入打断，专用 AS 优先。轻重移动落地在地面跳跃 CD 就绪后可立即接跳，持续同向按键时在 End Time 续跑。")]
    public bool UseAfterState;
    [InspectorName("AS"), PK_SharedASTime, Tooltip("播放到 AS 时开放普通动作打断。以完整 Clip 为基准，可按归一化时间、秒或帧编辑。循环动作首次达到标记后持续开放。")]
    public float AfterStateNormalizedTime = 0.5f;

    [Header("普通切换限制")]
    [InspectorName("禁止切换到的动作 SO")]
    [Tooltip("此动作播放期间，TrySetTransition 不允许进入列表中的动作。留空不限制；Force 和默认结束衔接不受此列表限制。")]
    public List<PK_ClipTransitionSO> BlockedNextActions = new List<PK_ClipTransitionSO>();

    [Header("结束后衔接")]
    [Tooltip("非循环动画结束后自动切换到此动作。留空则不自动衔接；配置后跳过 AS 和进入条件，但仍执行退出/进入。")]
    public PK_ClipTransitionSO DefaultNextAction;

    // 同一个片段可以出现在不同动作资产中，各自拥有独立的播放状态。
    public override object Key => this;

    private void OnEnable()
    {
        if (!HasTransition)
            Transition = new PK_ClipTransition();
    }
}

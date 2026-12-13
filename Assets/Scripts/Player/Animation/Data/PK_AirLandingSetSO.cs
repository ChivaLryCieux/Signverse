using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/Animation/Air and Landing Set")]
public sealed class PK_AirLandingSetSO : ScriptableObject
{
    [Tooltip("走出平台、地面消失时的入场动作；没有向上冲量。")]
    public PK_ClipTransitionSO FallEntry;
    public PK_ClipTransitionSO FallingLoop;

    [Header("落地矩阵（触地输入 × 向下速度）")]
    [Min(0f), Tooltip("向下速度达到此值视为重落地。入地速度随跳高、重力与下落倍率变化；以实际接触速度分类。")]
    public float HeavyLandingSpeed = 12f;
    public PK_ClipTransitionSO StationaryLight;
    public PK_ClipTransitionSO StationaryHeavy;
    public PK_ClipTransitionSO MovingLight;
    public PK_ClipTransitionSO MovingHeavy;

    public PK_ClipTransitionSO SelectLanding(bool hasMoveInput, bool heavy)
    {
        if (hasMoveInput) return heavy ? MovingHeavy : MovingLight;
        return heavy ? StationaryHeavy : StationaryLight;
    }
}

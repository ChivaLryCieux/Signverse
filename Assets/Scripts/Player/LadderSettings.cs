using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/Ladder Settings", fileName = "LadderDefaults")]
public sealed class LadderSettings : ScriptableObject
{
    [Header("梯面与站位 · 世界米")]
    [Min(0.01f), InspectorName("身体距梯面"), Tooltip("梯面到胶囊中心的水平距离。上爬、下爬和梯上待机共用，数值越大身体越远。")]
    public float BodyOffset = 0.40f;
    [InspectorName("顶部脚底 Y 偏移")] public float TopFootOffset;
    [Min(0f), InspectorName("前掌到鞋底")] public float SoleHeight = 0.068f;
    [Min(0.2f), InspectorName("上翻起点距顶面")] public float HangDepth = 2.05f;
    [Tooltip("骨盆相对贴梯基准的统一微调。正值靠近梯面，负值远离。只调身体距离时优先改 BodyOffset。")]
    [Range(-0.2f, 0.2f), InspectorName("攀爬骨盆微调 (米)")] public float HipOffset = -0.055f;
    [Min(0f), InspectorName("第一步高度")] public float FirstStep = 0.23f;

    [Min(0f), InspectorName("梯底地面校准与下探上限 (米)")]
    [Tooltip("分段梯在底端上下此范围内找实体地面，入口和第一步跟随地面。低于锚点超过此距离仍没有地面，松梯进入坠落。")]
    public float BottomReach = 0.65f;

    [Header("上翻 · 支撑脚匹配")]
    [Range(0f, 0.9f), InspectorName("扒沿结束 · NorTime")]
    [Tooltip("在这之前胶囊保持挂梯高度。之后才上提身体，并在脚底匹配区间横跨平台。")]
    public float LiftStart = 0.46f;
    [Tooltip("从开始靠近到脚底踩实的归一化时间。踩实后保持支撑到转出。")]
    [Range(0f, 0.98f), InspectorName("开始匹配 · NorTime")] public float MatchStart = 0.66f;
    [Range(0.02f, 1f), InspectorName("踩实 · NorTime")] public float MatchEnd = 0.78f;
    [InspectorName("支撑脚")] public FootSide PlantFoot = FootSide.Left;
    public enum FootSide { Left, Right }

    [Header("进出梯子")]
    [Min(0.01f), InspectorName("底部贴梯时间 (秒)")] public float AttachTime = 0.15f;
    [Min(0.01f), InspectorName("顶部自动转身 (秒)")] public float TurnTime = 0.20f;
    [InspectorName("下梯轨迹偏移 (向外 / 向上)")] public Vector2 DescentOffset;
    [Range(0.12f, 0.45f), InspectorName("下梯越过边缘 · NorTime")] public float ClearEdgeAt = 0.25f;
    [Range(0f, 0.5f), InspectorName("顶面自动校准范围 (米)")]
    [Tooltip("分段梯未指定顶端地面时，在站点上下寻找实体平台。0 关闭。独立 Y 微调在校准后叠加。")]
    public float SurfaceTolerance = 0.30f;

    [Header("入口 · 脚踝中心判定")]
    [Min(0.01f), InspectorName("入口水平半宽")] public float MaxAlignDistance = 0.65f;
    [Min(0.01f), InspectorName("底部高度容差")] public float BottomEntryRange = 0.35f;
    [Min(0.01f), InspectorName("顶部高度容差")] public float TopEntryRange = 0.30f;
    [Min(0.01f), InspectorName("入口深度")] public float EntryDepth = 1.5f;

    private void OnValidate()
    {
        MatchStart = Mathf.Clamp(MatchStart, 0f, 0.98f);
        MatchEnd = Mathf.Clamp(MatchEnd, MatchStart + 0.02f, 1f);
        LiftStart = Mathf.Clamp(LiftStart, 0f, MatchStart);
    }
}

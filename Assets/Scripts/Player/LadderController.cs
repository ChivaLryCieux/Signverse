using System.Collections.Generic;
using UnityEngine;

// 入口使用 BoxCollider 的真实范围，身体路线只使用场景锚点。所有距离按世界米计算。
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class LadderController : MonoBehaviour
{
    [Header("梯面与地面锚点 · 世界 XY")]
    [Tooltip("梯面与下方地面的交点。")] public Transform BottomRung;
    [Tooltip("梯面上端，X 决定身体与梯子的距离。")] public Transform TopRung;
    [Tooltip("角色翻越后脚底站点。放在平台内侧，X 同时决定哪一侧是悬崖。")] public Transform TopStandPoint;
    [Header("身体对位 · 米")]
    [Min(0.01f), InspectorName("身体距梯面")] public float BodyOffset = 0.38f;
    [InspectorName("顶部脚底 Y 偏移"), Tooltip("上翻目标与下梯起点共用。正值向上，胶囊不会穿透地面。")]
    public float TopFootOffset;
    [Min(0f), InspectorName("前掌骨到鞋底 (m)"), Tooltip("正式角色鞋底厚度。换模型后按脚趾骨中心到鞋底的世界距离调整。")]
    public float SoleHeight = 0.068f;
    [Min(0.2f), InspectorName("翻越起点距顶面")] public float HangDepth = 2.05f;
    [Min(0f), InspectorName("第一步抬脚高度")] public float FirstStep = 0.23f;
    [Header("T2 反向轨迹微调")]
    [InspectorName("下梯偏移 (向外 / 向上)"), Tooltip("仅修正转身离开平台时的中间轨迹，首尾仍对齐同一对锚点。")]
    public Vector2 DescentOffset;
    [Range(0.12f, 0.45f), InspectorName("下梯越过边缘的动作进度")] public float ClearEdgeAt = 0.25f;
    [Header("入口容差 · 米")]
    [Min(0f)] public float MaxAlignDistance = 0.65f;
    [Min(0f)] public float BottomEntryRange = 0.35f;
    [Min(0f)] public float TopEntryRange = 0.30f;

    internal static readonly List<LadderController> Active = new List<LadderController>();
    private BoxCollider volume;
    private void OnEnable() { volume = GetComponent<BoxCollider>(); if (!Active.Contains(this)) Active.Add(this); }
    private void OnDisable() => Active.Remove(this);
    internal bool Ready => isActiveAndEnabled && volume && volume.enabled && volume.isTrigger &&
        BottomRung && TopRung && TopStandPoint && Mathf.Abs(TopStandPoint.position.x - TopRung.position.x) > 0.01f &&
        TopRung.position.y > BottomRung.position.y && HighY > LowY;

    public int Inward => TopStandPoint.position.x > TopRung.position.x ? 1 : -1;
    public Vector3 Stand => new Vector3(TopStandPoint.position.x, TopStandPoint.position.y + TopFootOffset, 0f);
    public float LowY => BottomRung.position.y + FirstStep;
    public float HighY => Stand.y - HangDepth;
    public Vector3 Rail(float footY)
    {
        Vector3 a = BottomRung.position, b = TopRung.position;
        float x = Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.y, b.y, footY));
        return new Vector3(x - Inward * BodyOffset, footY, 0f);
    }

    internal float DescentWeight(float t) => Ease(t, 0.035f, ClearEdgeAt) * (1f - Ease(t, ClearEdgeAt, 0.75f));

    // 以脚踝中心为准，不能仅凭胶囊边缘相交或射线碰到梯子开始 B1。
    internal bool Inside(Vector3 foot)
    {
        Vector3 local = volume.transform.InverseTransformPoint(foot + Vector3.up * 0.12f) - volume.center;
        Vector3 half = volume.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    // 上下共用同一条绕开平台边缘的路径。速度按两个动作的支撑帧分别重映射。
    internal Vector3 TopPath(float t, bool down, Vector3 start)
    {
        Vector3 stand = Stand, rail = Rail(HighY);
        float edge = down ? ClearEdgeAt : 0.78f;
        if (down)
        {
            float leave = Ease(t, 0.035f, edge);
            Vector3 p = Vector3.Lerp(start, stand, Ease(t, 0f, 0.10f));
            p.x = Mathf.Lerp(p.x, rail.x, leave);
            p.y = Mathf.Lerp(p.y, rail.y, Ease(t, edge, 0.75f));
            float weight = DescentWeight(t);
            p.x -= Inward * DescentOffset.x * weight;
            p.y += (0.045f + DescentOffset.y) * weight;
            return p;
        }

        float up = Ease(t, 0f, edge);
        float cross = Ease(t, edge, 0.95f);
        return new Vector3(Mathf.Lerp(start.x, stand.x, cross),
            Mathf.Lerp(start.y, stand.y + 0.045f, up) - 0.045f * Ease(t, 0.93f, 0.99f), 0f);
    }

    internal static float Ease(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a,b,t));

    private void OnDrawGizmosSelected()
    {
        if (!BottomRung || !TopRung || !TopStandPoint) return;
        var old = Gizmos.color;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(Rail(LowY), Rail(HighY));
        Gizmos.DrawWireSphere(Rail(LowY), 0.08f);
        Gizmos.DrawWireSphere(Rail(HighY), 0.08f);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(Stand - Vector3.right * MaxAlignDistance, Stand + Vector3.right * MaxAlignDistance);
        Gizmos.DrawWireSphere(Stand, 0.09f);
        for (int j = 0; j < 2; j++)
        {
            bool down = j != 0;
            Gizmos.color = down ? Color.yellow : Color.green;
            Vector3 start = down ? Stand : Rail(HighY), prev = start;
            for (int i = 1; i <= 40; i++)
            {
                Vector3 p = TopPath(i / 40f, down, start);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
        Gizmos.color = old;
    }
}

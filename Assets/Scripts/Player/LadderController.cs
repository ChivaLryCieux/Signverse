using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
public sealed class LadderController : MonoBehaviour
{
    [InspectorName("共享参数")] public LadderSettings Settings;
    [Header("梯面与地面 · 世界 XY")]
    public Transform BottomRung, TopRung, TopStandPoint;
    [InspectorName("顶端地面 (可选)"), Tooltip("拖入水平 Cube 或 Plane。顶面中心覆盖 TopStandPoint，X 放在平台内侧。")]
    public Transform TopSurface;
    [InspectorName("本梯顶部 Y 微调")] public float TopFootOffset;
    [InspectorName("本梯下梯微调 (向外 / 向上)")] public Vector2 DescentOffset;

    [HideInInspector] public Transform Segments;
    [HideInInspector] public int SegmentCount;
    [HideInInspector] public BoxCollider BottomTrigger, TopTrigger;

    internal static readonly List<LadderController> Active = new List<LadderController>();
    private BoxCollider volume;
    private readonly RaycastHit[] surfaceHits = new RaycastHit[12];
    private float surfaceDelta, bottomDelta;
    public const float AnkleHeight = 0.12f;
    private const float EdgeClearance = 0.045f;

    private void OnEnable()
    {
        volume = GetComponent<BoxCollider>();
        if (!Active.Contains(this)) Active.Add(this);
        SyncEntries();
    }

    private void OnDisable() => Active.Remove(this);

    // 场景编辑、SO 调整和移动参考面后，入口盒始终跟随同一套几何计算。
    private void Update()
    {
        if (Segments) SyncEntries();
    }

    private Vector3 SurfacePoint
    {
        get
        {
            if (!TopSurface) return TopStandPoint.position + Vector3.up * surfaceDelta;
            if (TopSurface.TryGetComponent<BoxCollider>(out var box))
                return TopSurface.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));
            if (TopSurface.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
            {
                var b = filter.sharedMesh.bounds;
                return TopSurface.TransformPoint(b.center + Vector3.up * b.extents.y);
            }
            return TopSurface.position;
        }
    }

    public bool Configured => Settings && BottomRung && TopRung && (TopSurface || TopStandPoint);
    public bool ValidPath => Configured && Mathf.Abs(Stand.x - TopRung.position.x) > 0.01f &&
        TopRung.position.y > BottomRung.position.y && HighY > LowY;
    internal bool Ready => isActiveAndEnabled && volume && volume.enabled && volume.isTrigger && ValidPath;
    public int Inward => Stand.x > TopRung.position.x ? 1 : -1;
    public Vector3 Stand
    {
        get
        {
            Vector3 p = SurfacePoint;
            return new Vector3(p.x, p.y + Settings.TopFootOffset + TopFootOffset, 0f);
        }
    }
    // 分段梯最下端是模型边界，入口与第一步以身体轨迹下的可站立地面为准。
    public float BottomY => BottomRung.position.y + bottomDelta;
    public float LowY => BottomY + Settings.FirstStep;
    public float HighY => Stand.y - Settings.HangDepth;
    public Vector2 DownOffset => Settings.DescentOffset + DescentOffset;
    public Vector3 Rail(float footY)
    {
        Vector3 a = BottomRung.position, b = TopRung.position;
        float x = Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.y, b.y, footY));
        return new Vector3(x - Inward * Settings.BodyOffset, footY, 0f);
    }

    public Bounds Entry(bool top)
    {
        Vector3 center = top ? Stand : Rail(BottomY);
        float width = Settings.MaxAlignDistance;
        float halfHeight = top ? Settings.TopEntryRange : Settings.BottomEntryRange;
        if (top)
        {
            // 站点太靠近边缘时裁掉悬空一侧。
            float trim = Mathf.Max(0f, width - Mathf.Abs(center.x - TopRung.position.x) - 0.04f);
            width -= trim * 0.5f;
            center.x += Inward * trim * 0.5f;
        }
        return new Bounds(center + Vector3.up * AnkleHeight,
            new Vector3(width * 2f, halfHeight * 2f, Settings.EntryDepth));
    }

    // 有手动顶面时尊重标记。水面另由角色按隐身碰撞规则判定。
    private float SurfaceDelta(Vector3 origin, float range, bool bottom)
    {
        if (range <= 0f || !gameObject.scene.IsValid()) return 0f;
        PhysicsScene scene = gameObject.scene.GetPhysicsScene();
        if (!scene.IsValid()) return 0f;
        origin.z = 0f;
        int count = scene.Raycast(origin + Vector3.up * range, Vector3.down, surfaceHits,
            range * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        // 岩石装饰可能埋在平台下面，胶囊站在从上往下先碰到的面上。
        float highest = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = surfaceHits[i];
            if (hit.normal.y < 0.707f || hit.collider is CharacterController ||
                hit.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<PlayerCC>()) continue;
            if (bottom && hit.collider.CompareTag("Water")) continue;
            float delta = hit.point.y - origin.y;
            highest = Mathf.Max(highest, delta);
        }
        return float.IsNegativeInfinity(highest) ? 0f : highest;
    }

    public void SyncEntries()
    {
        if (!Configured || !Segments) return;
        surfaceDelta = TopSurface ? 0f : SurfaceDelta(TopStandPoint.position, Settings.SurfaceTolerance, false);
        bottomDelta = SurfaceDelta(Rail(BottomRung.position.y), Settings.BottomReach, true);
        Fit(BottomTrigger, Entry(false));
        Fit(TopTrigger, Entry(true));
    }

    private static void Fit(BoxCollider box, Bounds bounds)
    {
        if (!box) return;
        Transform tr = box.transform;
        Vector3 scale = tr.lossyScale;
        if (Mathf.Abs(scale.x * scale.y * scale.z) < 0.00001f) return;
        Vector3 size = new Vector3(bounds.size.x / Mathf.Abs(scale.x),
            bounds.size.y / Mathf.Abs(scale.y), bounds.size.z / Mathf.Abs(scale.z));
        if (tr.position != bounds.center) tr.position = bounds.center;
        if (box.size != size) box.size = size;
    }

    internal bool InsideEntry(Vector3 foot, bool top)
    {
        BoxCollider trigger = top ? TopTrigger : BottomTrigger;
        if (Segments && (!trigger || !trigger.enabled || !trigger.isTrigger || !trigger.gameObject.activeInHierarchy))
            return false;
        return Entry(top).Contains(foot + Vector3.up * AnkleHeight);
    }

    // 旧关卡还要尊重手调的梯面 Box。新分段梯子的底部有独立入口盒。
    internal bool Inside(Vector3 foot)
    {
        Vector3 local = volume.transform.InverseTransformPoint(foot + Vector3.up * AnkleHeight) - volume.center;
        Vector3 half = volume.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    internal float DescentWeight(float t) => Ease(t, 0.035f, Settings.ClearEdgeAt) *
        (1f - Ease(t, Settings.ClearEdgeAt, 0.75f));

    internal Vector3 TopPath(float t, bool down, Vector3 start)
    {
        Vector3 stand = Stand, rail = Rail(HighY);
        if (down)
        {
            float edge = Settings.ClearEdgeAt;
            // 从实际脚下位置单向越缘，靠边按下不必先退回站点。
            Vector3 p = start;
            p.x = Mathf.Lerp(start.x, rail.x, Ease(t, 0f, edge));
            p.y = Mathf.Lerp(start.y, rail.y, Ease(t, edge, 0.75f));
            float weight = DescentWeight(t);
            p.x -= Inward * DownOffset.x * weight;
            p.y += (EdgeClearance + DownOffset.y) * weight;
            return p;
        }

        // 越缘先抬胶囊，再水平跨过平台。脚底匹配在动作求值后独立修正身体根。
        float begin = Settings.MatchStart, end = Settings.MatchEnd;
        float liftEnd = Mathf.Lerp(begin, end, 0.22f);
        float lift = LiftWeight(t);
        float cross = Ease(t, liftEnd, end);
        return new Vector3(Mathf.Lerp(start.x, stand.x, cross),
            Mathf.Lerp(start.y, stand.y + EdgeClearance, lift) -
            EdgeClearance * Ease(t, Mathf.Lerp(begin, end, 0.8f), end), 0f);
    }

    internal float LiftWeight(float t)
    {
        float end = Mathf.Lerp(Settings.MatchStart, Settings.MatchEnd, 0.22f);
        return Ease(t, Mathf.Min(Settings.LiftStart, end - 0.01f), end);
    }

    internal static float Ease(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a,b,t));

    private void OnDrawGizmosSelected()
    {
        if (!Configured) return;
        var old = Gizmos.color;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(Rail(LowY), Rail(HighY));
        for (int i = 0; i < 2; i++)
        {
            bool top = i == 1;
            Bounds b = Entry(top);
            Gizmos.color = top ? Color.green : new Color(1f, 0.55f, 0.08f);
            Gizmos.DrawWireCube(b.center, b.size);
            if (!top && Mathf.Abs(bottomDelta) > 0.01f)
            {
                var bottom = Rail(BottomY);
                Gizmos.DrawLine(bottom, Rail(BottomRung.position.y));
                Gizmos.DrawWireSphere(bottom, 0.06f);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(bottom, $"梯底地面 {bottomDelta:+0.00;-0.00} m");
#endif
            }
            Vector3 trigger = Rail(top ? HighY : LowY);
            Vector3 rung = trigger + Vector3.right * (Inward * Settings.BodyOffset);
            Gizmos.DrawLine(rung - Vector3.forward * 0.6f, rung + Vector3.forward * 0.6f);
            Gizmos.DrawLine(trigger, rung);
            Gizmos.DrawWireCube(rung, new Vector3(0.14f, 0.04f, 1.2f));
            Gizmos.DrawWireSphere(trigger, 0.07f);
            Gizmos.DrawSphere(rung, 0.045f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(b.max, top ? "S ↓ 顶部入口" : "W ↑ 底部入口");
            UnityEditor.Handles.Label(rung, top ? "上翻触发杆" : "下梯触发杆");
#endif
        }
        if (TopSurface)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawLine(SurfacePoint, Stand);
            Gizmos.DrawWireSphere(SurfacePoint, 0.05f);
        }
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(Stand, 0.09f);
        Gizmos.DrawLine(Stand - Vector3.right * 0.25f, Stand + Vector3.right * 0.25f);
        for (int j = 0; j < 2; j++)
        {
            bool down = j != 0;
            Vector3 start = down ? Stand : Rail(HighY), prev = start;
            for (int i = 1; i <= 60; i++)
            {
                float t = i / 60f;
                Gizmos.color = down ? Color.yellow : t >= Settings.MatchStart && t <= Settings.MatchEnd ? Color.magenta : Color.green;
                Vector3 p = TopPath(t, down, start);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
#if UNITY_EDITOR
        UnityEditor.Handles.Label(Rail(HighY) + Vector3.up * 0.18f, $"扒沿 → 抬升 {Settings.LiftStart:F2}");
        UnityEditor.Handles.Label(Stand, $"踩点 {Settings.PlantFoot}  {Settings.MatchStart:F2} → {Settings.MatchEnd:F2}");
#endif
        Gizmos.color = old;
    }
}

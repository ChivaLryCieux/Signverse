using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
#endif

/// <summary>以当前控制的胶囊为基准，检测沿世界 X 轴还可移动的距离。</summary>
[Serializable]
public sealed class PlayerObstacleProbe
{
    [InspectorName("障碍层"), Tooltip("触发器、自身、忽略碰撞的物体和可行走斜坡不阻挡。致死碰撞体由原接触逻辑处理。")]
    public LayerMask Layers = Physics.DefaultRaycastLayers;
    [Min(0f), InspectorName("前方余量 (m)"), Tooltip("在胶囊半径与 Skin Width 之外预留的距离。增大后会更早停步。")]
    public float Clearance = 0.04f;
    [Range(0f, 1f), InspectorName("头部高度比例")] public float Head = 0.9f;
    [Range(0f, 1f), InspectorName("腰部高度比例")] public float Waist = 0.5f;
    [Range(0f, 1f), InspectorName("膝部高度比例")] public float Knee = 0.25f;
    [Range(0f, 0.4f), InspectorName("地面 Offset (m)"), Tooltip("地面行走时可辅助迈过的台阶高度和下贴范围。连续坡面按移动平面内的坡度判定。0 关闭辅助贴地。")]
    public float GroundOffset = 0.18f;
    [Min(0.1f), InspectorName("下贴速度 (m/s)"), Tooltip("小落差的下贴速度。连续下坡还会根据实际前进距离跟随坡面。")]
    public float GroundFollowSpeed = 4f;
#if UNITY_EDITOR
    [InspectorName("头、腰、膝与坡脚射线")] public bool DrawRays = true;
    [InspectorName("坡面切点与补充射线")] public bool DrawTangent = true;
    [InspectorName("前方胶囊扫掠")] public bool DrawCapsule = true;
    [InspectorName("脚底球扫 · 向下找支撑")] public bool DrawGround = true;
    [InspectorName("上坡球扫 · 预抬脚"), Tooltip("只在运行时向前预测地面高度时发生。")] public bool DrawRise = true;
    [InspectorName("有效命中点")] public bool DrawHits = true;
    [InspectorName("命中法线")] public bool DrawNormals = true;
    [InspectorName("运行时改看静态预览"), Tooltip("按当前朝向和完整下贴范围预览。关闭时仅显示实际执行的检测，包括分段移动。")]
    public bool PreviewAtRest;
#endif

    // 留出极小容差，避免停在射线端点时因浮点误差反复起跑。
    private const float ContactTolerance = 0.001f;
    private const float NormalTolerance = 0.0001f;
    [NonSerialized] private RaycastHit[] hits, surfaceHits;

    public float FreeDistance(CharacterController controller, Transform owner, int direction, float travel, bool draw = false, bool grounded = false)
    {
        return FreeDistance(controller, owner, direction, travel, out _, draw, grounded);
    }

    public float FreeDistance(CharacterController controller, Transform owner, int direction, float travel,
        out float stepRise, bool draw = false, bool grounded = false)
    {
        stepRise = 0f;
        if (direction == 0 || controller == null || !controller.enabled || !controller.gameObject.activeInHierarchy)
            return float.PositiveInfinity;

        var scene = controller.gameObject.scene.GetPhysicsScene();
        if (!scene.IsValid()) return float.PositiveInfinity;
        var bounds = controller.bounds;
        bounds.center = MovementPlaneCenter(controller, bounds);
        // bounds 不含 Skin Width。忽略它会导致胶囊已贴墙而射线仍未命中。
        float outerRadius = bounds.extents.x + controller.skinWidth;
        float reach = outerRadius + Clearance;
        float length = reach + travel + ContactTolerance;
        Vector3 forward = direction > 0 ? Vector3.right : Vector3.left;
        float walkableY = WalkableY(controller);
        float nearest = float.PositiveInfinity;
        hits ??= new RaycastHit[8];
        // 第四条从允许迈过的高度探向坡脚。只看膝盖时，胶囊可能先撞上坡面。
        float step = grounded ? GroundOffset : Mathf.Min(GroundOffset, controller.stepOffset);
        float footY = bounds.min.y - controller.skinWidth;
        float waistY = bounds.min.y + bounds.size.y * Waist;
        // 略向下倾的板边也可以迈过，排除明显朝下的底面，再检查实际台面高度。
        // 斜坡上的接缝以接缝前的可行走坡面为基准，不能用远处膝盖射线直接判墙。
        bool CanStepPast(RaycastHit hit, out float rise)
        {
            rise = 0f;
            if (!grounded || step <= 0f || hit.point.y >= waistY || hit.normal.y < -0.25f)
                return false;
            float baseY = footY;
            if (hit.point.y > footY + step + ContactTolerance)
            {
                if (!SurfaceAt(hit.point - forward * 0.015f, out var approach) ||
                    !Walkable(approach.normal, walkableY) || approach.point.y <= footY ||
                    approach.point.y > footY + step + ContactTolerance ||
                    approach.normal.x * direction >= -ContactTolerance) return false;
                baseY = approach.point.y;
            }
            if (hit.point.y > baseY + step + ContactTolerance) return false;
            // 倒角本身可以很陡。找附近的可站立顶面；持续上升到阈值以外的面仍按陡坡处理。
            for (int i = 0; i <= 3; i++)
            {
                float inset = i == 0 ? 0.015f : bounds.extents.x * 0.5f * i;
                if (!SurfaceAt(hit.point + forward * inset, out var topHit) ||
                    topHit.point.y < hit.point.y - ContactTolerance ||
                    topHit.point.y > baseY + step + ContactTolerance) return false;
                if (!Walkable(topHit.normal, walkableY)) continue;
                rise = topHit.point.y - footY;
                return true;
            }
            return false;
        }

        bool SurfaceAt(Vector3 point, out RaycastHit surface)
        {
            point.y = waistY;
            surfaceHits ??= new RaycastHit[4];
            int count;
            while ((count = scene.Raycast(point, Vector3.down, surfaceHits, waistY - footY + ContactTolerance,
                       Layers, QueryTriggerInteraction.Ignore)) == surfaceHits.Length)
                Array.Resize(ref surfaceHits, surfaceHits.Length * 2);
            surface = default;
            for (int i = 0; i < count; i++)
            {
                var h = surfaceHits[i];
                if (Ignore(controller, owner, h.collider) || (surface.collider && h.distance >= surface.distance)) continue;
                surface = h;
            }
            return surface.collider != null;
        }
        // 台阶探测线可能高过胶囊与临界坡面的切点。沿切点补查斜面，跳过可迈过的竖直台阶边。
        float tangentHeight = Mathf.Max(0.01f, outerRadius * (1f - walkableY));
        float tangentReach = outerRadius * Mathf.Sqrt(1f - walkableY * walkableY) + Clearance;
        int rayCount = tangentHeight < step + 0.01f ? 5 : 4;
        for (int i = 0; i < rayCount; i++)
        {
            bool slopeOnly = i == 4;
            float rayReach = slopeOnly ? tangentReach : reach;
            float rayLength = rayReach + travel + ContactTolerance;
            float height = i == 0 ? Head : i == 1 ? Waist : Knee;
            Vector3 origin = bounds.center;
            origin.y = i < 3 ? bounds.min.y + bounds.size.y * height
                : bounds.min.y - controller.skinWidth + (slopeOnly ? tangentHeight : step + (grounded ? ContactTolerance : 0.01f));
            int count;
            while ((count = scene.Raycast(origin, forward, hits, rayLength, Layers, QueryTriggerInteraction.Ignore)) == hits.Length)
                Array.Resize(ref hits, hits.Length * 2);

            int closest = -1;
            for (int j = 0; j < count; j++)
            {
                var hit = hits[j];
                if (Walkable(hit.normal, walkableY) || (slopeOnly && hit.normal.y <= ContactTolerance) ||
                    Ignore(controller, owner, hit.collider) || (i >= 2 && CanStepPast(hit, out _)))
                    continue;
                if (closest < 0 || hit.distance < hits[closest].distance) closest = j;
            }

            if (closest >= 0) nearest = Mathf.Min(nearest, hits[closest].distance + (reach - rayReach));
#if UNITY_EDITOR
            Record(controller, slopeOnly ? Shape.Tangent : Shape.Ray, origin, origin, 0f,
                forward * rayLength, closest, slopeOnly
                    ? forward * (tangentReach - Clearance) + Vector3.down * (outerRadius - tangentHeight)
                    : default);
#endif
            if (!draw && nearest <= reach + ContactTolerance) return 0f;
        }
        // 用略小的胶囊扫过射线之间的空隙。起点收进皮肤内，贴墙时仍可沿反方向离开。
        float radius = bounds.extents.x;
        Vector3 bottom = bounds.center, top = bounds.center;
        bottom.y = bounds.min.y - controller.skinWidth + step + radius + 0.01f;
        top.y = Mathf.Max(bottom.y, bounds.max.y - radius);
        int contacts;
        while ((contacts = scene.CapsuleCast(bottom, top, radius, forward, hits, length - radius,
                   Layers, QueryTriggerInteraction.Ignore)) == hits.Length)
            Array.Resize(ref hits, hits.Length * 2);
        int capsuleHit = -1;
        for (int i = 0; i < contacts; i++)
        {
            var hit = hits[i];
            if (hit.distance <= 0f || Walkable(hit.normal, walkableY) || hit.normal.x * direction >= -ContactTolerance ||
                Ignore(controller, owner, hit.collider) || CanStepPast(hit, out _)) continue;
            if (capsuleHit < 0 || hit.distance < hits[capsuleHit].distance) capsuleHit = i;
        }
        if (capsuleHit >= 0) nearest = Mathf.Min(nearest, radius + hits[capsuleHit].distance);
#if UNITY_EDITOR
        Record(controller, Shape.Capsule, bottom, top, radius, forward * (length - radius), capsuleHit);
#endif
        float available = nearest <= reach + ContactTolerance ? 0f : nearest - reach;
        // 身体已确认畅通，再探低于坡脚射线的台阶。落脚点必须在高度阈值内。
        if (grounded && travel > 0f && available > travel && step > 0.01f)
        {
            Vector3 toe = bounds.center;
            toe.y = footY + 0.01f;
            float distance = outerRadius + travel + Mathf.Min(step, radius);
#if UNITY_EDITOR
            int stepHit = -1;
            float height = 0f;
#endif
            int count;
            while ((count = scene.Raycast(toe, forward, hits, distance, Layers, QueryTriggerInteraction.Ignore)) == hits.Length)
                Array.Resize(ref hits, hits.Length * 2);
            // 格栅、悬空薄板的下沿可能高于脚尖。先从上方找落脚面，再从板面下方探同一碰撞体的前沿。
            // 只补充近竖直的边，连续坡面仍走坡度检测。上面的扩容循环保证 hits 至少有一个空位。
            if (SurfaceAt(toe + forward * distance, out var landing) &&
                Walkable(landing.normal, walkableY) && landing.point.y > toe.y + ContactTolerance &&
                landing.point.y <= footY + step + ContactTolerance)
            {
                Vector3 edgeOrigin = toe;
                edgeOrigin.y = landing.point.y - 0.01f;
                if (landing.collider.Raycast(new Ray(edgeOrigin, forward), out var edge, distance) &&
                    Mathf.Abs(edge.normal.y) < 0.25f && edge.normal.x * direction < -ContactTolerance)
                    hits[count++] = edge;
            }
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance > distance || Walkable(hit.normal, walkableY) ||
                    Ignore(controller, owner, hit.collider) || !CanStepPast(hit, out float rise)) continue;
                distance = hit.distance;
#if UNITY_EDITOR
                stepHit = i;
                height = rise;
#endif
                // 抬升持续到脚底接近台沿。若在胶囊外沿刚碰到板时就抬完，下一帧下贴会把人拉回低处。
                float remaining = distance - radius * 0.45f;
                stepRise = rise * Mathf.Clamp01(travel / Mathf.Max(travel, remaining));
            }
#if UNITY_EDITOR
            if (stepHit >= 0)
                Record(controller, Shape.Step, toe, toe + Vector3.up * height, 0f, forward * distance, stepHit);
#endif
        }
        return available;
    }

    // 角色锁在世界 XY 平面，Z 向侧倾不计入沿 X 行走的坡度。近乎竖直的侧壁不作支撑。
    internal static bool Walkable(Vector3 normal, float minY)
    {
        // 投影长度小于 0.5 时，面法线离 Z 轴不到 30°，不能靠它托住角色。
        float xySquared = normal.x * normal.x + normal.y * normal.y;
        return normal.y > ContactTolerance && xySquared >= 0.25f &&
               normal.y * normal.y >= xySquared * minY * minY;
    }

    internal static float WalkableY(CharacterController controller) =>
        Mathf.Max(ContactTolerance, Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad) - NormalTolerance);

    // 斜向碰撞会暂时把胶囊挤出 Z=0。所有探测使用 LateUpdate 最终所在的平面，保留胶囊中心偏移。
    private static Vector3 MovementPlaneCenter(CharacterController controller, Bounds bounds)
    {
        Vector3 center = bounds.center;
        center.z -= controller.transform.position.z;
        return center;
    }

    private static bool Ignore(CharacterController controller, Transform owner, Collider other) =>
        other == controller || other.transform.IsChildOf(owner) || other.transform.IsChildOf(controller.transform) ||
        Physics.GetIgnoreLayerCollision(controller.gameObject.layer, other.gameObject.layer) ||
        Physics.GetIgnoreCollision(controller, other) || other.CompareTag("Hazardous");

    // 从胶囊最低点（含皮肤）起算。正值是脚下间隙，负值是前方地面抬升量。
    public bool TryGroundDistance(CharacterController controller, Transform owner, float ahead, float maxDrop,
        out float distance, out float grade)
    {
        distance = float.PositiveInfinity;
        grade = 0f;
        var scene = controller.gameObject.scene.GetPhysicsScene();
        Bounds bounds = controller.bounds;
        float radius = bounds.extents.x;
        Vector3 origin = MovementPlaneCenter(controller, bounds);
        float lift = GroundOffset + 0.02f;
        origin.x += ahead;
        origin.y = bounds.min.y - controller.skinWidth + radius + lift;
        float length = lift + maxDrop + ContactTolerance;
        float walkableY = WalkableY(controller);
        hits ??= new RaycastHit[8];
        int count;
        while ((count = scene.SphereCast(origin, radius, Vector3.down, hits, length, Layers,
                   QueryTriggerInteraction.Ignore)) == hits.Length)
            Array.Resize(ref hits, hits.Length * 2);
#if UNITY_EDITOR
        int groundHit = -1;
#endif
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.distance <= 0f || !Walkable(hit.normal, walkableY) || Ignore(controller, owner, hit.collider))
                continue;
            if (hit.distance - lift >= distance) continue;
            distance = hit.distance - lift;
            grade = -hit.normal.x / hit.normal.y;
#if UNITY_EDITOR
            groundHit = i;
#endif
        }
#if UNITY_EDITOR
        Record(controller, ahead == 0f ? Shape.Support : Shape.Rise, origin, origin, radius,
            Vector3.down * length, groundHit);
#endif
        return distance < float.PositiveInfinity;
    }

#if UNITY_EDITOR
    // 保存物理查询时的世界坐标。下一次检测会复用 hits，绘制时不能再读该数组。
    private enum Shape { Ray, Tangent, Capsule, Rise, Support, Step }
    private struct Sample
    {
        public Shape Kind;
        public Vector3 Start, Top, Sweep, TangentRadius;
        public float Radius;
        public RaycastHit Hit;
    }

    [NonSerialized] private List<Sample> actual, preview;
    [NonSerialized] private CharacterController recordedBody;
    [NonSerialized] private int recordedFrame = -1;
    [NonSerialized] private bool previewing;

    // Scene 重绘与游戏帧不同步。到下一次玩家更新才清空，这样暂停和单帧步进都能回看。
    internal void BeginProbeFrame()
    {
        if (recordedFrame == Time.frameCount) return;
        recordedFrame = Time.frameCount;
        actual?.Clear();
    }

    private void Record(CharacterController body, Shape kind, Vector3 start, Vector3 top,
        float radius, Vector3 sweep, int closest, Vector3 tangentRadius = default)
    {
        if (!previewing)
        {
            BeginProbeFrame();
            if (recordedBody != body) actual?.Clear();
            recordedBody = body;
            actual ??= new List<Sample>(24);
        }
        (previewing ? preview : actual).Add(new Sample
        {
            Kind = kind, Start = start, Top = top, Radius = radius, Sweep = sweep,
            TangentRadius = tangentRadius, Hit = closest >= 0 ? hits[closest] : default
        });
    }

    public void DrawSelected(CharacterController body, Transform owner, int direction)
    {
        if (!(DrawRays || DrawTangent || DrawCapsule || DrawGround || DrawRise) || !body.enabled ||
            !body.gameObject.activeInHierarchy || !body.gameObject.scene.GetPhysicsScene().IsValid()) return;

        bool showPreview = !Application.IsPlaying(body) || PreviewAtRest;
        if (showPreview)
        {
            preview ??= new List<Sample>(7);
            preview.Clear();
            previewing = true;
            try
            {
                // 预览才会跳过射线的提前返回，显示整套静态范围。
                if (DrawRays || DrawTangent || DrawCapsule) FreeDistance(body, owner, direction, 0f, true, true);
                if (DrawGround) TryGroundDistance(body, owner, 0f, GroundOffset, out _, out _);
            }
            finally { previewing = false; }
        }
        else if (recordedBody != body || actual == null || actual.Count == 0) return;

        var samples = showPreview ? preview : actual;
        using (new Handles.DrawingScope(Color.white, Matrix4x4.identity))
        {
            if (showPreview && Application.IsPlaying(body))
                Handles.Label(body.bounds.center + Vector3.up * body.bounds.extents.y, "静态预览");
            // 命中标记最后绘制，避免被后续子步的线框盖住。
            foreach (var sample in samples)
                if (Visible(sample.Kind)) DrawRange(sample);
            if (!DrawHits && !DrawNormals) return;
            bool labeled = false;
            foreach (var sample in samples)
            {
                if (!Visible(sample.Kind) || sample.Hit.normal.sqrMagnitude == 0f) continue;
                if (sample.Kind == Shape.Step)
                {
                    if (!labeled && DrawHits)
                    {
                        Handles.Label(sample.Hit.point + Vector3.up * 0.32f,
                            $"台阶剩余高差 {sample.Top.y - sample.Start.y:F2} m / 上限 {GroundOffset:F2} m");
                        labeled = true;
                    }
                    continue;
                }
                DrawContact(sample);
                // 同一帧的输入预判和移动子步可能反复命中同一坡面，只显示一次。
                if (labeled || !DrawHits || !DrawNormals || sample.Kind == Shape.Support ||
                    sample.Kind == Shape.Rise || !sample.Hit.collider) continue;
                var normal = sample.Hit.normal;
                float angle = Mathf.Atan2(Mathf.Abs(normal.x), normal.y) * Mathf.Rad2Deg;
                Handles.Label(sample.Hit.point + Vector3.up * 0.32f,
                    $"{sample.Hit.collider.name}  行走坡度 {angle:F1}° / 上限 {body.slopeLimit:0.#}°");
                labeled = true;
            }
        }
    }

    private bool Visible(Shape kind) => kind switch
    {
        Shape.Ray => DrawRays,
        Shape.Tangent => DrawTangent,
        Shape.Capsule => DrawCapsule,
        Shape.Rise => DrawRise,
        Shape.Step => DrawRise,
        _ => DrawGround
    };

    private static void DrawRange(Sample s)
    {
        Vector3 end = s.Start + s.Sweep;
        if (s.Kind == Shape.Step)
        {
            Handles.color = Color.cyan;
            Handles.DrawLine(s.Start, end, 2f);
            Handles.DrawLine(end, s.Top + s.Sweep, 2f);
            return;
        }
        if (s.Kind == Shape.Ray || s.Kind == Shape.Tangent)
        {
            Color tint = s.Kind == Shape.Tangent ? new Color(1f, 0.65f, 0.12f) : Color.green;
            Handles.color = tint;
            if (s.Kind == Shape.Tangent)
            {
                Vector3 center = s.Start - Vector3.up * s.TangentRadius.y;
                Vector3 tangent = center + s.TangentRadius;
                Handles.DrawDottedLine(center, tangent, 3f);
                Handles.DrawWireDisc(tangent, Vector3.forward, 0.025f);
            }
            if (s.Hit.normal.sqrMagnitude > 0f)
            {
                Handles.DrawDottedLine(s.Hit.point, end, 3f);
                Handles.color = Color.red;
                end = s.Hit.point;
            }
            Handles.DrawLine(s.Start, end, 2f);
            return;
        }

        bool capsule = s.Kind == Shape.Capsule;
        Color color = capsule ? new Color(0.75f, 0.51f, 1f) :
            s.Kind == Shape.Rise ? new Color(0.2f, 0.6f, 1f) : Color.cyan;
        Handles.color = new Color(color.r, color.g, color.b, 0.42f);
        DrawHull(s.Start, s.Top, s.Radius);
        Handles.color = color;
        DrawHull(end, s.Top + s.Sweep, s.Radius);
        Vector3 edge = (capsule ? Vector3.up : Vector3.right) * s.Radius;
        Vector3 depth = Vector3.forward * s.Radius;
        Handles.DrawLine(s.Start - edge, end - edge);
        Handles.DrawLine(s.Top + edge, s.Top + s.Sweep + edge);
        Handles.DrawLine(s.Start - depth, end - depth);
        Handles.DrawLine(s.Start + depth, end + depth);
        if (capsule)
        {
            Handles.DrawLine(s.Top - depth, s.Top + s.Sweep - depth);
            Handles.DrawLine(s.Top + depth, s.Top + s.Sweep + depth);
        }
        else
        {
            Vector3 limit = end - Vector3.up * s.Radius;
            Handles.DrawLine(limit - edge, limit + edge, 2f);
        }
        Handles.DrawDottedLine(s.Start, end, 4f);
    }

    private static void DrawHull(Vector3 bottom, Vector3 top, float radius)
    {
        Handles.DrawWireDisc(bottom, Vector3.up, radius);
        if (bottom == top)
        {
            Handles.DrawWireDisc(bottom, Vector3.forward, radius);
            Handles.DrawWireDisc(bottom, Vector3.right, radius);
            return;
        }
        Handles.DrawWireDisc(top, Vector3.up, radius);
        DrawSides(bottom, top, Vector3.forward, radius);
        DrawSides(bottom, top, Vector3.right, radius);
    }

    private static void DrawSides(Vector3 bottom, Vector3 top, Vector3 normal, float radius)
    {
        Vector3 side = Vector3.Cross(Vector3.up, normal);
        Handles.DrawWireArc(top, normal, side, 180f, radius);
        Handles.DrawWireArc(bottom, normal, -side, 180f, radius);
        Handles.DrawLine(bottom + side * radius, top + side * radius);
        Handles.DrawLine(bottom - side * radius, top - side * radius);
    }

    private void DrawContact(Sample s)
    {
        Vector3 point = s.Hit.point, normal = s.Hit.normal;
        Vector3 view = Camera.current != null ? Camera.current.transform.forward : Vector3.forward;
        Handles.color = s.Kind == Shape.Support || s.Kind == Shape.Rise ? Color.green : Color.red;
        if (DrawHits) Handles.DrawSolidDisc(point, view, 0.023f);
        if (!DrawNormals) return;
        Vector3 tip = point + normal * 0.22f;
        Vector3 wing = Vector3.Cross(view, normal).normalized * 0.025f;
        Handles.color = Color.yellow;
        Handles.DrawLine(point, tip, 2f);
        Handles.DrawLine(tip, tip - normal * 0.05f + wing, 2f);
        Handles.DrawLine(tip, tip - normal * 0.05f - wing, 2f);
    }
#endif
}

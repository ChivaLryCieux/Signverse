using UnityEngine;
using UnityEngine.UI;

// 在同一个 UGUI 网格上绘制遮罩、镂空、角标与拖拽路径，不克隆或重排 HUD。
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialSpotlight : MaskableGraphic
{
    private readonly Vector3[] corners = new Vector3[4];
    private Rect first, second;
    private Color tint;
    private float opacity, phase;
    private bool arrow;
    private Material strokes;
    private int strokeIndex;

    internal void Setup(TutorialGuide guide)
    {
        if (!guide.sketch || !guide.sketch.isSupported) return;
        strokes = new Material(guide.sketch) { hideFlags = HideFlags.HideAndDontSave };
        strokes.SetFloat("_Jitter", guide.jitter);
        strokes.SetFloat("_Rate", guide.redrawRate);
        material = strokes;
    }

    protected override void OnDestroy()
    {
        if (strokes != null) Destroy(strokes);
        base.OnDestroy();
    }

    internal void UpdateFocus(RectTransform a, RectTransform b, bool drag, float dim, TutorialGuide guide)
    {
        first = Project(a, guide.padding);
        second = Project(b, guide.padding);
        // 左右栏和螺栓的布局父节点接近全屏，实际高亮由两端图标框定。
        if (!drag && first.width > 0 && second.width > 0)
        {
            first = Rect.MinMaxRect(Mathf.Min(first.xMin, second.xMin), Mathf.Min(first.yMin, second.yMin),
                Mathf.Max(first.xMax, second.xMax), Mathf.Max(first.yMax, second.yMax));
            second = default;
        }
        arrow = drag && first.width > 0 && second.width > 0 && !first.Overlaps(second);
        tint = guide.accent;
        // 目标暂不可用时不把整个操作区域压黑。
        opacity = first.width > 0 || second.width > 0 ? dim : Mathf.Min(dim, 0.18f);
        phase = Mathf.Repeat(Time.unscaledTime * guide.flow, 30);
        SetVerticesDirty();
    }

    private Rect Project(RectTransform target, float padding)
    {
        if (!target || !target.gameObject.activeInHierarchy) return default;
        var parent = target.GetComponentInParent<Canvas>();
        if (!parent) return default;
        var root = parent.rootCanvas;
        var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        var destination = canvas.rootCanvas;
        var viewCamera = destination.renderMode == RenderMode.ScreenSpaceOverlay ? null : destination.worldCamera;
        target.GetWorldCorners(corners);
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        for (int i = 0; i < 4; i++)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corners[i]);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, viewCamera, out var point))
                return default;
            low = Vector2.Min(low, point);
            high = Vector2.Max(high, point);
        }
        if (high.x - low.x < 1 || high.y - low.y < 1) return default;
        return Intersect(rectTransform.rect, Rect.MinMaxRect(low.x-padding, low.y-padding, high.x+padding, high.y+padding));
    }

    private static Rect Intersect(Rect a, Rect b)
    {
        float x = Mathf.Max(a.xMin, b.xMin), y = Mathf.Max(a.yMin, b.yMin);
        float right = Mathf.Min(a.xMax, b.xMax), top = Mathf.Min(a.yMax, b.yMax);
        return right > x && top > y ? Rect.MinMaxRect(x, y, right, top) : default;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        strokeIndex = 0;
        Shade(mesh, rectTransform.rect, 0);
        Brackets(mesh, first);
        Brackets(mesh, second);
        if (arrow) Path(mesh);
    }

    // 逐个从剩余区域裁孔，两个焦点相交时也不会重复叠黑。
    private void Shade(VertexHelper mesh, Rect area, int index)
    {
        if (area.width <= 0 || area.height <= 0) return;
        if (index == 2)
        {
            AddQuad(mesh, area.min, new Vector2(area.xMin, area.yMax), area.max,
                new Vector2(area.xMax, area.yMin), new Color(0.018f, 0.035f, 0.055f, opacity));
            return;
        }
        Rect cut = Intersect(area, index == 0 ? first : second);
        if (cut.width <= 0) { Shade(mesh, area, index + 1); return; }
        Shade(mesh, Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, cut.yMin), index + 1);
        Shade(mesh, Rect.MinMaxRect(area.xMin, cut.yMax, area.xMax, area.yMax), index + 1);
        Shade(mesh, Rect.MinMaxRect(area.xMin, cut.yMin, cut.xMin, cut.yMax), index + 1);
        Shade(mesh, Rect.MinMaxRect(cut.xMax, cut.yMin, area.xMax, cut.yMax), index + 1);
    }

    private void Brackets(VertexHelper mesh, Rect rect)
    {
        if (rect.width <= 0) return;
        float size = Mathf.Min(22, Mathf.Min(rect.width, rect.height) * 0.25f);
        for (int i = 0; i < 4; i++)
        {
            float x = (i & 1) == 0 ? 1 : -1, y = i < 2 ? 1 : -1;
            Vector2 p = rect.center - Vector2.Scale(rect.size * 0.5f, new Vector2(x, y));
            Line(mesh, p, p + Vector2.right * (size * x), 4);
            Line(mesh, p, p + Vector2.up * (size * y), 4);
        }
    }

    private void Path(VertexHelper mesh)
    {
        Vector2 dir = (second.center - first.center).normalized;
        Vector2 Edge(Rect r, Vector2 axis)
        {
            float scale = Mathf.Max(Mathf.Abs(axis.x) / r.width, Mathf.Abs(axis.y) / r.height);
            return r.center + axis * (0.5f / scale + 9);
        }
        Vector2 start = Edge(first, dir), end = Edge(second, -dir);
        float length = Vector2.Dot(end - start, dir);
        if (length < 24) return;
        Vector2 bend = Vector2.down * Mathf.Min(length * 0.09f, 108f) * Mathf.Abs(dir.x);
        Vector2 Point(float d)
        {
            float t = Mathf.Clamp01(d / length);
            return Vector2.Lerp(start, end, t) + bend * (4f * t * (1f - t));
        }
        for (float d = phase - 30; d < length - 14; d += 30)
            if (d + 16 > 0) Line(mesh, Point(d), Point(Mathf.Min(d + 16, length - 14)), 4);
        Vector2 tangent = (end - Point(length - 16)).normalized;
        Vector2 side = Vector2.Perpendicular(tangent) * 11;
        Line(mesh, end, end - tangent * 19 + side, 5);
        Line(mesh, end, end - tangent * 19 - side, 5);
    }

    private void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width)
    {
        Vector2 axis = (b - a).normalized;
        if (axis == Vector2.zero) return;
        Vector2 normal = Vector2.Perpendicular(axis);
        if (strokes == null)
        {
            normal *= width * 0.5f;
            AddQuad(mesh, a - normal, a + normal, b + normal, b - normal, tint);
            return;
        }
        // 在笔锋外留白供 Shader 重绘。每笔占四个 UV 单位，保留 UV 零点给背景。
        normal *= width * 1.65f;
        Vector2 pad = (b - a) * 0.12f;
        float center = 4 * (++strokeIndex) + 2;
        int i = mesh.currentVertCount;
        mesh.AddVert(a - pad - normal, tint, new Vector2(center - 1.24f, -2.6f));
        mesh.AddVert(a - pad + normal, tint, new Vector2(center - 1.24f,  2.6f));
        mesh.AddVert(b + pad + normal, tint, new Vector2(center + 1.24f,  2.6f));
        mesh.AddVert(b + pad - normal, tint, new Vector2(center + 1.24f, -2.6f));
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }

    private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }
}

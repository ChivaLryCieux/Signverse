using UnityEngine;
using UnityEngine.UI;

// 书签的切口和编号随所在侧镜像，文字保持正向。边缘的微小起伏固定在纸面上。
[RequireComponent(typeof(CanvasRenderer))]
public sealed class TutorialBookmark : MaskableGraphic
{
    private bool right;
    private float notch;

    public void Setup(bool onRight, float depth)
    {
        right = onRight;
        notch = depth;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        const int slices = 72;
        for (int i = 0; i <= slices; i++)
        {
            float u = i / (float)slices;
            float x = right ? r.xMax - r.width * u : r.xMin + r.width * u;
            float cut = Mathf.Min(notch, r.width * 0.18f);
            float middle = right ? x + cut * u : x - cut * u;
            float top = r.yMax - 1 + (Mathf.PerlinNoise(7.3f, i * 0.8f) - 0.5f) * 3;
            float bottom = r.yMin + 1 + (Mathf.PerlinNoise(i * 0.7f, 13.4f) - 0.5f) * 3;
            Color edge = Color.Lerp(color, Color.white, 0.2f);
            Color dark = Color.Lerp(color, Color.black, 0.2f);
            edge.a = dark.a = color.a;
            mesh.AddVert(new Vector3(x, top), edge, Vector2.zero);
            mesh.AddVert(new Vector3(x, top - 2), color, Vector2.zero);
            mesh.AddVert(new Vector3(middle, r.center.y), color, Vector2.zero);
            mesh.AddVert(new Vector3(x, bottom), dark, Vector2.zero);
            if (i == 0) continue;
            for (int j = 0; j < 3; j++)
            {
                int n = (i - 1) * 4 + j;
                mesh.AddTriangle(n, n + 4, n + 1);
                mesh.AddTriangle(n + 1, n + 4, n + 5);
            }
        }
    }
}

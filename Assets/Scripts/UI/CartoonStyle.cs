using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/UI/开场漫画动效", fileName = "CartoonStyle")]
public sealed class CartoonStyle : ScriptableObject
{
    [Header("全屏流动背景")]
    public Shader shader;
    [InspectorName("红色外缘")] public Color rim = new Color(.65f, .145f, .185f);
    [InspectorName("蓝色涡心")] public Color core = new Color(.21f, .48f, .73f);
    [InspectorName("暗部")] public Color shadow = new Color(.16f, .21f, .23f);
    [InspectorName("油彩高光")] public Color glint = new Color(1f, .95f, .88f);
    [Range(0, 1.5f), InspectorName("背景亮度")] public float brightness = .9f;
    [Range(0, 1), InspectorName("边角压暗")] public float vignette = 0.19f;
    [InspectorName("涡心位置（左下 0,0）")] public Vector2 center = new Vector2(.5f, .5f);
    [Range(.4f, 2.5f), InspectorName("旋涡尺寸")] public float zoom = 1.84f;
    [Range(-10, 10), InspectorName("扭转强度")] public float twist = -4.35f;
    [Range(-45, 45), InspectorName("旋转速度（度/秒）")] public float spin = 8f;
    [Range(-3, 3), InspectorName("油彩流速")] public float flow = 1;
    [Range(0, 1.6f), InspectorName("液面扰动")] public float turbulence = 1;
    [Range(.4f, 2), InspectorName("色带细节")] public float detail = 1;
    [Range(.5f, 3), InspectorName("色带对比")] public float contrast = 1.48f;
    [Range(0, 1), InspectorName("亮边强度")] public float shine = .55f;
    [Range(.03f, .45f), InspectorName("亮边宽度")] public float lineWidth = .16f;

    [Header("开场与翻页（秒）")]
    [Min(0), InspectorName("开场涌入时长")] public float intro = 1.65f;
    [Min(0), InspectorName("首张画板延迟")] public float firstDelay = .62f;
    [Min(.05f), InspectorName("画板切换时长")] public float transition = .78f;
    [Min(.05f), InspectorName("离场时长")] public float exit = .5f;
    [Range(0, 1), InspectorName("翻页提亮"), Tooltip("只改变翻页时的背景亮度，不影响旋转速度和油彩流速。")] public float pulse = .35f;
    [Range(0, .08f), InspectorName("入场推近幅度")] public float push = .025f;

    [Header("画板合成 · 仅对下列原画去除黑边")]
    [Tooltip("归一化范围，原点在左下。范围内的黑色全部保留。")]
    [InspectorName("插画保护区")] public Rect artRect = new Rect(.17344f,.225f,.65312f,.6537f);
    [Range(0, 1), InspectorName("文字后方压暗")] public float shade = 0.63f;
    [Range(0, .2f), InspectorName("黑底剔除阈值")] public float black = .055f;
    [Range(.7f, 2), InspectorName("文字提亮")] public float ink = 1.22f;
    [InspectorName("插画带字幕")] public Sprite[] illustrations;
    [InspectorName("纯文字画板")] public Sprite[] captions;

    internal int Mode(Sprite sprite)
    {
        if (illustrations != null && System.Array.IndexOf(illustrations, sprite) >= 0) return 2;
        if (captions != null && System.Array.IndexOf(captions, sprite) >= 0) return 1;
        return 0;
    }
}

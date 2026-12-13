using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/UI/叙事动效", fileName = "NarrativeStyle")]
public sealed class NarrativeStyle : ScriptableObject
{
    [Header("打开与收起（秒）")]
    [Min(0), InspectorName("整页淡入")] public float reveal = .18f;
    [Min(0), InspectorName("整页淡出")] public float dismiss = .16f;
    [Min(0), InspectorName("标识延迟")] public float delay = .04f;
    [Min(0), InspectorName("标识淡入")] public float fade = .48f;
    [Min(0), InspectorName("放大时长")] public float grow = .78f;
    [Range(.1f, 1), InspectorName("起始比例")] public float from = .64f;
    [Range(.4f, 1.6f), InspectorName("停留比例")] public float size = 1;
    [Range(0, 1), InspectorName("标识不透明度")] public float opacity = .46f;

    [Header("标识背光 · 半径以画面高度为单位")]
    [InspectorName("射线着色器")] public Shader rays;
    [InspectorName("光色")] public Color tint = new Color(1, .84f, .61f);
    [Range(0, 1), InspectorName("光线强度")] public float intensity = .23f;
    [Min(0), InspectorName("光线淡入（秒）")] public float lightFade = .9f;
    [Range(0, .6f), InspectorName("内圈留白")] public float inner = .15f;
    [Range(.1f, 1.3f), InspectorName("外圈半径")] public float outer = .82f;
    [Range(.01f, .8f), InspectorName("边缘羽化")] public float feather = .32f;
    [InspectorName("中心偏移（屏高比例）")] public Vector2 offset;

    [Header("双层流动 · 负角速度反转")]
    [Range(3, 64), InspectorName("宽束密度")] public int bands = 17;
    [Range(5, 140), InspectorName("细束密度")] public int threads = 53;
    [Range(.05f, 1), InspectorName("光束宽度")] public float width = .64f;
    [Range(0, 1), InspectorName("细束占比")] public float mix = .34f;
    [Range(-12, 12), InspectorName("宽束角速度（度/秒）")] public float drift = .82f;
    [Range(-12, 12), InspectorName("细束角速度（度/秒）")] public float counter = -.5f;
    [Range(0, 1), InspectorName("明暗起伏")] public float breath = .28f;
    [Min(.1f), InspectorName("呼吸周期（秒）")] public float period = 6.5f;
}

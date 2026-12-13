using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/UI/教学回顾样式", fileName = "TutorialArchiveStyle")]
public sealed class TutorialArchiveStyle : ScriptableObject
{
    [Header("页面 · 以 1520 × 840 页面左上角为原点，向右向下为正")]
    [InspectorName("字体覆盖（留空沿用教学）")] public TMP_FontAsset font;
    [InspectorName("墨痕覆盖（留空沿用教学）")] public Sprite ink;
    [InspectorName("背景遮罩")] public Color shade = new Color(0.025f, 0.022f, 0.028f, 0.73f);

    [Header("左上角大标题")]
    [InspectorName("标题文字")] public string title = "教学回顾";
    [InspectorName("字号"), Range(20, 120)] public float titleSize = 54;
    [InspectorName("文字颜色")] public Color titleColor = new Color32(255, 247, 232, 255);
    [InspectorName("标题位置")] public Vector2 titlePosition = new Vector2(48, 39);
    [InspectorName("文本框尺寸")] public Vector2 titleBox = new Vector2(470, 80);
    [InspectorName("显示笔刷横线")] public bool underline = true;
    [InspectorName("笔刷相对标题的偏移")] public Vector2 brushOffset = new Vector2(-27, 79);
    [InspectorName("笔刷尺寸")] public Vector2 brushSize = new Vector2(325, 23);
    [InspectorName("笔刷颜色")] public Color brushColor = new Color32(255, 60, 54, 255);

    [Header("左栏 · 交错书签")]
    [InspectorName("目录位置")] public Vector2 menuPosition = new Vector2(0, 163);
    [InspectorName("目录尺寸")] public Vector2 menuSize = new Vector2(514, 626);
    [InspectorName("第一张从右侧开始")] public bool startRight;
    [InspectorName("左右错开距离"), Range(0, 200)] public float stagger = 96;
    [InspectorName("书签高度"), Range(48, 130)] public float tabHeight = 78;
    [InspectorName("上下间隔"), Range(0, 65)] public float gap = 23;
    [InspectorName("交替倾角"), Range(0, 5)] public float tilt = 1.25f;
    [InspectorName("燕尾切口深度"), Range(0, 42)] public float notch = 23;
    [InspectorName("书签字号上限"), Range(22, 48)] public float tabSize = 32;
    [InspectorName("普通底色")] public Color tabColor = new Color32(59, 55, 51, 255);
    [InspectorName("选中底色")] public Color activeColor = new Color32(184, 42, 36, 255);
    [InspectorName("普通文字")] public Color tabText = new Color32(239, 230, 213, 255);
    [InspectorName("选中文字")] public Color activeText = new Color32(255, 249, 234, 255);

    [Header("右栏 · 教学原文")]
    [InspectorName("阅读区位置")] public Vector2 articlePosition = new Vector2(568, 175);
    [InspectorName("阅读区尺寸")] public Vector2 articleSize = new Vector2(888, 608);
    [InspectorName("步骤标题字号"), Range(24, 64)] public float stepSize = 41;
    [InspectorName("步骤标题颜色")] public Color stepColor = new Color32(255, 247, 232, 255);
    [InspectorName("正文字号"), Range(18, 54)] public float bodySize = 33;
    [InspectorName("正文颜色")] public Color bodyColor = new Color32(246, 241, 230, 255);
    [InspectorName("正文行间距"), Range(0, 45)] public float lineSpacing = 16;
    [InspectorName("步骤间距"), Range(0, 100)] public float stepGap = 54;

#if UNITY_EDITOR
    // 暂停时也能实时看调参结果。只记录变化，UI 在主线程重建。
    public int Revision { get; private set; }
    private void OnValidate() => Revision++;
#endif
}

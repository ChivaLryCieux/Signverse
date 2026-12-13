using System;
using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/UI/教学手册", fileName = "TutorialGuide")]
public sealed class TutorialGuide : ScriptableObject
{
    public enum Focus
    {
        [InspectorName("不高亮")] None,
        [InspectorName("标识到可用主位")] DragToMain,
        [InspectorName("左侧装备栏")] Equipment,
        [InspectorName("主副槽组")] Pair,
        [InspectorName("螺栓栏")] Bolts,
        [InspectorName("右侧标识栏")] Inventory,
        [InspectorName("指定标识（跟随装卸）")] Item
    }

    [Serializable]
    public sealed class Step
    {
        public string title;
        [Tooltip("屏幕归一化位置，同时作为墨痕的对齐点。左下 (0,0)，右上 (1,1)。")]
        public Vector2 anchor = new Vector2(0.5f, 0f);
        [Tooltip("相对锚点的偏移，按 1920 × 1080 参考分辨率计算。正值向右、向上。")]
        public Vector2 offset = new Vector2(0f, 36f);
        [TextArea(2, 6)] public string text;
        public PickupItemId item;
        public Focus focus;
        [Range(0f, 0.85f)] public float dim = 0.55f;
    }

    [Serializable]
    public sealed class Lesson
    {
        public string key;
        public bool UsesMarker => TutorialRules.StartFor(key) == TutorialRules.Entry.Interact;
        public Step[] steps;
    }

    [InspectorName("教学字体")] public TMP_FontAsset font;
    [InspectorName("文字墨痕")] public Sprite ink;
    [InspectorName("手绘着色器")] public Shader sketch;
    [InspectorName("高亮色")] public Color accent = new Color32(255, 60, 54, 255);
    [InspectorName("笔触抖动"), Range(0f, 1f)] public float jitter = 0.55f;
    [InspectorName("每秒重绘"), Range(0f, 18f)] public float redrawRate = 7f;
    [InspectorName("淡入秒数"), Range(0.05f, 1f)] public float fadeIn = 0.2f;
    [InspectorName("淡出秒数"), Range(0.05f, 1f)] public float fadeOut = 0.15f;
    [InspectorName("高亮留白"), Range(0f, 40f)] public float padding = 12f;
    [InspectorName("虚线流速"), Range(0f, 180f)] public float flow = 56f;
    [InspectorName("教学内容")] public Lesson[] lessons;

    public Lesson Find(string key)
    {
        if (lessons == null || string.IsNullOrEmpty(key)) return null;
        foreach (var lesson in lessons)
            if (lesson != null && lesson.key == key && lesson.steps != null && lesson.steps.Length > 0)
                return lesson;
        return null;
    }
}

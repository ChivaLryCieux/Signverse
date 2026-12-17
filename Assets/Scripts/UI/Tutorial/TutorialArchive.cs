using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 帮助页只读取教学原文，样式调整不会影响教学进度。
public sealed class TutorialArchive : MonoBehaviour
{
    private TutorialGuide guide;
    private TutorialArchiveStyle style, fallback;
    private RectTransform sheet, article;
    private ScrollRect menu, reader;
    private TextMeshProUGUI count;
    private readonly List<(int id, TutorialBookmark tab, TextMeshProUGUI number, TextMeshProUGUI text)> rows = new();
    private int selected;
    private Action back;

    public void Open(TutorialGuide book, TutorialArchiveStyle layout, Action onBack)
    {
        back = onBack;
        if (layout == null)
        {
            if (fallback == null) fallback = ScriptableObject.CreateInstance<TutorialArchiveStyle>();
            layout = fallback;
        }
        if (sheet == null || guide != book || style != layout || BookmarksChanged())
        {
            guide = book;
            style = layout;
            Rebuild();
        }
        else
        {
            Fit();
            Select(selected);
        }
    }

    private static bool IsAvailable(TutorialGuide.Lesson lesson) =>
        lesson?.steps != null && lesson.steps.Length > 0 &&
        SaveManager.Instance != null && SaveManager.Instance.HasSeenTutorial(lesson.key);

    // 关卡内可能多次打开帮助。只比较可见章节，隐藏的标题、正文和按钮不生成。
    private bool BookmarksChanged()
    {
        int visible = 0;
        for (int i = 0; i < guide.lessons.Length; i++)
        {
            if (!IsAvailable(guide.lessons[i])) continue;
            if (visible >= rows.Count || rows[visible].id != i) return true;
            visible++;
        }
        return visible != rows.Count;
    }

    private void OnDestroy()
    {
        if (fallback != null) Destroy(fallback);
    }

#if UNITY_EDITOR
    private int revision;
    private void LateUpdate()
    {
        if (style != null && revision != style.Revision) Rebuild();
    }
#endif

    private void Rebuild()
    {
#if UNITY_EDITOR
        revision = style.Revision;
#endif
        float scroll = menu != null ? menu.verticalNormalizedPosition : 1;
        if (sheet != null)
        {
            sheet.gameObject.SetActive(false);
            Destroy(sheet.gameObject);
            rows.Clear();
        }

        var shade = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
        shade.sprite = null;
        shade.color = style.shade;
        shade.raycastTarget = true;

        sheet = Box(transform, "教学回顾", 0, 0, 1520, 840);
        sheet.anchorMin = sheet.anchorMax = sheet.pivot = Vector2.one * 0.5f;
        sheet.anchoredPosition = Vector2.zero;
        Brush(sheet, -365, -270, 2160, 1400, Color.black);
        Brush(sheet, -245, -180, 2090, 1320, Color.black);
        Brush(sheet, -205, -45, 1040, 1100, Color.black);
        var pos = style.titlePosition;
        if (style.underline)
            Brush(sheet, pos.x + style.brushOffset.x, pos.y + style.brushOffset.y,
                style.brushSize.x, style.brushSize.y, style.brushColor);
        Label(sheet, style.title, style.titleSize, style.titleColor, pos.x, pos.y, style.titleBox.x, style.titleBox.y);
        var close = ActionButton(sheet, "返回", 1250, 35, 234, 82, () => back?.Invoke());
        var exit = Label(close, "返回   Esc", 32, style.titleColor, 0, 0, 220, 82);
        exit.alignment = TextAlignmentOptions.Right;
        count = Label(sheet, "", 27, new Color32(170, 170, 170, 255), style.articlePosition.x, 46, 400, 66);
        var area = Vector2.Max(style.articleSize, new Vector2(260, 120));
        Brush(sheet, style.articlePosition.x - 42, 112, 12, area.y + 100, new Color(1, 0.96f, 0.88f, 0.3f));
        BuildBookmarks();
        reader = ScrollArea(sheet, "教学原文", style.articlePosition.x, style.articlePosition.y, area.x, area.y);
        article = reader.content;
        Fit();
        count.text = $"已收录 {rows.Count:00} 篇";
        if (rows.Count == 0)
        {
            Label(article, "尚未触发教学", style.bodySize, style.bodyColor, 0, 0, area.x, 70);
            return;
        }
        if (!rows.Exists(row => row.id == selected)) selected = rows[0].id;
        Select(selected);
        menu.verticalNormalizedPosition = scroll;
    }

    private void BuildBookmarks()
    {
        var area = Vector2.Max(style.menuSize, new Vector2(280, 120));
        menu = ScrollArea(sheet, "目录", style.menuPosition.x, style.menuPosition.y, area.x, area.y);
        float stagger = Mathf.Clamp(style.stagger, 0, area.x - 270);
        float w = area.x - 22 - stagger;
        float h = style.tabHeight;
        float rise = w * Mathf.Sin(style.tilt * Mathf.Deg2Rad);
        float pitch = h + Mathf.Max(style.gap, rise + 2);
        float top = 7 + rise / 2;
        for (int i = 0; i < guide.lessons.Length; i++)
        {
            int id = i;
            var lesson = guide.lessons[id];
            if (!IsAvailable(lesson)) continue;
            bool right = (rows.Count % 2 != 0) ^ style.startRight;
            float x = 11 + (right ? stagger : 0);
            float y = top + rows.Count * pitch;
            var row = ActionButton(menu.content, lesson.key, x, y, w, h, () => { SVAudio.Play(SVCue.Bookmark); Select(id); }, true);
            row.pivot = Vector2.one * 0.5f;
            row.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            row.localRotation = Quaternion.Euler(0, 0, right ? -style.tilt : style.tilt);
            var tab = row.GetComponent<TutorialBookmark>();
            tab.Setup(right, style.notch);
            float notch = style.notch + 14;
            var number = Label(row, $"{id + 1:00}", style.tabSize, Color.white, right ? w - 74 : 0, 0, 74, h);
            number.alignment = TextAlignmentOptions.Center;
            Brush(row, right ? w - 79 : 69, h * 0.16f, 10, h * 0.68f, new Color(1, 0.96f, 0.85f, 0.52f));
            var label = Label(row, lesson.steps[0].title, style.tabSize, style.tabText,
                right ? notch : 90, 0, w - 90 - notch, h);
            if (right) label.alignment = TextAlignmentOptions.Right;
            label.enableAutoSizing = true;
            label.fontSizeMax = style.tabSize;
            label.fontSizeMin = 20;
            label.overflowMode = TextOverflowModes.Ellipsis;
            rows.Add((id, tab, number, label));
        }
        menu.content.sizeDelta = new Vector2(area.x, 2 * top + Mathf.Max(0, rows.Count - 1) * pitch + h);
    }

    private void Select(int id)
    {
        if (!rows.Exists(row => row.id == id) || !IsAvailable(guide.lessons[id])) return;
        selected = id;
        var steps = guide.lessons[id].steps;
        foreach (var row in rows)
        {
            bool active = row.id == id;
            row.tab.color = active ? style.activeColor : style.tabColor;
            row.text.color = active ? style.activeText : style.tabText;
            row.number.color = active ? style.activeText : Color.Lerp(style.tabText, style.tabColor, 0.25f);
        }
        foreach (Transform old in article)
        {
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }
        float y = 0;
        float width = article.sizeDelta.x;
        float indent = steps.Length > 1 ? 70 : 0;
        for (int i = 0; i < steps.Length; i++)
        {
            var step = steps[i];
            if (steps.Length > 1)
                Label(article, $"{i + 1:00}", 30, guide.accent, 0, y, 65, 60);
            var title = Label(article, step.title, style.stepSize, style.stepColor, indent, y, width - indent - 12, 60);
            y += Wrap(title, 60) + 10;
            var body = Label(article, step.text, style.bodySize, style.bodyColor, indent, y, width - indent - 12, 48);
            body.lineSpacing = style.lineSpacing;
            y += Wrap(body, 48) + style.stepGap;
        }
        article.sizeDelta = new Vector2(width, y - style.stepGap + 10);
        reader.StopMovement();
        article.anchoredPosition = Vector2.zero;
    }

    private static float Wrap(TextMeshProUGUI label, float minimum)
    {
        label.enableWordWrapping = true;
        float h = Mathf.Max(minimum, label.GetPreferredValues(label.text, label.rectTransform.rect.width, Mathf.Infinity).y + 6);
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
        return h;
    }

    private void OnRectTransformDimensionsChange() => Fit();

    private void Fit()
    {
        if (sheet == null) return;
        var size = ((RectTransform)transform).rect.size;
        sheet.localScale = Vector3.one * Mathf.Min(size.x / 1840f, size.y / 1040f);
    }

    private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, -y);
        return r;
    }

    private RectTransform Brush(Transform parent, float x, float y, float w, float h, Color color)
    {
        var rect = Box(parent, "墨痕", x, y, w, h);
        var ink = rect.gameObject.AddComponent<Image>();
        ink.sprite = style.ink != null ? style.ink : guide.ink;
        ink.color = color;
        ink.raycastTarget = false;
        return rect;
    }

    private TextMeshProUGUI Label(Transform parent, string value, float size, Color color, float x, float y, float w, float h)
    {
        var label = Box(parent, "文字", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = style.font != null ? style.font : guide.font;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Left;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform ActionButton(Transform parent, string name, float x, float y, float w, float h, Action callback, bool bookmark = false)
    {
        var rect = Box(parent, name, x, y, w, h);
        Graphic hit = bookmark ? rect.gameObject.AddComponent<TutorialBookmark>() : rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = bookmark ? Color.white : Color.clear;
        colors.highlightedColor = bookmark ? new Color(1.3f, 1.3f, 1.3f, 1) : new Color(1, 0.96f, 0.9f, 0.08f);
        colors.pressedColor = bookmark ? new Color(0.8f, 0.8f, 0.8f, 1) : new Color(1, 0.96f, 0.9f, 0.14f);
        colors.fadeDuration = 0;
        button.colors = colors;
        button.onClick.AddListener(() => callback());
        return rect;
    }

    private static ScrollRect ScrollArea(Transform parent, string name, float x, float y, float w, float h)
    {
        var viewport = Box(parent, name, x, y, w, h);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = Box(viewport, "内容", 0, 0, w, 0);
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42;
        return scroll;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 仅说明页接收单击，实操页仍将指针完整交给 HUD。
public sealed class TutorialOverlay : MonoBehaviour, IPointerClickHandler, IDragHandler
{
    private bool clicked;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging &&
            group.blocksRaycasts && pending != null && CanConfirm(pending))
            clicked = true;
    }

    public void OnDrag(PointerEventData eventData) => eventData.eligibleForClick = false;

    internal bool ConsumeClick()
    {
        bool value = clicked;
        clicked = false;
        return value;
    }

    private TutorialGuide guide;
    private TutorialSpotlight spotlight;
    private CanvasGroup group;
    private RectTransform card;
    private TextMeshProUGUI title, body, counter;
    private TutorialGuide.Step shown, pending;
    private int number, total;
    private RectTransform first, second;
    private float visibility;
    private Vector2 lastSize, lastAnchor, lastOffset;

    internal bool CanConfirm(TutorialGuide.Step step) => step == shown && step == pending && visibility >= 1f;

    internal static TutorialOverlay Create(Scene scene, TutorialGuide book)
    {
        var root = new GameObject("教学", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(root, scene);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var view = root.AddComponent<TutorialOverlay>();
        view.Build(book);
        return view;
    }

    private void Build(TutorialGuide book)
    {
        guide = book;
        group = GetComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;
        group.alpha = 0;
        var mask = Node("聚焦与路径", transform);
        mask.anchorMin = Vector2.zero;
        mask.anchorMax = Vector2.one;
        mask.sizeDelta = Vector2.zero;
        spotlight = mask.gameObject.AddComponent<TutorialSpotlight>();
        spotlight.raycastTarget = false;
        spotlight.Setup(book);

        card = Node("文字", transform);
        // 用叙事 Splash 的两笔重叠区承载正文，保留原图的飞白边缘。
        Ink(new Vector2(-0.34f, -0.76f), new Vector2(1.16f, 1.57f), 0.96f);
        Ink(new Vector2(-0.19f, -0.45f), new Vector2(1.34f, 1.61f), 0.87f);
        title = Label("标题", 40, new Color32(255, 247, 232, 255));
        body = Label("正文", 34, new Color32(246, 241, 230, 255));
        body.enableWordWrapping = true;
        body.lineSpacing = 7;
        body.fontSizeMin = 23;
        body.fontSizeMax = 34;
        body.enableAutoSizing = true;
        counter = Label("步骤", 24, new Color32(170, 170, 170, 255));
    }

    private void Ink(Vector2 min, Vector2 max, float alpha)
    {
        var rect = Node("墨痕", card);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = guide.ink;
        image.color = new Color(0, 0, 0, alpha);
        image.raycastTarget = false;
    }

    private static RectTransform Node(string label, Transform parent)
    {
        var rect = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private TextMeshProUGUI Label(string label, float size, Color color)
    {
        var rect = Node(label, card);
        rect.anchorMin = rect.pivot = Vector2.up;
        rect.anchorMax = Vector2.one;
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (guide.font != null) text.font = guide.font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Left;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    private static void Row(TMP_Text text, float top, float height)
    {
        text.rectTransform.anchoredPosition = new Vector2(0, -top);
        text.rectTransform.sizeDelta = new Vector2(0, height);
    }

    private void Layout()
    {
        var screen = ((RectTransform)transform).rect.size;
        if (screen == lastSize && shown.anchor == lastAnchor && shown.offset == lastOffset) return;
        lastAnchor = shown.anchor;
        lastOffset = shown.offset;
        lastSize = screen;
        float maxWidth = Mathf.Min(920f, screen.x * 0.72f);
        float width = Mathf.Min(maxWidth, Mathf.Max(580f, body.GetPreferredValues(body.text).x + 18f));
        float height = Mathf.Clamp(body.GetPreferredValues(body.text, width, Mathf.Infinity).y + 6f,
            46f, Mathf.Max(90f, screen.y * 0.38f));
        Row(title, 0, 54);
        Row(body, 60, height);
        Row(counter, 70 + height, 33);
        Vector2 size = new Vector2(width, 103 + height);
        card.sizeDelta = size;
        var anchor = new Vector2(Mathf.Clamp01(shown.anchor.x), Mathf.Clamp01(shown.anchor.y));
        card.anchorMin = card.anchorMax = card.pivot = anchor;
        // 锚点和对齐点相同，切到角落时文字仍留在屏内。
        Vector2 room = Vector2.Max(Vector2.zero, screen - size);
        Vector2 origin = Vector2.Scale(room, anchor);
        Vector2 target = origin + shown.offset;
        Vector2 margin = Vector2.Min(room * 0.5f, new Vector2(32, 32));
        card.anchoredPosition = Vector2.Min(Vector2.Max(margin, target), room - margin) - origin;
    }

    internal void Show(TutorialGuide.Step page, int step, int count, RectTransform a, RectTransform b, bool captureClick)
    {
        if (pending != page) clicked = false;
        group.blocksRaycasts = spotlight.raycastTarget = captureClick;
        pending = page;
        number = step;
        total = count;
        first = a;
        second = b;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (shown == null) SwapPage();
        if (shown == pending)
        {
            Layout();
            spotlight.UpdateFocus(first, second, shown.focus == TutorialGuide.Focus.DragToMain, shown.dim, guide);
        }
    }

    internal void Hide()
    {
        group.blocksRaycasts = spotlight.raycastTarget = clicked = false;
        pending = null;
    }

    private void SwapPage()
    {
        shown = pending;
        if (shown == null)
        {
            gameObject.SetActive(false);
            return;
        }
        title.text = shown.title;
        body.text = shown.text;
        counter.text = $"{number:00} / {total:00}";
        lastSize = Vector2.zero;
    }

    // 旧页及其高亮一起淡出，透明后才替换文案、锚点与亮区。连续请求只呈现最新目标。
    private void Update() => AdvanceFade(Time.unscaledDeltaTime);

    private void AdvanceFade(float dt)
    {
        bool entering = pending != null && pending == shown;
        float duration = entering ? guide.fadeIn : guide.fadeOut;
        visibility = Mathf.MoveTowards(visibility, entering ? 1f : 0f, dt / Mathf.Max(0.01f, duration));
        group.alpha = Mathf.SmoothStep(0f, 1f, visibility);
        if (!entering && visibility <= 0f) SwapPage();
    }
}

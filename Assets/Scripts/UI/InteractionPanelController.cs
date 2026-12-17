using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionPanelController : MonoBehaviour
{
    public static InteractionPanelController Instance { get; private set; }

    [SerializeField] private GameObject panelRoot;
    [SerializeField, InspectorName("叙事动效 · 全局配置")] private NarrativeStyle style;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private List<GameObject> fixedContent;
    [SerializeField] private GameObject detailContent;
    [SerializeField] private TMP_Text detailText;
    public CanvasAudio canvasAudio;

    private InteractionPanelTrigger activeTrigger;
    private bool reading, closing;
    private int visibleCharacters;
    private float elapsed, closeTime, closeAlpha;
    private CanvasGroup page;
    private RawImage rays;
    private Material material;
    private Vector3 baseScale;
    private static readonly int Geometry = Shader.PropertyToID("_Geometry");
    private static readonly int Layers = Shader.PropertyToID("_Layers");
    private static readonly int Motion = Shader.PropertyToID("_Motion");
    private static readonly int Center = Shader.PropertyToID("_Center");

    public bool IsOpen => panelRoot != null && panelRoot.activeInHierarchy;
    public bool IsShowingDetail => reading && IsOpen;

    private void Reset()
    {
        panelRoot = gameObject;
        backgroundImage = GetComponentInChildren<Image>(true);
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        if (panelRoot == null) panelRoot = gameObject;
        if (!reading && activeTrigger == null) panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (!reading && activeTrigger == null && panelRoot != null) panelRoot.SetActive(false);
    }

    private void OnDisable()
    {
        reading = closing = false;
        activeTrigger = null;
        GameInput.SetModal(this, false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (material != null) Destroy(material);
    }

    public void ShowFixed(InteractionPanelTrigger trigger)
    {
        if (reading) return;
        activeTrigger = trigger;
        if (backgroundImage != null) backgroundImage.enabled = false;
        ShowContent(false);
    }

    private void ShowContent(bool detail)
    {
        if (fixedContent != null)
            foreach (var part in fixedContent)
                if (part != null) part.SetActive(!detail);
        if (detailContent != null) detailContent.SetActive(detail);
        panelRoot.SetActive(true);
    }

    public void ShowDetail(InteractionPanelTrigger trigger, Sprite background, string bodyText)
    {
        if (reading || panelRoot == null || detailContent == null) return;
        activeTrigger = trigger;
        reading = true;
        visibleCharacters = 0;
        closing = false;
        elapsed = 0;
        GameInput.ConsumeInteract();
        if (detailText != null) detailText.text = bodyText;
        if (backgroundImage != null)
        {
            backgroundImage.sprite = background;
            backgroundImage.enabled = background != null;
            backgroundImage.preserveAspect = true;
        }
        PreparePage();
        ShowContent(true);
        if (!isActiveAndEnabled) { Hide(); return; }
        GameInput.SetModal(this, true);
        Animate();
        if (canvasAudio != null) canvasAudio.showNarrative();
    }

    private void PreparePage()
    {
        if (page != null) return;
        if (!detailContent.TryGetComponent(out page)) page = detailContent.AddComponent<CanvasGroup>();
        if (backgroundImage == null) return;
        var sign = backgroundImage.rectTransform;
        baseScale = sign.localScale;
        if (style == null || style.rays == null) return;

        // 与标识同中心，在标识和正文之下。独立尺寸避免竖版精灵压扁光束。
        var go = new GameObject("叙事背光", typeof(RectTransform), typeof(RawImage));
        go.layer = sign.gameObject.layer;
        rays = go.GetComponent<RawImage>();
        rays.raycastTarget = false;
        var rect = rays.rectTransform;
        rect.SetParent(sign.parent, false);
        rect.SetSiblingIndex(sign.GetSiblingIndex());
        rect.anchorMin = sign.anchorMin;
        rect.anchorMax = sign.anchorMax;
        rect.pivot = sign.pivot;
        rect.anchoredPosition = sign.anchoredPosition;
        rect.sizeDelta = sign.sizeDelta;
        material = new Material(style.rays) { hideFlags = HideFlags.HideAndDontSave };
        rays.material = material;
    }

    private void Update()
    {
        if (!reading) return;
        if (!IsOpen || !detailContent.activeInHierarchy) { Hide(); return; }
        if (PausePanelController.IsPaused || CartoonPanelController.IsPlaying) return;
        if (!closing && detailText && detailText.maxVisibleCharacters != visibleCharacters)
        {
            int count = detailText.maxVisibleCharacters;
            if (count > visibleCharacters && count > 0 && count <= detailText.textInfo.characterCount &&
                char.IsLetterOrDigit(detailText.textInfo.characterInfo[count - 1].character))
                SVAudio.Play(SVCue.Type);
            visibleCharacters = count;
        }
        if (!closing && GameInput.InteractPressed && !PickupUIController.BlocksPauseEscape)
        {
            GameInput.ConsumeInteract();
            closing = true;
            closeTime = 0;
            closeAlpha = page.alpha;
        }
        if (closing)
        {
            closeTime += Time.unscaledDeltaTime;
            if (style == null || closeTime >= style.dismiss) { Hide(); return; }
        }
        elapsed += Time.unscaledDeltaTime;
        Animate();
    }

    private static float Progress(float t, float duration) =>
        t < 0 ? 0 : duration <= 0 ? 1 : Mathf.Clamp01(t / duration);

    private void Animate()
    {
        if (style == null) { page.alpha = 1; return; }
        page.alpha = closing ? Mathf.SmoothStep(closeAlpha, 0, Progress(closeTime, style.dismiss))
            : Mathf.SmoothStep(0, 1, Progress(elapsed, style.reveal));
        if (rays != null) rays.enabled = backgroundImage != null && backgroundImage.enabled;
        if (backgroundImage == null || !backgroundImage.enabled) return;

        float t = elapsed - style.delay;
        float remaining = 1 - Progress(t, style.grow);
        float scale = Mathf.Lerp(style.size, style.from, remaining * remaining * remaining);
        backgroundImage.rectTransform.localScale = baseScale * scale;
        Color ink = backgroundImage.color;
        ink.a = Mathf.SmoothStep(0, style.opacity, Progress(t, style.fade));
        backgroundImage.color = ink;

        if (rays == null) return;
        Color light = style.tint;
        light.a *= style.intensity * Mathf.SmoothStep(0, 1, Progress(t, style.lightFade));
        rays.color = light;
        Rect rect = rays.rectTransform.rect;
        material.SetVector(Geometry, new Vector4(rect.width / Mathf.Max(1, rect.height),
            style.inner, Mathf.Max(style.inner + .01f, style.outer), style.feather));
        material.SetVector(Center, new Vector4(style.offset.x, style.offset.y, 0, 0));
        material.SetVector(Layers, new Vector4(style.bands, style.threads, style.width, style.mix));
        material.SetVector(Motion, new Vector4(elapsed * style.drift / 360, elapsed * style.counter / 360,
            elapsed * Mathf.PI * 2 / Mathf.Max(.1f, style.period), style.breath));
    }

    public bool IsDetailOpenFor(InteractionPanelTrigger trigger) => activeTrigger == trigger && IsShowingDetail;

    public void HideFromTrigger(InteractionPanelTrigger trigger)
    {
        // 触发区只管理靠近提示，正文（包括退场动画）由面板自行关闭。
        if (!reading && activeTrigger == trigger) Hide();
    }

    public void Hide()
    {
        bool wasReading = reading;
        activeTrigger = null;
        reading = closing = false;
        GameInput.SetModal(this, false);
        if (panelRoot != null) panelRoot.SetActive(false);
        if (wasReading && canvasAudio != null) canvasAudio.closeNarrative();
    }
}

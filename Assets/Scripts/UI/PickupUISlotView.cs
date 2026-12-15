using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

public class PickupUISlotView : MonoBehaviour,
    IPointerClickHandler, IPointerDownHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    public enum SlotRole
    {
        Unlock,
        Equipped
    }

    [Header("显示")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Sprite emptySprite;
    [SerializeField] private GameObject highlight;
    [SerializeField] private float hoverScale = 1.08f;

    [Header("磁吸 / 悬停增强")]
    [Tooltip("拖拽时图标压在装备槽上，目标槽的放大倍数。")]
    [SerializeField] private float dropTargetScale = 1.15f;
    [Tooltip("悬停或被磁吸时图标向上抬起的像素，作用于 iconImage，不影响布局。")]
    [SerializeField] private float hoverLift = 6f;
    [Tooltip("拾取解锁时图标淡入弹出的时长（秒）。")]
    [SerializeField] private float appearDuration = 0.25f;

    [Header("点击音效")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private List<AudioClip> clickSFXList = new List<AudioClip>();

    private PickupUIController owner;
    private SlotRole role;
    private PickupUIController.PickupUiEntry item;
    public Sprite DisplayedIcon => iconImage != null ? iconImage.sprite : null;
    private int equippedIndex = -1;
    private Vector3 baseScale = Vector3.one;
    private bool initialized;
    private bool dragAttempted;
    private bool hasBaseScale;
    private bool selected;
    private bool wasDragging;
    private bool hovering;
    private bool isDropTarget;
    private Vector2 baseIconPos;
    private bool hasBaseIconPos;
    private Coroutine appearRoutine;

    private void Awake()
    {
        if (iconImage == null)
        {
            iconImage = GetComponent<Image>();
        }
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        CacheBaseScale();
        CacheBaseIconPos();
        EnsureRaycastTarget();
        SetHighlight(false);
    }

    public void SetSelected(bool value)
    {
        selected = value;
        ApplyVisual();
    }

    public void SetIconVisualVisible(bool visible)
    {
        if (iconImage == null)
        {
            return;
        }

        Color color = iconImage.color;
        color.a = visible && iconImage.sprite != null ? 1f : 0f;
        iconImage.color = color;
    }

    public Vector2 GetIconSize()
    {
        if (iconImage != null)
        {
            return iconImage.rectTransform.rect.size;
        }

        if (transform is RectTransform rectTransform)
        {
            return rectTransform.rect.size;
        }

        return new Vector2(64f, 64f);
    }

    public void InitializeUnlockSlot(PickupUIController controller, PickupUIController.PickupUiEntry entry, Sprite icon)
    {
        owner = controller;
        role = SlotRole.Unlock;
        item = entry;
        equippedIndex = -1;
        initialized = true;
        selected = false;
        hovering = false;
        isDropTarget = false;

        CacheBaseScale();
        CacheBaseIconPos();
        EnsureRaycastTarget();
        SetIcon(icon);

        ApplyVisual();
    }

    public void InitializeEquippedSlot(PickupUIController controller, int index)
    {
        owner = controller;
        role = SlotRole.Equipped;
        equippedIndex = index;
        initialized = true;
        item = null;
        selected = false;
        hovering = false;
        isDropTarget = false;

        CacheBaseScale();
        CacheBaseIconPos();
        EnsureRaycastTarget();
        ClearIcon();
        ApplyVisual();
    }

    public void SetItem(PickupUIController.PickupUiEntry entry, Sprite icon)
    {
        item = entry;
        SetIcon(icon);
    }

    public void ClearIcon()
    {
        item = null;

        if (iconImage != null)
        {
            iconImage.sprite = emptySprite;
            iconImage.enabled = true;
            Color color = iconImage.color;
            color.a = emptySprite != null ? 1f : 0f;
            iconImage.color = color;
        }

        ApplyVisual();
    }

    // ── 拖动接口 ──

    private bool HasInteractiveItem => !GameInput.UIOnly && initialized && owner != null && item != null &&
        owner.IsUnlocked(item.id) && (role == SlotRole.Unlock || owner.IsEquippedSlotUnlocked(equippedIndex));

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        dragAttempted = false;
        wasDragging = false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        // 超过 EventSystem 的拖拽阈值就消费单击，即使这次装配被拒绝或触发了模仿选择。
        eventData.eligibleForClick = false;
        dragAttempted = true;
        if (!HasInteractiveItem) return;
        var sourcePos = GetIconScreenPosition();
        wasDragging = role == SlotRole.Unlock
            ? owner.BeginDragFromUnlockSlot(item.id, sourcePos)
            : owner.BeginDragFromEquippedSlot(equippedIndex, sourcePos);
        if (wasDragging) PlayClickSfx();
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 拖动跟随由 PickupUIController.UpdateDrag 处理
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!initialized || owner == null || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (wasDragging)
        {
            owner.EndDrag(eventData.position);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || dragAttempted ||
            eventData.dragging || !HasInteractiveItem) return;
        owner.ClickIcon(item, role);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!HasInteractiveItem) return;
        SVAudio.Play(SVCue.Hover);
        hovering = true;
        ApplyVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        ApplyVisual();
    }

    // ── 内部方法 ──

    private Vector3 GetIconScreenPosition()
    {
        if (iconImage != null && iconImage.rectTransform != null)
        {
            Vector3[] corners = new Vector3[4];
            iconImage.rectTransform.GetWorldCorners(corners);
            return (corners[0] + corners[2]) * 0.5f;
        }

        return transform.position;
    }

    private void SetIcon(Sprite icon)
    {
        if (iconImage == null)
        {
            return;
        }

        iconImage.sprite = icon;
        iconImage.enabled = true;
        Color color = iconImage.color;
        color.a = icon != null ? 1f : 0f;
        iconImage.color = color;
    }

    private void EnsureRaycastTarget()
    {
        if (iconImage != null)
        {
            iconImage.raycastTarget = true;
        }
    }

    private void CacheBaseScale()
    {
        if (hasBaseScale)
        {
            return;
        }

        baseScale = transform.localScale;
        hasBaseScale = true;
    }

    private void SetHighlight(bool visible)
    {
        if (highlight != null)
        {
            highlight.SetActive(visible);
        }
    }

    // 拖拽磁吸：controller 检测到浮动图标压在本槽上时调用，切换磁吸高亮。
    public void SetDropTarget(bool value)
    {
        isDropTarget = value;
        ApplyVisual();
    }

    // 拾取解锁后由 controller 调用，图标原地淡入 + 弹出。
    public void PlayUnlockAppearAnimation()
    {
        if (iconImage == null || appearDuration <= 0f)
        {
            return;
        }

        if (appearRoutine != null)
        {
            StopCoroutine(appearRoutine);
        }

        appearRoutine = StartCoroutine(AppearRoutine());
    }

    private IEnumerator AppearRoutine()
    {
        CacheBaseIconPos();

        Color color = iconImage.color;
        float elapsed = 0f;

        while (elapsed < appearDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / appearDuration);

            // alpha 线性淡入
            color.a = p;
            iconImage.color = color;

            // scale：从 0.6 -> 1.0，带轻微 overshoot（先冲到 ~1.08 再回落）
            float overshoot = Mathf.Sin(p * Mathf.PI) * 0.08f;
            transform.localScale = baseScale * (0.6f + 0.4f * p + overshoot);

            yield return null;
        }

        // 精确落点
        color.a = 1f;
        iconImage.color = color;
        appearRoutine = null;
        ApplyVisual();
    }

    // 统一视觉状态：缩放（磁吸 > 悬停/选中 > 默认）+ 图标上浮 + 高亮。
    private void ApplyVisual()
    {
        float scaleMul = 1f;
        if (isDropTarget)
        {
            scaleMul = dropTargetScale;
        }
        else if (hovering || selected)
        {
            scaleMul = hoverScale;
        }

        transform.localScale = baseScale * scaleMul;

        if (iconImage != null && iconImage.rectTransform != null && hasBaseIconPos)
        {
            bool lift = hovering || isDropTarget;
            iconImage.rectTransform.anchoredPosition = baseIconPos + (lift ? Vector2.up * hoverLift : Vector2.zero);
        }

        SetHighlight(hovering || selected || isDropTarget);
    }

    private void CacheBaseIconPos()
    {
        if (hasBaseIconPos || iconImage == null || iconImage.rectTransform == null)
        {
            return;
        }

        baseIconPos = iconImage.rectTransform.anchoredPosition;
        hasBaseIconPos = true;
    }

    private void PlayClickSfx()
    {
        if (audioSource == null)
        {
            return;
        }

        if (clickSFXList == null || clickSFXList.Count == 0)
        {
            return;
        }

        AudioClip clip = clickSFXList[Random.Range(0, clickSFXList.Count)];
        if (clip == null)
        {
            return;
        }

        SVAudio.Clip(clip, SVBus.Interface);
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>只在详情展开时拦截全屏点击，避免关闭操作同时点到背后的技能或按钮。</summary>
public sealed class SkillDetailDismissLayer : MonoBehaviour, IPointerClickHandler
{
    private PickupUIController owner;

    public static SkillDetailDismissLayer Create(PickupUIController controller, Canvas canvas)
    {
        var layer = new GameObject("SkillDetailDismissLayer", typeof(RectTransform), typeof(Image));
        layer.layer = canvas.gameObject.layer;
        var rect = (RectTransform)layer.transform;
        rect.SetParent(canvas.rootCanvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = layer.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        var dismiss = layer.AddComponent<SkillDetailDismissLayer>();
        dismiss.owner = controller;
        return dismiss;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        eventData.Use();
        owner.HideDetailPanel();
    }
}

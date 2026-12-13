using System.Collections;
using UnityEngine;

[RequireComponent(typeof(InteractionPanelTrigger))]
public class AutoOpenInteractionPanel : MonoBehaviour
{
    private InteractionPanelTrigger trigger;
    private bool opened, waiting;

    private void Awake() => trigger = GetComponent<InteractionPanelTrigger>();

    private IEnumerator OnTriggerEnter(Collider other)
    {
        if (opened || waiting || trigger.IsTutorial || other.GetComponentInParent<PlayerCC>() == null)
            yield break;
        waiting = true;
        // 等同一个物理步中的提示注册完成。离开区域后不再弹出。
        yield return null;
        while (trigger.InRange && (GameInput.UIOnly || PickupUIController.BlocksPauseEscape))
        {
            var panel = InteractionPanelController.Instance;
            if (panel != null && panel.IsDetailOpenFor(trigger)) { opened = true; waiting = false; yield break; }
            yield return null;
        }
        opened = trigger.TryRead();
        waiting = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        waiting = false;
    }
}

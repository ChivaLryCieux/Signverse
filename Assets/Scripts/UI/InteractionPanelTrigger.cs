using UnityEngine;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Collider))]
public class InteractionPanelTrigger : MonoBehaviour
{
    [Header("Panel 内容")]
    [SerializeField] private Sprite background;
    [SerializeField] [TextArea(3, 8)] private string bodyText;

    [Header("Panel 控制器")]
    [SerializeField] private InteractionPanelController panelController;
    [SerializeField, InspectorName("离开时收起靠近提示"), Tooltip("仅影响提示。已打开的正文离开范围后仍可按 E 关闭。")]
    private bool hidePanelOnExit = true;

    private GameObject extraObject;

    [SerializeField, Tooltip("留空仍为普通叙事。教学由父节点的 TutorialDirector 按此 ID 查表。")]
    private string tutorialKey;
    private TutorialDirector director;
    private PlayerCC visitor;
    private bool promptHidden;
    private bool playerInRange;
    internal bool InRange => playerInRange;

    internal bool IsTutorial => director != null && director.Lookup(tutorialKey) != null;

    private void ShowPrompt()
    {
        if (panelController != null && panelController.IsShowingDetail)
        {
            // 阅读中进入另一个区域时，连同提示底图一起延后。
            promptHidden = true;
            return;
        }
        promptHidden = false;
        if (panelController != null) panelController.ShowFixed(this);
        extraObject = GetRecordBG();
        if (extraObject != null) extraObject.SetActive(true);
    }

    private void HidePrompt()
    {
        promptHidden = true;
        if (panelController != null) panelController.HideFromTrigger(this);
        if (extraObject != null) extraObject.SetActive(false);
    }

    private GameObject GetRecordBG()
    {
        if (RecordBG.Instance != null)
        {
            return RecordBG.Instance.gameObject;
        }

        RecordBG record = FindObjectOfType<RecordBG>();
        return record != null ? record.gameObject : null;
    }


    private void Reset()
    {
        Collider triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;
    }

    private void OnValidate()
    {
        Collider triggerCollider = GetComponent<Collider>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void Awake()
    {
        ResolvePanelController();
        if (!string.IsNullOrEmpty(tutorialKey)) director = GetComponentInParent<TutorialDirector>();
    }

    private void Update()
    {
        if (!playerInRange) return;
        if (IsTutorial)
        {
            if (!director.Lookup(tutorialKey).UsesMarker) return;
            if (promptHidden && !director.IsRunning && (panelController == null || !panelController.IsOpen))
                ShowPrompt();
            if (GameInput.WorldInteractPressed() && director.Visit(tutorialKey, visitor, true))
            {
                GameInput.ConsumeInteract();
                HidePrompt();
            }
            return;
        }

        if (promptHidden && panelController != null && !panelController.IsOpen) ShowPrompt();
        if (GameInput.WorldInteractPressed()) TryRead();
    }

    // 自动打开与按 E 共用入口。正文期间只由面板接收关闭操作。
    internal bool TryRead()
    {
        if (!playerInRange || IsTutorial || GameInput.UIOnly || PickupUIController.BlocksPauseEscape)
            return false;
        ResolvePanelController();
        if (panelController == null) return false;
        panelController.ShowDetail(this, background, bodyText);
        if (!panelController.IsDetailOpenFor(this)) return false;
        if (extraObject != null) extraObject.SetActive(false);
        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        var actor = other.GetComponentInParent<PlayerCC>();
        if (actor == null) return;

        if (IsTutorial && !director.Lookup(tutorialKey).UsesMarker)
        {
            director.EnterZone(tutorialKey, actor);
            return;
        }
        playerInRange = true;
        ResolvePanelController();
        if (IsTutorial)
        {
            visitor = actor;
            if (director.IsRunning || director.Visit(tutorialKey, visitor, false)) HidePrompt();
            else ShowPrompt();
            return;
        }

        if (panelController == null)
        {
            Debug.LogWarning("InteractionPanelTrigger 没有找到 InteractionPanelController，无法显示 Panel。", this);
            return;
        }

        ShowPrompt();
    }

    private void OnDisable()
    {
        if (playerInRange) ForceExit();
    }

    private void OnTriggerExit(Collider other)
    {
        if (playerInRange && other.GetComponentInParent<PlayerCC>() != null) ForceExit();
    }

    public void ForceExit()
    {
        playerInRange = false;

        if (hidePanelOnExit && panelController != null)
        {
            panelController.HideFromTrigger(this);
        }

        extraObject = GetRecordBG();

        if (extraObject != null)
        {
            extraObject.SetActive(false);
        }
    }

    private void ResolvePanelController()
    {
        if (panelController != null)
        {
            return;
        }

        panelController = InteractionPanelController.Instance;

        if (panelController == null)
        {
            panelController = FindObjectOfType<InteractionPanelController>();
        }
    }
}

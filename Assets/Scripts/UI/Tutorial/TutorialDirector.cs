using System.Collections.Generic;
using UnityEngine;

// 问号、剧情信号或关卡脚本只提交教学 ID。所有步骤的推进、关闭和输入都归本关所有。
[DefaultExecutionOrder(500)]
public sealed class TutorialDirector : MonoBehaviour
{
    [SerializeField, InspectorName("本关教学手册")] private TutorialGuide guide;
    private readonly HashSet<string> visited = new HashSet<string>();
    private TutorialGuide.Lesson lesson;
    private readonly Queue<(TutorialGuide.Lesson lesson, PlayerCC player)> pendingLessons =
        new Queue<(TutorialGuide.Lesson, PlayerCC)>();
    private PlayerCC player;
    private TutorialOverlay overlay;
    private int index, jumpCount, enteredFrame;
    private float startX;
    internal TutorialGuide Guide => guide;
    public bool IsRunning => lesson != null;
    public string CurrentKey => lesson?.key;

    internal void EnterZone(string key, PlayerCC actor)
    {
        var entry = Lookup(key);
        if (entry == null || actor == null || actor.IsDead ||
            TutorialRules.StartFor(key) != TutorialRules.Entry.FirstZone ||
            (SaveManager.Instance != null && SaveManager.Instance.HasCompletedTutorial(key)) ||
            !visited.Add(key)) return;

        // 按教学 ID 去重。即使刚好正在教学或多碰撞体同时进入也只入队一次。
        pendingLessons.Enqueue((entry, actor));
    }
    public int CurrentStep => IsRunning ? index + 1 : 0;

    private TutorialGuide.Lesson opening;
    private TutorialGuide.Lesson surface;

    // 世界交互在 Update 读取，教学在 LateUpdate 确认。说明页占用 E，防止同时拾取或进门。
    internal static bool AwaitingConfirmation
    {
        get
        {
            var hud = PickupUIController.Instance;
            var active = hud != null ? hud.ActiveTutorial : null;
            return active != null && active.IsRunning &&
                TutorialRules.EndFor(active.CurrentKey, active.index) == TutorialRules.End.Confirm;
        }
    }

    private void Awake()
    {
        // sceneLoaded 会在 Start 前清除 PendingMode，需在 Awake 识别继续游戏。
        if (SaveManager.Instance != null && SaveManager.Instance.PendingMode == SaveManager.LoadMode.Continue) return;
        if (guide == null || guide.lessons == null) return;
        foreach (var entry in guide.lessons)
        {
            if (entry == null || TutorialRules.StartFor(entry.key) != TutorialRules.Entry.Opening ||
                entry.steps == null || entry.steps.Length == 0) continue;
            opening = entry;
            break;
        }
    }

    private void Start()
    {
        TryStartOpening();
        if (guide == null || guide.lessons == null) return;
        foreach (var entry in guide.lessons)
        {
            if (entry == null || TutorialRules.StartFor(entry.key) != TutorialRules.Entry.FirstRestrictedSurface ||
                entry.steps == null || entry.steps.Length == 0) continue;
            if (SaveManager.Instance == null || !SaveManager.Instance.HasCompletedTutorial(entry.key))
                surface = entry;
            break;
        }
    }

    private void CheckRestrictedSurface()
    {
        if (player == null) player = FindObjectOfType<PlayerCC>();
        if (player == null || player.gameObject.scene != gameObject.scene ||
            PausePanelController.IsPaused || CartoonPanelController.IsPlaying ||
            !player.IsStandingOnRestrictedSurface()) return;

        // 第一次踩上时就记录，其他教学结束后接续。只有确认关闭才写入存档。
        pendingLessons.Enqueue((surface, player));
        surface = null;
    }

    private void TryStartOpening()
    {
        if (opening == null || IsRunning) return;
        var hud = PickupUIController.Instance;
        if (hud == null) return;
        var actor = FindObjectOfType<PlayerCC>();
        if (actor == null) return;

        // 移动拾取物已停用。开局仅补齐背包标识，保留现有装备。
        var entry = opening;
        opening = null;
        if (!hud.IsUnlocked(TutorialRules.MoveItem)) hud.Unlock(TutorialRules.MoveItem);
        StartLesson(entry, actor);
    }

    internal TutorialGuide.Lesson Lookup(string key) =>
        isActiveAndEnabled && guide != null ? guide.Find(key) : null;

    internal bool Visit(string key, PlayerCC visitor, bool interact)
    {
        var entry = Lookup(key);
        if (IsRunning || entry == null || !entry.UsesMarker || visitor == null) return false;
        if (!interact) return false;
        StartLesson(entry, visitor);
        return true;
    }

    // 可直接接 UnityEvent<string>，也可用固定字符串参数从 Timeline 信号调用。
    public void BeginLesson(string key)
    {
        var entry = Lookup(key);
        if (entry == null || IsRunning || TutorialRules.StartFor(key) != TutorialRules.Entry.Interact) return;
        StartLesson(entry, player != null ? player : FindObjectOfType<PlayerCC>());
    }

    private void OnEnable() => PickupCollectible.FirstCollected += OnFirstCollected;

    private void OnFirstCollected(PickupCollectible source, PlayerCC collector)
    {
        if (guide == null || guide.lessons == null || source.gameObject.scene != gameObject.scene) return;
        foreach (var entry in guide.lessons)
        {
            if (entry == null || !TutorialRules.MatchesPickup(entry.key, source.ItemId) ||
                (SaveManager.Instance != null && SaveManager.Instance.HasSeenTutorial(entry.key)) ||
                entry.steps == null || entry.steps.Length == 0 ||
                !visited.Add(entry.key)) continue;
            // 其他教学尚未完成时保留这次不可重复的拾取，绝不替换正在进行的步骤。
            if (IsRunning) pendingLessons.Enqueue((entry, collector));
            else StartLesson(entry, collector);
        }
    }

    private void StartLesson(TutorialGuide.Lesson entry, PlayerCC actor)
    {
        player = actor != null ? actor : FindObjectOfType<PlayerCC>();
        if (entry == opening) opening = null;
        lesson = entry;
        SaveManager.Instance?.RecordTutorial(entry.key);
        EnterStep(0);
    }

    private bool pendingSound;
    private void EnterStep(int next)
    {
        if (next >= lesson.steps.Length)
        {
            SVAudio.Play(SVCue.TutorialComplete);
            CloseLesson();
            return;
        }
        pendingSound = true;
        index = next;
        enteredFrame = Time.frameCount;
        jumpCount = player != null ? player.GroundJumpCount : 0;
        startX = player != null ? player.GetControlTransform().position.x : 0f;
    }

    private void CloseLesson()
    {
        if (SVAudio.Instance) SVAudio.Instance.Teaching = false;
        lesson = null;
        var hud = PickupUIController.Instance;
        if (hud != null && hud.ActiveTutorial == this) hud.ActiveTutorial = null;
        if (overlay != null) overlay.Hide();
    }

    private void OnDisable()
    {
        PickupCollectible.FirstCollected -= OnFirstCollected;
        visited.RemoveWhere(key => TutorialRules.StartFor(key) == TutorialRules.Entry.FirstZone);
        pendingLessons.Clear();
        CloseLesson();
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
    }

    private void LateUpdate()
    {
        if (opening != null) TryStartOpening();
        if (surface != null) CheckRestrictedSurface();
        if (!IsRunning && pendingLessons.Count > 0)
        {
            var next = pendingLessons.Dequeue();
            StartLesson(next.lesson, next.player);
        }
        if (!IsRunning) return;
        var hud = PickupUIController.Instance;
        if (guide == null || player == null || index >= lesson.steps.Length)
        {
            CloseLesson();
            return;
        }
        if (hud != null && hud.ActiveTutorial != this)
        {
            hud.ActiveTutorial = this;
            if (!hud.IsHudVisible) hud.SetHudVisibility(true);
        }
        bool detail = hud != null && hud.DetailOpen;
        bool suspended = player.IsDead || CartoonPanelController.IsPlaying || PausePanelController.IsPaused ||
            (InteractionPanelController.Instance != null && InteractionPanelController.Instance.IsShowingDetail) ||
            (hud != null && (hud.ChoosingMimic || !hud.IsHudVisible));
        if (SVAudio.Instance) SVAudio.Instance.Teaching = !suspended && !detail;
        if (suspended || detail)
        {
            if (overlay != null) overlay.Hide();
            return;
        }

        bool confirm = overlay != null && overlay.CanConfirm(lesson.steps[index]) &&
            (overlay.ConsumeClick() || GameInput.InteractPressed);
        // 读档或提前配装时跳过已满足的状态。一次确认不能连续穿过两页。
        while (IsRunning && Satisfied(hud, confirm && enteredFrame != Time.frameCount))
        {
            if (index == lesson.steps.Length - 1 && SaveManager.Instance != null)
            {
                var entry = TutorialRules.StartFor(lesson.key);
                if (entry == TutorialRules.Entry.FirstRestrictedSurface || entry == TutorialRules.Entry.FirstZone)
                    SaveManager.Instance.CompleteTutorial(lesson.key, player);
            }
            EnterStep(index + 1);
            confirm = false;
        }
        if (!IsRunning) return;

        if (overlay == null) overlay = TutorialOverlay.Create(gameObject.scene, guide);
        var step = lesson.steps[index];
        ResolveFocus(step, hud, out var a, out var b);
        if (pendingSound)
        {
            pendingSound = false;
            SVAudio.Play(index == 0 ? SVCue.TutorialOpen : SVCue.TutorialStep);
            if (step.focus == TutorialGuide.Focus.DragToMain && a != null && b != null) SVAudio.Play(SVCue.Arrow);
        }
        overlay.Show(step, index + 1, lesson.steps.Length, a, b,
            TutorialRules.EndFor(lesson.key, index) == TutorialRules.End.Confirm);
    }

    // 仅由 HUD 在标识单击确实打开详情后调用。已打开的面板或脚本打开的面板不算单击。
    internal void OnIconDetailOpened()
    {
        if (IsRunning && TutorialRules.EndFor(lesson.key, index) == TutorialRules.End.OpenDetail)
            EnterStep(index + 1);
    }

    private bool Satisfied(PickupUIController hud, bool confirm)
    {
        var end = TutorialRules.EndFor(lesson.key, index);
        switch (end)
        {
            case TutorialRules.End.Confirm: return confirm;
            case TutorialRules.End.EquipMove:
            case TutorialRules.End.EquipJump:
                var item = end == TutorialRules.End.EquipMove ? TutorialRules.MoveItem : TutorialRules.JumpItem;
                int n = hud != null ? hud.EquippedSlotNumber(item) : 0;
                return n == 1 || n == 2 || n == 4;
            case TutorialRules.End.Walk:
                return player.isGrounded && Mathf.Abs(player.GetMoveInput().x) > 0.01f &&
                    Mathf.Abs(player.GetControlTransform().position.x - startX) >= TutorialRules.WalkDistance;
            case TutorialRules.End.GroundJump: return player.GroundJumpCount != jumpCount;
            default: return false;
        }
    }

    private static void ResolveFocus(TutorialGuide.Step step, PickupUIController hud,
        out RectTransform a, out RectTransform b)
    {
        a = b = null;
        if (hud == null) return;
        switch (step.focus)
        {
            case TutorialGuide.Focus.DragToMain:
                a = hud.ItemRect(step.item);
                b = hud.SlotRect(hud.SuggestedMainSlot());
                break;
            case TutorialGuide.Focus.Equipment: a = hud.SlotRect(1); b = hud.SlotRect(5); break;
            case TutorialGuide.Focus.Pair: a = hud.SlotRect(2); b = hud.SlotRect(3); break;
            case TutorialGuide.Focus.Bolts:
                var bolts = BoltPanelController.Instance;
                if (bolts != null) { a = bolts.BoltEnd(false); b = bolts.BoltEnd(true); }
                break;
            case TutorialGuide.Focus.Inventory: a = hud.InventoryEnd(false); b = hud.InventoryEnd(true); break;
            case TutorialGuide.Focus.Item: a = hud.ItemRect(step.item); break;
        }
    }
}

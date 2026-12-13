using System.Collections.Generic;
using UnityEngine;

// 一份运行时绑定。UI 常开以接收 HUD 和交互，阅读时只关 Player。
// 玩家自身的死亡、翻越锁与 UI 占用独立，关掉一层界面不能解除其他锁。
public static class GameInput
{
    private static PlayerControls controls;
    private static readonly HashSet<Object> modals = new();
    private static readonly HashSet<Object> players = new();
    private static int consumedFrame = -1;

    public static PlayerControls.UIActions UI => Controls.UI;
    public static PlayerControls.PlayerActions Player => Controls.Player;
    public static bool UIOnly => modals.Count > 0;

    private static PlayerControls Controls
    {
        get
        {
            if (controls == null)
            {
                controls = new PlayerControls();
                controls.UI.Enable();
            }
            return controls;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Shutdown();
        _ = Controls;
        Application.quitting += Shutdown;
    }

    private static void Shutdown()
    {
        Application.quitting -= Shutdown;
        players.Clear();
        modals.Clear();
        consumedFrame = -1;
        if (controls == null) return;
        if (controls.asset != null)
        {
            controls.Disable();
            controls.Dispose();
        }
        controls = null;
    }

    public static void SetPlayerEnabled(Object owner, bool enable) => Set(players, owner, enable);
    public static void SetModal(Object owner, bool open) => Set(modals, owner, open);

    private static void Set(HashSet<Object> set, Object owner, bool add)
    {
        if (!(add ? set.Add(owner) : set.Remove(owner))) return;
        if (players.Count > 0 && !UIOnly) Player.Enable();
        else if (controls != null) controls.Player.Disable();
    }

    public static bool CancelPressed => UI.Cancel.WasPressedThisFrame();
    public static bool ClickPressed => UI.Click.WasPressedThisFrame();
    public static bool ClickReleased => UI.Click.WasReleasedThisFrame();
    public static Vector2 Pointer => UI.Point.ReadValue<Vector2>();
    public static bool InteractPressed => consumedFrame != Time.frameCount &&
        (UI.Interact.WasPressedThisFrame() || MobileInputManager.ConsumeInteractPressed());

    // 保证同一次 E 不会先收起正文，再穿透到拾取物、传送门或教学。
    public static void ConsumeInteract() => consumedFrame = Time.frameCount;

    public static bool WorldInteractPressed()
    {
        if (UIOnly || PausePanelController.IsPaused || CartoonPanelController.IsPlaying ||
            PickupUIController.BlocksPauseEscape || TutorialDirector.AwaitingConfirmation) return false;
        return InteractPressed;
    }
}

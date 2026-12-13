using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class CartoonPanelController : MonoBehaviour, IPointerClickHandler
{
    private static CartoonPanelController activePanel;

    [Header("开场漫画")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button startGameButton;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool hideWhenFinished = true;
    [SerializeField, InspectorName("旋涡与翻页样式")] private CartoonStyle style;
    [SerializeField, InspectorName("全屏背景")] private Image backdrop;
    [SerializeField, InspectorName("画板顺序")] private Image[] pictureImages;
    [SerializeField, InspectorName("无样式时淡入时长")] private float fadeDuration = .35f;
    [SerializeField] private bool useUnscaledTime = true;
    [SerializeField] private bool disablePlayerInput = true;
    [SerializeField] private bool controlCursor = true;

    private enum State { Hidden, Revealing, Reading, Leaving }
    private State state;
    private CanvasGroup group;
    private CartoonBackdrop effect;
    private bool layered;
    private Image[] pages;
    private float[] alphas;
    private int currentIndex;
    private float total, elapsed;
    private bool savedCursor, cursorVisible;
    private CursorLockMode lockMode;

    public bool IsShowing => state != State.Hidden;
    public bool IsOnLastPicture => pages != null && currentIndex == pages.Length - 1;
    public static bool IsPlaying => activePanel != null && activePanel.IsShowing;

    private void Reset()
    {
        panelRoot = gameObject;
        backdrop = GetComponent<Image>();
        startGameButton = GetComponentInChildren<Button>(true);
    }

    private void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (!panelRoot.TryGetComponent(out group)) group = panelRoot.AddComponent<CanvasGroup>();
        if (startGameButton == null) startGameButton = GetComponentInChildren<Button>(true);
        if (startGameButton != null) startGameButton.onClick.AddListener(FinishAndStartGame);

        bool continuing = SaveManager.Instance != null &&
                          SaveManager.Instance.PendingMode == SaveManager.LoadMode.Continue;
        if (playOnStart && !continuing) Show();
        else Hide(true);
    }

    private void Prepare()
    {
        if (pages != null) return;
        pages = System.Array.FindAll(pictureImages ?? System.Array.Empty<Image>(), p => p != null && p.sprite != null);
        alphas = new float[pages.Length];
        if (backdrop != null && style != null && style.shader != null && style.shader.isSupported)
            effect = new CartoonBackdrop(backdrop, style);

        // 旧独立预制体是逐格叠加的透明漫画，沿用其布局，仅在底层绘制旋涡。
        layered = effect == null || !System.Array.Exists(pages, page => style.Mode(page.sprite) != 0);
        for (int i = 0; i < pages.Length; i++)
        {
            alphas[i] = pages[i].color.a;
            // 在合成模式下 Image 只保留原始画板引用，不重复叠画十层全屏图片。
            pages[i].enabled = layered;
            if (layered) SetAlpha(i, 0);
        }
    }

    public void Show()
    {
        if (IsShowing) return;
        Prepare();
        if (pages.Length == 0)
        {
            Debug.LogWarning("开场缺少有效画板，已跳过。", this);
            Hide(true);
            return;
        }
        total = 0;
        panelRoot.transform.SetAsLastSibling();
        if (!panelRoot.activeSelf) panelRoot.SetActive(true);
        group.alpha = 1;
        group.blocksRaycasts = group.interactable = true;
        activePanel = this;
        if (disablePlayerInput) GameInput.SetModal(this, true);
        if (controlCursor)
        {
            savedCursor = true;
            cursorVisible = Cursor.visible;
            lockMode = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        Reveal(0);
    }

    private void Reveal(int index)
    {
        currentIndex = index;
        state = State.Revealing;
        elapsed = 0;
        SetButton(false);
        effect?.SetPages(index == 0 ? null : pages[index - 1].sprite, pages[index].sprite);
        Draw(0);
    }

    private void Update()
    {
        if (!IsShowing) return;
        if (state == State.Reading && GameInput.InteractPressed)
        {
            GameInput.ConsumeInteract();
            if (IsOnLastPicture) FinishAndStartGame();
            else Reveal(currentIndex + 1);
        }
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        total += dt;
        elapsed += dt;
        Draw(dt);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (state == State.Reading && !IsOnLastPicture && eventData.button == PointerEventData.InputButton.Left)
            Reveal(currentIndex + 1);
    }

    public void FinishAndStartGame()
    {
        if (!IsShowing || state == State.Leaving) return;
        state = State.Leaving;
        elapsed = 0;
        SetButton(false);
    }

    private static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

    private void Draw(float dt)
    {
        bool first = currentIndex == 0;
        float delay = first && effect != null ? style.firstDelay : 0;
        float duration = style != null ? style.transition : fadeDuration;
        float progress = state == State.Revealing ? Mathf.Clamp01((elapsed - delay) / Mathf.Max(.01f, duration)) : 1;
        float oldAlpha = first ? 0 : (1 - Ease(progress / .54f)) * alphas[currentIndex - 1];
        float newAlpha = Ease(first ? progress : (progress - .36f) / .64f) * alphas[currentIndex];
        if (effect != null)
        {
            float intro = style.intro <= 0 ? 1 : Ease(total / style.intro);
            effect.Draw(dt, intro, progress, layered ? 0 : oldAlpha, layered ? 0 : newAlpha);
        }
        if (layered) SetAlpha(currentIndex, Ease(progress) * alphas[currentIndex]);

        if (state == State.Revealing && progress >= 1)
        {
            state = State.Reading;
            SetButton(IsOnLastPicture);
        }
        if (state != State.Leaving) return;
        float end = style != null ? style.exit : fadeDuration;
        group.alpha = 1 - Ease(elapsed / Mathf.Max(.01f, end));
        if (group.alpha <= 0) Hide(hideWhenFinished);
    }

    private void SetAlpha(int i, float alpha)
    {
        var color = pages[i].color;
        color.a = alpha;
        pages[i].color = color;
    }

    private void SetButton(bool visible)
    {
        if (startGameButton == null) return;
        startGameButton.interactable = visible;
        startGameButton.gameObject.SetActive(visible);
    }

    private void Hide(bool deactivate)
    {
        Release();
        SetButton(false);
        group.alpha = 0;
        group.blocksRaycasts = group.interactable = false;
        if (layered && pages != null)
            for (int i = 0; i < pages.Length; i++) SetAlpha(i, 0);
        if (deactivate) panelRoot.SetActive(false);
    }

    private void Release()
    {
        state = State.Hidden;
        if (activePanel == this) activePanel = null;
        GameInput.SetModal(this, false);
        if (!savedCursor) return;
        Cursor.visible = cursorVisible;
        Cursor.lockState = lockMode;
        savedCursor = false;
    }

    private void OnDisable()
    {
        if (IsShowing) Hide(false);
    }

    private void OnDestroy()
    {
        Release();
        effect?.Dispose();
    }
}

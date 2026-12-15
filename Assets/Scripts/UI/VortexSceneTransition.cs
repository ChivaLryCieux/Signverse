using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 跨场景保留同一块画布及其材质，换场时旋涡相位不中断。
public sealed class VortexSceneTransition : MonoBehaviour
{
    private static VortexSceneTransition active;
    public static bool IsPlaying => active != null;

    private CartoonBackdrop backdrop;
    private CanvasGroup group;
    private AsyncOperation loading;
    private SVAudio.Handle vortex;

    [System.Serializable]
    public sealed class Caption
    {
        [TextArea(2, 5), InspectorName("文案（留空隐藏）")] public string text = "正在进入标示界……";
        [InspectorName("字体")] public TMP_FontAsset font;
        [Min(1), InspectorName("字号（1080p）")] public float size = 56f;
        [InspectorName("文字颜色")] public Color color = new Color(1f, .969f, .91f);

        internal void Create(Transform parent)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            var label = new GameObject("转场文字", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(.08f, .25f);
            rect.anchorMax = new Vector2(.92f, .75f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            label.raycastTarget = false;
            if (font != null) label.font = font;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(20f, size);
            label.fontSizeMax = size;
            label.color = color;
            label.outlineColor = new Color32(24, 20, 26, 230);
            label.outlineWidth = .16f;
            label.text = text;
        }
    }

    internal static void Begin(CartoonStyle style, Caption caption, int destination, float fadeIn,
        float hold, float fadeOut, System.Action beforeLoad, SoundDataSO vortexSound)
    {
        if (IsPlaying) return;
        var root = new GameObject("夜林 → 标示界 · 旋涡", typeof(Canvas),
            typeof(CanvasGroup), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var image = new GameObject("旋涡背景", typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        active = root.AddComponent<VortexSceneTransition>();
        active.group = root.GetComponent<CanvasGroup>();
        if (SVAudio.Instance)
        {
            SVAudio.Instance.SetTransition(true);
            active.vortex = SVAudio.Play(vortexSound ? vortexSound : SVAudio.Sound(SVCue.Vortex), null, 0f);
        }
        active.SetCoverage(0f);
        // 同一个 CanvasGroup 控制背景与文字，跨场景只创建一次。
        caption?.Create(root.transform);
        active.backdrop = new CartoonBackdrop(image, style);
        GameInput.SetModal(active, true);
        active.StartCoroutine(active.Play(destination, fadeIn, hold, fadeOut, beforeLoad));
    }

    private void Update()
    {
        // 不播放漫画页和翻页脉冲，异步加载、等待激活时也持续推进。
        backdrop.Draw(Time.unscaledDeltaTime, 1f, 1f, 0f, 0f);
    }

    private IEnumerator Play(int destination, float fadeIn, float hold, float fadeOut,
        System.Action beforeLoad)
    {
        try
        {
            yield return Fade(0f, 1f, fadeIn);
            beforeLoad();
            loading = SceneManager.LoadSceneAsync(destination);
            loading.allowSceneActivation = false;
            yield return new WaitForSecondsRealtime(hold);
            loading.allowSceneActivation = true;
            yield return loading;
            // 让新场景的相机、UI 先完成首帧初始化。
            yield return null;
            yield return Fade(1f, 0f, fadeOut);
        }
        finally
        {
            Destroy(gameObject);
        }
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < duration)
        {
            SetCoverage(Mathf.SmoothStep(from, to, (Time.unscaledTime - start) / duration));
            yield return null;
        }
        SetCoverage(to);
    }

    private void SetCoverage(float opacity)
    {
        group.alpha = opacity;
        if (SVAudio.Instance) SVAudio.Instance.SetCoverage(opacity);
        vortex.Gain(opacity);
    }

    private void OnDestroy()
    {
        if (loading != null && !loading.isDone) loading.allowSceneActivation = true;
        GameInput.SetModal(this, false);
        backdrop?.Dispose();
        if (active == this)
        {
            // 即使转场中途被销毁，也不能把静音留给后续场景。
            vortex.Stop();
            if (SVAudio.Instance) SVAudio.Instance.SetTransition(false);
            active = null;
        }
    }
}

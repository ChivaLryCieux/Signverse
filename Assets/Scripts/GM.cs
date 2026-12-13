#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>仅在编辑器 Play 模式显示的 GM 调速面板。</summary>
[DisallowMultipleComponent]
public sealed class GM : MonoBehaviour
{
    private const float NormalSpeed = 1f;
    private const float MaxSpeed = 2f;
    private float speed = NormalSpeed;
    private bool expanded = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreatePanel()
    {
        var panel = new GameObject(nameof(GM));
        DontDestroyOnLoad(panel);
        panel.AddComponent<GM>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (!PausePanelController.IsPaused) Time.timeScale = speed;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (!PausePanelController.IsPaused) Time.timeScale = NormalSpeed;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 新场景的暂停面板会在 Awake 中复位时间，等它初始化完再恢复调试倍率。
        if (!PausePanelController.IsPaused) Time.timeScale = speed;
    }

    private void OnGUI()
    {
        if (PausePanelController.IsPaused) return;

        const float margin = 10f;
        float width = Mathf.Clamp(Screen.width - 2f * margin, 100f, 240f);
        GUI.depth = -100;
        if (GUI.Button(new Rect(margin, margin, 58f, 26f), expanded ? "GM ▴" : "GM ▾"))
            expanded = !expanded;
        if (!expanded) return;

        var panel = new Rect(margin, margin + 28f, width, 68f);
        GUI.Box(panel, GUIContent.none);
        GUI.BeginGroup(panel);
        GUI.Label(new Rect(10f, 5f, width - 70f, 24f), $"播放速度  {speed:0.00}×");
        if (GUI.Button(new Rect(width - 56f, 5f, 46f, 24f), "复位"))
            speed = Time.timeScale = NormalSpeed;

        var slider = new Rect(10f, 38f, width - 20f, 20f);
        float next = GUI.HorizontalSlider(slider, speed, 0f, MaxSpeed);
        if (next != speed)
            speed = Time.timeScale = Mathf.Round(next * 100f) / 100f;
        GUI.EndGroup();
    }
}
#endif

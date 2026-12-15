using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class TriggerScenePortal : MonoBehaviour
{
    [Header("切换目标 Scene Index")]
    public int targetSceneIndex = 1;


    [Header("夜林 → 标示界 · 旋涡转场")]
    [SerializeField, InspectorName("共用开场样式")] private CartoonStyle vortexStyle;
    [SerializeField, Min(0), InspectorName("淡入（秒）")] private float fadeInSeconds = 3f;
    [SerializeField, Min(0), InspectorName("完整展示（秒）")] private float holdSeconds = 5f;
    [SerializeField, Min(0), InspectorName("淡出（秒）")] private float fadeOutSeconds = 3f;

    [SerializeField, InspectorName("中央文字")]
    private VortexSceneTransition.Caption caption = new VortexSceneTransition.Caption();

    [SerializeField, InspectorName("旋涡音效 SO"), Tooltip("使用 Transition 输出，与旋涡同步。留空使用演出表。")]
    private SoundDataSO vortexSound;

    private bool UseVortex => gameObject.scene.buildIndex == 1 && targetSceneIndex == 2 &&
                              vortexStyle != null && vortexStyle.shader != null;

    [Header("其他场景转场")]
    [Tooltip("引用全局转场Canvas控制器")]
    [SerializeField] private MainMenuTransitionController transitionController;

    [Tooltip("转场完成后等待时间")]
    [SerializeField] private float sceneLoadDelay = 0.5f;



    [Header("进入 Trigger 时显示的提示 Panel")]
    [Tooltip("拖入完整Panel物体，不要拖TMP文字")]
    [SerializeField, FormerlySerializedAs("objectToShow")]
    private GameObject promptPanel;



    [Header("音效")]
    [SerializeField] private AudioSource audioSource;



    private bool playerInside;
    private bool isChangingScene;



    private void Start()
    {
        if (!UseVortex && transitionController == null)
        {
            transitionController = FindObjectOfType<MainMenuTransitionController>();
            if (transitionController == null)
                Debug.LogWarning("没有找到 MainMenuTransitionController");
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }


        if(promptPanel != null)
        {
            promptPanel.SetActive(false);
        }
    }



    private void Update()
    {
        if (!playerInside || isChangingScene)
        {
            return;
        }


        if (GameInput.WorldInteractPressed())
        {
            ChangeScene();
        }
    }



    private void OnTriggerEnter(Collider other)
    {
        if (isChangingScene || !other.CompareTag("Player")) return;

        playerInside = true;


        SetPromptPanelVisible(true);
    }



    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }


        playerInside = false;


        SetPromptPanelVisible(false);
    }



    private void ChangeScene()
    {
        if (isChangingScene || VortexSceneTransition.IsPlaying) return;
        if (!Application.CanStreamedLevelBeLoaded(targetSceneIndex))
        {
            Debug.LogError($"无法加载目标场景 {targetSceneIndex}，请检查 Build Settings", this);
            return;
        }

        isChangingScene = true;
        GameInput.ConsumeInteract();
        SetPromptPanelVisible(false);
        // 出口标识的空间音效已在循环播放，重播会在淡出前突然跳回开头。
        if (audioSource != null && (!audioSource.loop || !audioSource.isPlaying))
            audioSource.Play();

        if (UseVortex)
        {
            VortexSceneTransition.Begin(vortexStyle, caption, targetSceneIndex, fadeInSeconds,
                holdSeconds, fadeOutSeconds, SaveAndStopAudio, vortexSound);
            return;
        }

        StartCoroutine(ChangeSceneCoroutine());
    }

    private IEnumerator ChangeSceneCoroutine()
    {
        if (transitionController != null) transitionController.StartTransition();
        yield return new WaitForSeconds(sceneLoadDelay);
        SaveAndStopAudio();
        yield return SceneManager.LoadSceneAsync(targetSceneIndex);
    }

    private void SaveAndStopAudio()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.SaveBeforeSceneChange(targetSceneIndex);
        if (SVAudio.Instance) SVAudio.Instance.StopMusic(0);
    }

    private void SetPromptPanelVisible(bool visible)
    {
        if(promptPanel == null)
        {
            Debug.LogWarning(
                "Prompt Panel没有绑定"
            );

            return;
        }


        promptPanel.SetActive(visible);
    }
}
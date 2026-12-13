using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Collider))]
public class PickupCollectible : MonoBehaviour
{
    [Header("拾取物")]
    [SerializeField] private PickupItemId itemId;

    public PickupItemId ItemId => itemId;

    // 只发布场景拾取真正新增标识的结果。读档、调试解锁、装卸均不经过这里。
    public static event System.Action<PickupCollectible, PlayerCC> FirstCollected;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool destroyAfterPickup = true;

    [Header("提示 Panel")]
    [SerializeField, FormerlySerializedAs("skillPrompt")] private GameObject skillPromptPanel;
    [SerializeField] private string skillPromptName = "SkillPromptPanel";
    [SerializeField] private string legacySkillPromptName = "SkillPrompt";

    [Header("可选：同步到 PlayerCC 技能")]
    [Tooltip("不为空时，拾取后会调用 PlayerCC.UnlockNewSkill(skillId)。")]
    [SerializeField] private string skillId;

    [Header("音效")]
    [SerializeField] private AudioClip pickupSound;        // 拾取音效
    [SerializeField] private AudioSource audioSource;      // 播放音效的源

    private bool playerInRange;
    private bool collected;
    private bool promptShown;
    private PlayerCC player;

    private void Reset()
    {
        ConfigureTriggerCollider();
    }

    private void OnValidate()
    {
        ConfigureTriggerCollider();
    }

    private void Awake()
    {
        ConfigureTriggerCollider();
        ResolvePromptPanel();
        if (skillPromptPanel != null)
        {
            skillPromptPanel.SetActive(false);
        }

        // 如果没有手动指定 AudioSource，尝试从当前物体获取或添加
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
    }

    private void OnDisable()
    {
        HidePrompt();
    }

    private void Update()
    {
        if (!playerInRange || collected || !WasInteractPressed())
        {
            return;
        }

        TryCollect();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
        {
            return;
        }

        PlayerCC enteringPlayer = other.GetComponentInParent<PlayerCC>();
        bool isPlayer = other.CompareTag(playerTag) || enteringPlayer != null;
        if (!isPlayer)
        {
            return;
        }

        player = enteringPlayer;
        playerInRange = true;
        ShowPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerCC exitingPlayer = other.GetComponentInParent<PlayerCC>();
        bool isPlayer = other.CompareTag(playerTag) || exitingPlayer != null;
        if (!isPlayer || (player != null && exitingPlayer != null && exitingPlayer != player))
        {
            return;
        }

        playerInRange = false;
        player = null;
        HidePrompt();
    }

    private void TryCollect()
    {
        if (collected)
        {
            return;
        }

        collected = true;
        playerInRange = false;
        HidePrompt();

        // 播放拾取音效
        PlayPickupSound();

        PickupUIController uiController = PickupUIController.Instance;
        if (uiController == null)
        {
            uiController = FindObjectOfType<PickupUIController>();
        }

        if (uiController != null)
        {
            bool alreadyOwned = uiController.IsUnlocked(itemId);
            uiController.Unlock(itemId);
            if (!alreadyOwned && uiController.IsUnlocked(itemId))
                FirstCollected?.Invoke(this, player);
        }
        else
        {
            Debug.LogWarning($"场景中没有 PickupUIController，无法显示拾取物 {itemId} 的 UI。", this);
        }

        if (player != null && !string.IsNullOrWhiteSpace(skillId))
        {
            player.UnlockNewSkill(skillId);
        }

        SaveManager.Instance?.CaptureAndSave();

        if (destroyAfterPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void PlayPickupSound()
    {
        if (pickupSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(pickupSound);
        }
    }

    private bool WasInteractPressed()
    {
        return GameInput.WorldInteractPressed();
    }

    private void ShowPrompt()
    {
        if (promptShown)
        {
            return;
        }

        ResolvePromptPanel();
        if (skillPromptPanel == null)
        {
            return;
        }

        promptShown = true;
        skillPromptPanel.SetActive(true);
    }

    private void HidePrompt()
    {
        if (!promptShown)
        {
            return;
        }

        promptShown = false;
        if (skillPromptPanel != null)
        {
            skillPromptPanel.SetActive(false);
        }
    }

    private void ResolvePromptPanel()
    {
        skillPromptPanel = NormalizePromptPanel(skillPromptPanel);
        if (skillPromptPanel != null)
        {
            return;
        }

        skillPromptPanel = NormalizePromptPanel(FindPromptObject(skillPromptName));
        if (skillPromptPanel != null)
        {
            return;
        }

        skillPromptPanel = NormalizePromptPanel(FindPromptObject(legacySkillPromptName));
    }

    private GameObject FindPromptObject(string promptName)
    {
        if (string.IsNullOrWhiteSpace(promptName))
        {
            return null;
        }

        GameObject promptObject = GameObject.Find(promptName);
        if (promptObject != null)
        {
            return promptObject;
        }

        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < allObjects.Length; i++)
        {
            GameObject candidate = allObjects[i];
            if (candidate != null &&
                candidate.name == promptName &&
                candidate.scene.IsValid() &&
                candidate.scene.isLoaded)
            {
                return candidate;
            }
        }

        return null;
    }

    private GameObject NormalizePromptPanel(GameObject promptObject)
    {
        if (promptObject == null)
        {
            return null;
        }

        if (promptObject.GetComponent<TMP_Text>() == null)
        {
            return promptObject;
        }

        Transform parent = promptObject.transform.parent;
        return parent != null ? parent.gameObject : promptObject;
    }

    private void ConfigureTriggerCollider()
    {
        Collider triggerCollider = GetComponent<Collider>();
        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }
}

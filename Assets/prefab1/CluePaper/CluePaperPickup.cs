using UnityEngine;
using UnityEngine.Events;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Signverse.Prefab1
{
    /// <summary>
    /// 线索纸片的拾取逻辑（从 STILLTIME 工程迁移时重写的替代实现）。
    ///
    /// 原工程用的是 ThreeTimeNotebookPickup，它继承 ThreeTimeFragmentPickup → ThreeTimePickup，
    /// 并强依赖 STILLTIME 自己的 PlayerController / PlayerInteractions / ThreeTime 框架。
    /// 那套框架与 Signverse 的玩家系统不兼容，因此这里提供一个自包含的等价功能：
    /// 靠近玩家 + 按 E 拾取，拾取后隐藏场景模型并派发 onCollected 事件。
    ///
    /// 字段名刻意与原来保持一致（fragmentId / pickupRadius / sceneVisual），
    /// 这样从原工程搬过来的 prefab 序列化数值可以原样保留。
    /// </summary>
    [AddComponentMenu("Prefab1/Clue Paper Pickup")]
    [DisallowMultipleComponent]
    public sealed class CluePaperPickup : MonoBehaviour
    {
        [Header("拾取设置")]
        [SerializeField, Min(1), InspectorName("残片编号")] private int fragmentId = 1;
        [SerializeField, Min(0.1f), InspectorName("拾取半径")] private float pickupRadius = 0.6f;
        [SerializeField, InspectorName("场景模型")] private GameObject sceneVisual;

#if ENABLE_INPUT_SYSTEM
        [SerializeField, InspectorName("拾取按键")] private Key pickupKey = Key.E;
#else
        [SerializeField, InspectorName("拾取按键")] private KeyCode pickupKey = KeyCode.E;
#endif

        [SerializeField, InspectorName("拾取后隐藏")] private bool hideOnPickup = true;
        [SerializeField, InspectorName("玩家标签")] private string playerTag = "Player";

        [Header("事件")]
        [Tooltip("拾取成功时触发，可挂自己的音效 / UI / 计数器。")]
        public UnityEvent onCollected;

        private Transform cachedPlayer;
        private bool collected;
        private bool warnedTagMissing;

        public int FragmentId { get { return fragmentId; } }
        public bool IsCollected { get { return collected; } }

        private void Update()
        {
            if (collected) return;

            Transform player = FindPlayer();
            if (player == null) return;

            Vector3 delta = player.position - transform.position;
            if (delta.sqrMagnitude > pickupRadius * pickupRadius) return;

            if (PickupKeyPressed()) Collect();
        }

        /// <summary>外部也可以直接调用，例如自己的交互系统触发。</summary>
        public void Collect()
        {
            if (collected) return;
            collected = true;

            if (hideOnPickup && sceneVisual != null) sceneVisual.SetActive(false);

            if (onCollected != null) onCollected.Invoke();
        }

        private Transform FindPlayer()
        {
            if (cachedPlayer != null) return cachedPlayer;
            if (string.IsNullOrEmpty(playerTag)) return null;

            GameObject go = null;
            try
            {
                go = GameObject.FindGameObjectWithTag(playerTag);
            }
            catch (UnityException)
            {
                if (!warnedTagMissing)
                {
                    warnedTagMissing = true;
                    Debug.LogWarning("[CluePaperPickup] 标签 '" + playerTag + "' 未在 Tag Manager 中定义。", this);
                }
                return null;
            }

            if (go == null) return null;
            cachedPlayer = go.transform;
            return cachedPlayer;
        }

        private bool PickupKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            // 本项目启用的是新版 Input System：只能走 Keyboard.current，不能用 UnityEngine.Input。
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            var key = keyboard[pickupKey];
            return key != null && key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(pickupKey);
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, pickupRadius);
        }
    }
}

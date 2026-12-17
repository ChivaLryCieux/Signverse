using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StillTime.Pickups
{
    /// <summary>
    /// 书页的缓慢漂浮 + 面向相机的小幅左右摆动。
    /// 页面基本正对相机，只在 0~30° 范围内左右偏转，避免转到完全侧面。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class PageFloat : MonoBehaviour
    {
        [Header("漂浮")]
        [SerializeField, Min(0f), InspectorName("漂浮高度")] private float bobHeight = 0.02f;
        [SerializeField, Min(0f), InspectorName("漂浮速度")] private float bobSpeed = 0.8f;

        [Header("朝向")]
        [Tooltip("开启时书页使用「固定倾斜」，保持相对相机的固定角度；关闭时使用 PageVisual 手动旋转。")]
        [SerializeField, InspectorName("面向相机")] private bool faceCamera = true;
        [Tooltip("相对相机的固定倾斜角度。默认 X=45°，页面的角度更接近图二。")]
        [SerializeField, InspectorName("固定倾斜")] private Vector3 fixedEuler = new Vector3(45f, 0f, 0f);
        [Tooltip("在固定倾斜基础上绕竖轴旋转，调整后仍保持和相机的大致相对方向。")]
        [SerializeField, Range(-180f, 180f), InspectorName("旋转角度")] private float relativeYaw = 0f;
        [Tooltip("在固定倾斜基础上左右摆动的最大角度；设为 0 就完全固定。")]
        [SerializeField, Range(0f, 30f), InspectorName("左右摆角")] private float yawAmount = 0f;
        [Tooltip("左右摆动速度（度/秒的相位速度）。")]
        [SerializeField, InspectorName("摆动速度")] private float rotateSpeed = 14f;

        [Header("倾斜")]
        [SerializeField, Range(0f, 15f), InspectorName("倾斜幅度")] private float tiltAmount = 4f;
        [SerializeField, Min(0f), InspectorName("倾斜速度")] private float tiltSpeed = 0.6f;

        [Header("相位")]
        [SerializeField, InspectorName("动画相位")] private float phase = 0.37f;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation;
        private bool initialized;

        private void OnEnable()
        {
            CaptureBase();
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
                CaptureBase();
        }

        private void CaptureBase()
        {
            baseLocalPosition = transform.localPosition;
            baseLocalRotation = transform.localRotation;
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized)
                CaptureBase();

            float t = Time.time + phase;

            // 只做轻微上下漂浮，不改变父物体
            Vector3 pos = baseLocalPosition;
            pos.y += Mathf.Sin(t * bobSpeed * 6.2831853f) * bobHeight;
            transform.localPosition = pos;

            float tiltX = Mathf.Sin(t * tiltSpeed * 6.2831853f) * tiltAmount;
            float tiltZ = Mathf.Cos(t * tiltSpeed * 0.73f * 6.2831853f) * tiltAmount * 0.55f;

            if (!faceCamera)
            {
                // 固定朝向：保留 PageVisual 上手调的旋转，再叠加相对旋转、浮动和轻微倾斜
                transform.localRotation = baseLocalRotation
                    * Quaternion.Euler(0f, relativeYaw, 0f)
                    * Quaternion.Euler(tiltX, 0f, tiltZ);
                return;
            }

            Camera cam = GetViewCamera();
            if (cam == null)
            {
                // 没有相机时退回基准朝向
                transform.localRotation = baseLocalRotation;
                return;
            }

            float yaw = Mathf.Sin(t * rotateSpeed * Mathf.Deg2Rad) * yawAmount;

            // 以相机朝向为基准，再叠加固定倾斜；45° 时看起来像图二的斜放书页
            transform.rotation = cam.transform.rotation
                * Quaternion.Euler(fixedEuler)
                * Quaternion.Euler(0f, relativeYaw + yaw, 0f)
                * Quaternion.Euler(tiltX, 0f, tiltZ);
        }

        private Camera GetViewCamera()
        {
            Camera cam = Camera.main;

#if UNITY_EDITOR
            if (!Application.isPlaying && SceneView.lastActiveSceneView != null)
                cam = SceneView.lastActiveSceneView.camera;
#endif

            return cam;
        }

        /// <summary>编辑器预览时立即朝向当前视图相机。</summary>
        public void SnapToCamera()
        {
            Camera cam = GetViewCamera();
            if (cam != null)
                transform.rotation = cam.transform.rotation;
        }

        [ContextMenu("重置漂浮基准")]
        public void ResetBase()
        {
            CaptureBase();
        }
    }
}

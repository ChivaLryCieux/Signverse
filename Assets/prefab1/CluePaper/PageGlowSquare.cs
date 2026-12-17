using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StillTime.Pickups
{
    /// <summary>
    /// 让 GlowAura 的光片始终是一个面向相机的正方形。
    /// 不修改 GlowEffect 的参数，只负责旋转和正方形缩放。
    /// </summary>
    [DefaultExecutionOrder(100)]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class PageGlowSquare : MonoBehaviour
    {
        [SerializeField, InspectorName("正方形大小")] private float squareSize = 0.7f;
        [SerializeField, InspectorName("光晕物体")] private Transform glowAura;

        private void OnEnable()
        {
            FindGlow();
        }

        private void FindGlow()
        {
            if (glowAura != null)
                return;

            if (transform.parent != null)
                glowAura = transform.parent.Find("GlowAura");
        }

        private void LateUpdate()
        {
            if (glowAura == null)
                FindGlow();
            if (glowAura == null)
                return;

            Camera cam = GetViewCamera();
            if (cam == null)
                return;

            // 正方形光片的法线正对相机
            glowAura.rotation = cam.transform.rotation;

            // 抵消父物体缩放，保证世界空间里是正方形
            Vector3 parentScale = glowAura.parent != null ? glowAura.parent.lossyScale : Vector3.one;
            float sx = Mathf.Max(Mathf.Abs(parentScale.x), 1e-4f);
            float sy = Mathf.Max(Mathf.Abs(parentScale.y), 1e-4f);
            float sz = Mathf.Max(Mathf.Abs(parentScale.z), 1e-4f);
            glowAura.localScale = new Vector3(
                Mathf.Max(squareSize, 0.01f) / sx,
                Mathf.Max(squareSize, 0.01f) / sy,
                1f / sz);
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
    }
}

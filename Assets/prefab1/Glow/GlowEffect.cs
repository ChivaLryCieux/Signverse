using UnityEngine;

namespace StillTime.Glow
{
    /// <summary>
    /// 挂在物体背后的炫光。把 GlowAura.prefab 拖到目标物体下面即可。
    /// 默认走 Overlay 队列 + ZTest Always，最后绘制，不会被场景其他物体挡住。
    /// 打开 Depth Tested 后会恢复被物体遮挡的行为。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GlowEffect : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("留空时自动找父物体的 Renderer。物体有多个 Renderer 时手动指定。")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private bool autoFindParentRenderer = true;

        [Header("Placement")]
        [Tooltip("越过物体背面后再往后多少。脚本会先加上物体沿视线的半深度。")]
        [SerializeField, Min(0f)] private float behindDistance = 0.25f;
        [SerializeField] private bool faceCamera = true;

        [Tooltip("光片的世界大小（直径）。范围大小的主要参数。")]
        [SerializeField, Min(0.01f)] private float range = 1.5f;
        [Tooltip("横向比例。>1 更宽，<1 更高。")]
        [SerializeField, Min(0.1f)] private float aspect = 1f;

        [Header("Colors")]
        [ColorUsage(false, true)] [SerializeField] private Color coreColor = new Color(2.0f, 3.0f, 3.6f, 1f);
        [ColorUsage(false, true)] [SerializeField] private Color midColor = new Color(0.03f, 1.8f, 1.4f, 1f);
        [ColorUsage(false, true)] [SerializeField] private Color outerColor = new Color(2.2f, 0.70f, 0.10f, 1f);
        [ColorUsage(false, true)] [SerializeField] private Color accentColor = new Color(1.2f, 0.10f, 2.4f, 1f);

        [Header("Appearance")]
        [SerializeField, Range(0f, 20f)] private float intensity = 1.15f;
        [SerializeField, Range(0f, 2f)] private float saturation = 1.35f;
        [SerializeField, Range(0.2f, 8f)] private float falloff = 3.5f;
        [SerializeField, Range(0.01f, 0.5f)] private float coreSize = 0.045f;
        [SerializeField, Range(1f, 12f)] private float corePower = 5f;
        [SerializeField, Range(0.001f, 1f)] private float softness = 0.15f;
        [Tooltip("0 = 规则星芒；1 = 强扭曲、断裂、不对称。颜色和强度不受影响。")]
        [SerializeField, Range(0f, 1f)] private float organic = 0.70f;

        [Header("Noise / Shape")]
        [SerializeField, Range(0f, 1f)] private float distortion = 0.02f;
        [SerializeField, Range(0f, 1f)] private float noiseStrength = 0.02f;
        [SerializeField, Range(0.1f, 20f)] private float noiseScale = 1.8f;
        [SerializeField, Range(-2f, 2f)] private float noiseSpeed = 0.12f;

        [Header("Rays")]
        [SerializeField, Range(0f, 32f)] private int rayCount = 11;
        [SerializeField, Range(0f, 2f)] private float rayStrength = 1.20f;
        [SerializeField, Range(1f, 24f)] private float raySharpness = 10f;
        [SerializeField, Range(-5f, 5f)] private float raySpeed = 0.15f;
        [SerializeField, Range(0f, 12f)] private int fanCount = 3;
        [SerializeField, Range(0f, 2f)] private float fanStrength = 1.20f;
        [SerializeField, Range(1f, 12f)] private float fanSharpness = 3f;

        [Header("Anamorphic Streak")]
        [SerializeField, Range(0f, 2f)] private float anamorphic = 1.10f;
        [SerializeField, Range(1f, 40f)] private float streakWidth = 9f;
        [SerializeField, Range(0.5f, 12f)] private float streakLength = 3.0f;

        [Header("Chromatic Fringe")]
        [SerializeField, Range(0f, 1f)] private float chromatic = 0.60f;
        [SerializeField, Range(0f, 5f)] private float chromaticSpeed = 0.30f;

        [Header("Motion")]
        [SerializeField, Range(0f, 1f)] private float pulseAmount = 0.08f;
        [SerializeField, Range(0f, 5f)] private float pulseSpeed = 0.5f;
        [SerializeField, Range(0f, 360f)] private float rotation = 0f;
        [SerializeField, Range(-2f, 2f)] private float spinSpeed = 0.02f;

        [Header("Rendering")]
        [Tooltip("关闭 = Overlay + ZTest Always，最后绘制，不被其他物体遮挡。打开 = LEqual，会被物体遮挡。")]
        [SerializeField] private bool depthTested = false;

        [Header("Optional Light")]
        [SerializeField] private bool useLight = false;
        [Tooltip("可选：给一个 Light 子物体，让辉光同时照亮附近。")]
        [SerializeField] private Light glowLight;
        [SerializeField, Range(0f, 20f)] private float lightIntensity = 2f;
        [SerializeField, Range(0.1f, 20f)] private float lightRange = 4f;

        private Renderer visualRenderer;
        private MaterialPropertyBlock properties;
        private Camera cachedCamera;

        private void OnEnable()
        {
            FindVisual();
            ApplyProperties();
        }

        private void OnValidate()
        {
            FindVisual();
            ApplyProperties();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying && !gameObject.scene.IsValid())
                return;

            FindVisual();
            if (visualRenderer == null)
                return;

            if (glowLight == null)
                glowLight = GetComponentInChildren<Light>(true);

            if (targetRenderer == null && autoFindParentRenderer)
                targetRenderer = GetComponentInParent<Renderer>(true);

            if (targetRenderer == null)
                return;

            Camera cam = cachedCamera != null ? cachedCamera : Camera.main;
            if (cam == null)
                return;
            cachedCamera = cam;

            Bounds bounds = targetRenderer.bounds;
            Vector3 center = bounds.center;
            Vector3 viewDir = center - cam.transform.position;
            if (viewDir.sqrMagnitude < 1e-6f)
                viewDir = cam.transform.forward;
            viewDir.Normalize();

            // 越过物体背面的半深度，再额外留一段距离
            float halfDepth = Mathf.Abs(viewDir.x) * bounds.extents.x
                            + Mathf.Abs(viewDir.y) * bounds.extents.y
                            + Mathf.Abs(viewDir.z) * bounds.extents.z;
            float distanceBehind = halfDepth + Mathf.Max(behindDistance, 0.001f);

            transform.position = center + viewDir * distanceBehind;

            if (faceCamera)
                transform.rotation = cam.transform.rotation;

            // 世界大小：抵消父物体缩放
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            float sx = Mathf.Max(Mathf.Abs(parentScale.x), 1e-4f);
            float sy = Mathf.Max(Mathf.Abs(parentScale.y), 1e-4f);
            float sz = Mathf.Max(Mathf.Abs(parentScale.z), 1e-4f);
            transform.localScale = new Vector3(
                Mathf.Max(range, 0.01f) * Mathf.Max(aspect, 0.01f) / sx,
                Mathf.Max(range, 0.01f) / sy,
                1f / sz);

            ApplyProperties();

            if (glowLight != null)
            {
                glowLight.enabled = useLight;
                if (useLight)
                {
                    glowLight.transform.position = center + viewDir * (distanceBehind + 0.01f);
                    glowLight.color = midColor;
                    glowLight.intensity = lightIntensity;
                    glowLight.range = lightRange;
                }
            }
        }

        private void FindVisual()
        {
            if (visualRenderer != null)
                return;

            visualRenderer = GetComponentInChildren<Renderer>(true);
            if (visualRenderer == null)
                visualRenderer = GetComponent<Renderer>();
        }

        private void ApplyProperties()
        {
            if (visualRenderer == null)
                return;

            if (properties == null)
                properties = new MaterialPropertyBlock();

            visualRenderer.GetPropertyBlock(properties);
            properties.SetColor("_ColorCore", coreColor);
            properties.SetColor("_ColorMid", midColor);
            properties.SetColor("_ColorOuter", outerColor);
            properties.SetColor("_ColorAccent", accentColor);
            properties.SetFloat("_Intensity", intensity);
            properties.SetFloat("_Saturation", saturation);
            properties.SetFloat("_Falloff", falloff);
            properties.SetFloat("_CoreSize", coreSize);
            properties.SetFloat("_CorePower", corePower);
            properties.SetFloat("_Softness", softness);
            properties.SetFloat("_Organic", organic);
            properties.SetFloat("_Distortion", distortion);
            properties.SetFloat("_NoiseStrength", noiseStrength);
            properties.SetFloat("_NoiseScale", noiseScale);
            properties.SetFloat("_NoiseSpeed", noiseSpeed);
            properties.SetFloat("_RayCount", rayCount);
            properties.SetFloat("_RayStrength", rayStrength);
            properties.SetFloat("_RaySharpness", raySharpness);
            properties.SetFloat("_RaySpeed", raySpeed);
            properties.SetFloat("_FanCount", fanCount);
            properties.SetFloat("_FanStrength", fanStrength);
            properties.SetFloat("_FanSharpness", fanSharpness);
            properties.SetFloat("_Anamorphic", anamorphic);
            properties.SetFloat("_StreakWidth", streakWidth);
            properties.SetFloat("_StreakLength", streakLength);
            properties.SetFloat("_Chromatic", chromatic);
            properties.SetFloat("_ChromaticSpeed", chromaticSpeed);
            properties.SetFloat("_PulseAmount", pulseAmount);
            properties.SetFloat("_PulseSpeed", pulseSpeed);
            properties.SetFloat("_Rotation", rotation);
            properties.SetFloat("_SpinSpeed", spinSpeed);
            // CompareFunction.LEqual = 4, Always = 8
            properties.SetFloat("_ZTestMode", depthTested ? 4f : 8f);
            visualRenderer.SetPropertyBlock(properties);
        }
    }
}

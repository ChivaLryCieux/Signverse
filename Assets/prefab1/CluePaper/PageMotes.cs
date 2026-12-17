using System.Collections.Generic;
using UnityEngine;

namespace StillTime.Pickups
{
    /// <summary>
    /// 书页上方一点点飘动的微光点。
    /// 用几个朝向相机的小面片实现，保证在编辑器和 Play 模式都可见。
    /// 光点从纸面上沿开始，向上飘很短的一段距离。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class PageMotes : MonoBehaviour
    {
        [Header("渲染")]
        [SerializeField, InspectorName("微光点材质")] private Material particleMaterial;

        [Header("微光点")]
        [SerializeField, Range(0, 20), InspectorName("光点数量")] private int moteCount = 4;
        [SerializeField, Min(0.001f), InspectorName("光点大小")] private float moteSize = 0.06f;
        [SerializeField, Range(0f, 1f), InspectorName("呼吸幅度")] private float breathingAmount = 0.35f;
        [SerializeField, Min(0f), InspectorName("呼吸速度")] private float breathingSpeed = 0.8f;
        [SerializeField, Range(0f, 1f), InspectorName("大小随机")] private float sizeVariation = 0.2f;
        [Tooltip("光点从纸面上沿的哪个高度开始。")]
        [SerializeField, InspectorName("起始高度")] private float baseHeight = 0.50f;
        [Tooltip("光点沿世界 Y 轴竖直向上移动的距离，不是在纸面平面内移动。")]
        [SerializeField, InspectorName("上升高度（世界Y）")] private float riseHeight = 0.06f;
        [SerializeField, InspectorName("左右散布")] private float spread = 0.05f;
        [SerializeField, InspectorName("漂浮速度")] private float speed = 0.30f;
        [SerializeField, InspectorName("前后偏移")] private float zOffset = -0.08f;

        private Transform[] motes;

        private void OnEnable()
        {
            CacheMotes();
        }

        private void CacheMotes()
        {
            // 只收集直接挂在 PageVisual 下的光点面片；GlowAura 等其它子物体不参与动画
            var found = new List<Transform>();
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                MeshRenderer renderer = child.GetComponent<MeshRenderer>();
                if (renderer == null)
                    continue;

                found.Add(child);
                if (particleMaterial != null)
                    renderer.sharedMaterial = particleMaterial;
            }

            motes = found.ToArray();
        }

        private void Update()
        {
            if (motes == null || motes.Length == 0)
                CacheMotes();

            if (motes == null || motes.Length == 0)
                return;

            float t = Time.time * speed;
            int count = Mathf.Min(moteCount, motes.Length);

            for (int i = 0; i < count; i++)
            {
                Transform mote = motes[i];
                if (mote == null)
                    continue;

                // 从 0 调回正数时重新启用；否则 SetActive(false) 后永远回不来
                if (!mote.gameObject.activeSelf)
                    mote.gameObject.SetActive(true);

                float phase = i * 1.73f;
                float life = Mathf.Repeat(t + i * 0.23f, 1f);

                // 起始点仍在纸面上沿；上升方向改为世界 Y 轴，不再沿纸面平面的局部 Y
                float x = Mathf.Sin(life * 6.2831853f * 1.2f + phase)
                          * spread * (0.35f + 0.65f * life);
                float z = zOffset + Mathf.Cos(life * 6.2831853f * 0.8f + phase) * 0.02f;
                Vector3 surfaceLocal = new Vector3(x, baseHeight, z);
                Vector3 worldPosition = transform.TransformPoint(surfaceLocal)
                                      + Vector3.up * (life * riseHeight);

                // 出生/消失时缩小，生命周期中间保持稳定大小
                float birthFade = Mathf.Lerp(0.35f, 1f, Mathf.Sin(life * Mathf.PI));

                // 独立于上升速度的呼吸：默认 ±35%，速度可调
                float breath = 1f + Mathf.Sin(Time.time * breathingSpeed * 6.2831853f + phase)
                                    * breathingAmount;

                // 每颗光点有稳定的随机大小，并且修改“大小随机”时实时生效
                float n = Mathf.PerlinNoise(i * 0.37f + 1.3f, 0.71f);
                float sizeMultiplier = Mathf.Lerp(1f - sizeVariation * 0.5f, 1f + sizeVariation * 0.5f, n);

                float size = moteSize * sizeMultiplier * birthFade * breath;
                size = Mathf.Max(0f, size);

                mote.position = worldPosition;
                mote.localScale = new Vector3(size, size, size);
                mote.localRotation = Quaternion.identity;
            }

            // 数量调小或为 0 时只缩到 0，不 SetActive(false)，
            // 这样对象不会从场景里“消失”，再调大数量时能立刻恢复
            for (int i = count; i < motes.Length; i++)
            {
                if (motes[i] != null)
                    motes[i].localScale = Vector3.zero;
            }
        }
    }
}

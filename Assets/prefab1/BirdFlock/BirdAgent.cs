using UnityEngine;

namespace StillTime.Birds
{
    public enum BirdState
    {
        Roam,
        Attack,
        Return,
        Disperse
    }

    /// <summary>
    /// 单只鸟的运行时数据。位置/速度/攻击状态由 BirdFlockController 统一驱动，
    /// 这里只负责朝向和一点点攻击反馈，方便先拿白色 Cube 做原型。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BirdAgent : MonoBehaviour
    {
        [HideInInspector] public Vector3 velocity;
        [HideInInspector] public BirdState state = BirdState.Roam;
        [HideInInspector] public float phase;
        [HideInInspector] public float noiseSeed;
        [HideInInspector] public float orbitRadius;
        [HideInInspector] public int orbitDirection = 1;
        [HideInInspector] public Vector3 attackOffset;
        [HideInInspector] public float attackAngle;
        [HideInInspector] public float attackHeightJitter;
        [HideInInspector] public float attackPlaneY;
        [HideInInspector] public bool hasAttackPlane;
        [HideInInspector] public float attackTransitionTimer;
        [HideInInspector] public float attackCooldown;
        [HideInInspector] public float attackFlash;
        [HideInInspector] public float retreatTimer;
        [HideInInspector] public Vector3 wanderTarget;
        [HideInInspector] public float wanderTimer;
        [HideInInspector] public Vector3 returnTarget;
        [HideInInspector] public float returnTimer;
        [HideInInspector] public Vector3 disperseTarget;

        private float baseSize = 0.28f;
        private float sizeMultiplier = 1f;
        private Renderer[] renderers;
        private Animation wingAnimation;
        private MaterialPropertyBlock propertyBlock;

        public void Initialize(float size, float phaseValue, float seed, float sizeJitter = 1f)
        {
            baseSize = Mathf.Max(0.02f, size);
            sizeMultiplier = Mathf.Max(0.05f, sizeJitter);
            phase = phaseValue;
            noiseSeed = seed;
            transform.localScale = Vector3.one * (baseSize * sizeMultiplier);
            state = BirdState.Roam;
            velocity = Random.onUnitSphere;
            velocity.y *= 0.25f;
            orbitDirection = Random.value < 0.5f ? -1 : 1;
            attackOffset = Random.insideUnitSphere;
            attackAngle = Random.Range(0f, Mathf.PI * 2f);
            attackHeightJitter = Random.Range(-1f, 1f);
            attackCooldown = Random.Range(0.1f, 1.2f);
            attackFlash = 0f;
            retreatTimer = 0f;
            wanderTimer = 0f;
            wanderTarget = transform.position;
            returnTarget = transform.position;
            returnTimer = 0f;
        }

        public void SetSize(float size)
        {
            baseSize = Mathf.Max(0.02f, size);
            transform.localScale = Vector3.one * (baseSize * sizeMultiplier);
        }

        /// <summary>
        /// Gives this bird its own wingbeat start point, in normalized clip time.
        /// 0 = the same frame as every other bird; 1 = a full random cycle offset.
        /// </summary>
        public void SetWingPhase(float normalizedTime)
        {
            if (wingAnimation == null)
                wingAnimation = GetComponentInChildren<Animation>(true);
            if (wingAnimation == null || wingAnimation.clip == null)
                return;

            AnimationState state = wingAnimation[wingAnimation.clip.name];
            if (state == null)
                return;

            state.normalizedTime = Mathf.Repeat(normalizedTime, 1f);
        }

        public void TickVisual(float deltaTime)
        {
            if (velocity.sqrMagnitude > 0.0001f)
            {
                Vector3 forward = velocity.normalized;
                Quaternion target = Quaternion.LookRotation(forward, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    target,
                    1f - Mathf.Exp(-10f * deltaTime));
            }

            if (attackFlash > 0f)
            {
                attackFlash = Mathf.Max(0f, attackFlash - deltaTime * 5f);
                float pulse = 1f + attackFlash * 0.35f;
                transform.localScale = Vector3.one * (baseSize * sizeMultiplier * pulse);
            }
            else
            {
                transform.localScale = Vector3.one * (baseSize * sizeMultiplier);
            }
        }

        public void PlayAttackFlash()
        {
            attackFlash = 0.18f;
        }

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            propertyBlock = new MaterialPropertyBlock();
        }

        /// <summary>
        /// 让鸟在受击/攻击时闪一下白，不依赖特定材质属性；
        /// 没有 _EmissionColor 的材质会静默跳过。
        /// </summary>
        public void SetEmission(Color color)
        {
            if (renderers == null || propertyBlock == null) return;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_EmissionColor", color);
                r.SetPropertyBlock(propertyBlock);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace StillTime.Birds
{
    public enum BirdFlightMode
    {
        绕圈,
        漂浮,
        漫游
    }

    /// <summary>
    /// Optional runtime interface for future gameplay code (for example an E key
    /// ability) to trigger the flock's scatter state without depending on the
    /// concrete controller type.
    /// </summary>
    public interface IBirdFlockDisperse
    {
        void Disperse();
        bool IsDispersing { get; }
    }

    /// <summary>
    /// 一个区域内的小鸟群。
    /// 参考 NanoShiki/ComputeShaderFlocking 的 boids 思路（分离/对齐/聚合 + 目标吸引），
    /// 但这里是 CPU 版：数量不大时更方便做每只鸟的攻击状态、命中事件和调试。
    ///
    /// 区域 = 一个 public BoxCollider（场景里放一个 Cube / 空物体都行）。
    /// 鸟会在区域内绕圈/漂浮/漫游；玩家进入检测范围后飞向玩家，命中时触发 onBirdAttack。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BirdFlockController : MonoBehaviour, IBirdFlockDisperse
    {
        [Header("区域 / 预制体")]
        [Tooltip("鸟群的飞行区域。场景里放一个 Cube，去掉 MeshRenderer，只留 BoxCollider，拖到这里。")]
        [InspectorName("飞行区域")]
        public BoxCollider flightArea;
        [InspectorName("鸟预制体")]
        public Transform birdPrefab;

        [Header("攻击范围")]
        [Tooltip("玩家进入这个立方体范围就会被攻击；留空则使用检测半径的球形范围。")]
        [InspectorName("攻击范围")]
        public BoxCollider attackArea;

        [Tooltip("留空会自动找标签为 Player 的物体。")]
        [InspectorName("玩家")]
        public Transform player;

        [Header("玩家目标点")]
        [Tooltip("可选：拖入玩家模型下方的空物体。鸟会扑向这个点，而不是玩家中心；不填则使用玩家中心。")]
        [InspectorName("玩家目标点")]
        public Transform playerTarget;

        [Tooltip("可选：给 Player Target 挂一个 Collider 后拖到这里。鸟会被挡在碰撞体表面，碰到表面就算攻击命中。留空会自动尝试从 Player Target / Player 找 Collider。")]
        [InspectorName("攻击目标碰撞体")]
        public Collider attackTargetCollider;

        [Header("鸟群")]
        [InspectorName("鸟数量")]
        [Range(1, 100)] public int birdCount = 12;
        [InspectorName("飞行模式")]
        public BirdFlightMode flightMode = BirdFlightMode.绕圈;
        [Tooltip("鸟的翼展 / 角色高度。0.25 约等于角色高度的四分之一；范围 0–5。")]
        [InspectorName("鸟尺寸比例")]
        [Range(0f, 5f)] public float birdSizeFromPlayer = 0.25f;
        [Tooltip("在自动尺寸上的额外缩放倍率。1 = 原始大小，2 = 两倍大。")]
        [InspectorName("鸟尺寸缩放")]
        [Range(0.1f, 5f)] public float birdSizeScale = 1f;
        [Tooltip("每只鸟尺寸的随机范围比例。0 = 全部一样大；0.2 = 每只鸟在 ±20% 内随机。")]
        [InspectorName("鸟尺寸随机")]
        [Range(0f, 0.8f)] public float birdSizeRandom = 0.18f;
        [Tooltip("每只鸟振翅动画的起始相位随机范围。0 = 全部同步；1 = 每只鸟随机错开整个循环。")]
        [InspectorName("振翅相位随机")]
        [Range(0f, 1f)] public float wingPhaseRandom = 1f;
        [Tooltip("找不到角色时使用的高度，用来估算鸟的大小。")]
        [InspectorName("备用角色高度")]
        [Min(0.05f)] public float fallbackPlayerHeight = 0.85f;

        [Header("飞行高度（相对区域中心）")]
        [Tooltip("在区域中心之上的高度偏移。")]
        [InspectorName("飞行高度")]
        public float flightHeight = 0.5f;
        [Tooltip("每只鸟的高度随机范围。")]
        [InspectorName("高度随机")]
        [Min(0f)] public float heightVariation = 0.35f;
        [Tooltip("上下浮动幅度。")]
        [InspectorName("上下浮动")]
        [Min(0f)] public float heightBob = 0.15f;
        [InspectorName("浮动速度")]
        [Min(0f)] public float bobSpeed = 1.2f;

        [Header("鸟群行为")]
        [InspectorName("最大速度")]
        [Min(0.1f)] public float maxSpeed = 2.4f;
        [InspectorName("转向速度")]
        [Min(0.1f)] public float turnSpeed = 4.0f;
        [InspectorName("邻居半径")]
        [Min(0.1f)] public float neighborRadius = 1.6f;
        [InspectorName("分离半径")]
        [Min(0.05f)] public float separationRadius = 0.55f;
        [InspectorName("分离权重")]
        [Range(0f, 4f)] public float separationWeight = 1.35f;
        [InspectorName("对齐权重")]
        [Range(0f, 4f)] public float alignmentWeight = 0.8f;
        [InspectorName("聚合权重")]
        [Range(0f, 4f)] public float cohesionWeight = 0.7f;
        [InspectorName("边界回推")]
        [Range(0f, 4f)] public float boundsWeight = 2.2f;
        [InspectorName("高度回正")]
        [Range(0f, 4f)] public float heightWeight = 1.4f;
        [InspectorName("随机扰动")]
        [Range(0f, 2f)] public float wanderStrength = 0.35f;
        [Tooltip("鸟和区域边界保持的最小距离。")]
        [InspectorName("区域边距")]
        [Min(0f)] public float areaMargin = 0.35f;

        [Header("绕圈模式")]
        [Tooltip("绕圈半径 = 区域短边的一半 × 此值。")]
        [InspectorName("绕圈半径比例")]
        [Range(0.1f, 1f)] public float orbitRadiusFactor = 0.62f;
        [Tooltip("绕圈角速度（度/秒）。")]
        [InspectorName("绕圈速度")]
        public float orbitSpeed = 38f;
        [InspectorName("绕圈回正")]
        [Range(0f, 2f)] public float orbitSeek = 0.75f;

        [Header("漂浮模式")]
        [InspectorName("漂浮散布")]
        [Min(0.1f)] public float floatSpread = 1.4f;
        [InspectorName("漂浮起伏速度")]
        [Min(0f)] public float floatBobSpeed = 0.45f;

        [Header("漫游模式")]
        [InspectorName("漫游半径比例")]
        [Range(0.1f, 1f)] public float roamRadiusFactor = 0.75f;
        [InspectorName("漫游换点时间")]
        [Min(0.5f)] public float roamRetargetTime = 3.0f;

        [Header("攻击")]
        [Tooltip("仅在没有指定攻击范围时使用：玩家离飞行区域多近开始攻击。")]
        [InspectorName("检测半径（备用）")]
        [Min(0.1f)] public float detectionRadius = 4.0f;
        [Tooltip("扑击/啄击时的速度倍率。")]
        [InspectorName("扑击速度倍率")]
        [Min(0.1f)] public float attackSpeedMultiplier = 1.6f;
        [Tooltip("进入攻击时飞向玩家、离开攻击时返回巡航位置的速度倍率。1 = 正常，0.5 = 慢一半，2 = 快一倍。")]
        [InspectorName("攻击转场速度")]
        [Range(0.1f, 5f)] public float attackTransitionSpeed = 1f;
        [Tooltip("攻击接近时，刚进入攻击范围的最低速度倍率。")]
        [InspectorName("攻击起始速度")]
        [Range(0.01f, 1f)] public float attackApproachMinSpeed = 0.2f;
        [Tooltip("攻击接近的加速指数。1 = 线性；大于 1 前段慢、末段快，越大加速越突然。")]
        [InspectorName("攻击加速指数")]
        [Range(0.1f, 8f)] public float attackApproachExponent = 2f;
        [Tooltip("鸟围绕玩家时的半径随机/角度扰动。")]
        [InspectorName("攻击散布")]
        [Min(0f)] public float attackSpread = 0.2f;
        [Tooltip("攻击时鸟跟随玩家移动的延迟（秒）。0 = 立即跟随，越大越慢、越滞后。")]
        [InspectorName("攻击跟随延迟")]
        [Range(0f, 1.5f)] public float attackFollowDelay = 0.25f;
        [Tooltip("攻击时相对攻击目标中心平面的高度偏移（米）。0 = 目标中心所在水平面，正值向上。")]
        [InspectorName("攻击高度")]
        public float attackHeight = 0f;
        [Tooltip("攻击时每只鸟相对攻击高度的高度随机范围（米）。0 = 全部在同一高度。")]
        [InspectorName("攻击高度随机")]
        [Min(0f)] public float attackHeightRandom = 0.2f;
        [Tooltip("攻击时围绕玩家的小圈半径。")]
        [InspectorName("攻击环绕半径")]
        [Min(0.05f)] public float attackOrbitRadius = 0.45f;
        [Tooltip("攻击时分离力的缩放。越小鸟越敢挤在玩家身边；0 = 完全允许重叠。")]
        [InspectorName("攻击时分离强度")]
        [Range(0f, 1f)] public float attackSeparationScale = 0.05f;
        [Tooltip("啄击时向玩家中心深入的量：0=不深入，1=到中心。")]
        [InspectorName("啄击深入")]
        [Range(0f, 1f)] public float peckAmount = 0.90f;
        [Tooltip("啄击来回速度。")]
        [InspectorName("啄击速度")]
        [Min(0.1f)] public float peckSpeed = 3.5f;
        [Tooltip("没有攻击目标 Collider 时的备用命中距离：鸟中心到玩家中心。有 Collider 时改用“攻击表面距离”。")]
        [InspectorName("命中距离")]
        [Min(0.05f)] public float attackHitDistance = 0.32f;
        [Tooltip("有攻击目标 Collider 时，鸟中心与 Collider 表面保持的距离（米）。越小越贴近角色。")]
        [InspectorName("攻击表面距离")]
        [Min(0f)] public float attackSurfaceDistance = 0.03f;
        [Tooltip("同一只鸟两次啄击命中间隔。")]
        [InspectorName("啄击间隔")]
        [Min(0.1f)] public float attackInterval = 0.35f;
        [Tooltip("命中后的小幅回弹，不是把鸟弹回区域。")]
        [InspectorName("啄击回弹")]
        [Min(0f)] public float attackKnockback = 0.6f;
        [Tooltip("仅在没有指定攻击范围时使用：玩家离开后多留一点缓冲。")]
        [InspectorName("返回缓冲（备用）")]
        [Min(0f)] public float returnHysteresis = 0.8f;

        [Header("驱散")]
        [Tooltip("驱散状态持续时间（秒）。鸟会先飞到飞行区域边缘，并在边缘保持到时间结束。")]
        [InspectorName("驱散持续时间")]
        [Min(0.1f)] public float disperseDuration = 2.5f;
        [Tooltip("驱散时飞向边缘的速度倍率。")]
        [InspectorName("驱散速度倍率")]
        [Range(0.1f, 5f)] public float disperseSpeedMultiplier = 1.8f;
        [Tooltip("驱散结束后是否飞回正常巡航区域。关闭则直接切回巡航。")]
        [InspectorName("驱散后返回")]
        public bool returnAfterDisperse = true;
        [Tooltip("测试开关：运行时直接按空格触发一次驱散。正式接入技能后可关闭。")]
        [InspectorName("空格测试驱散")]
        public bool enableSpaceDisperseTest = true;
        [InspectorName("驱散开始")]
        public UnityEvent onDisperseStarted;
        [InspectorName("驱散结束")]
        public UnityEvent onDisperseFinished;

        [Header("事件")]
        [Tooltip("任意一只鸟命中玩家时触发，可在这里接伤害/音效/屏幕效果。")]
        [InspectorName("鸟命中玩家时")]
        public UnityEvent onBirdAttack;

        [Header("调试")]
        [InspectorName("绘制辅助线")]
        public bool drawGizmos = true;

        public event Action<BirdAgent> BirdAttacked;

        private readonly List<BirdAgent> birds = new List<BirdAgent>();
        private Transform birdsRoot;
        private Bounds cachedBounds;
        private float playerHeight;
        private float currentBirdSize;
        private bool playerAlert;
        private Collider activeAttackCollider;
        private Vector3 attackFollowCenter;
        private Vector3 attackFollowVelocity;
        private bool attackFollowReady;
        private bool disperseActive;
        private float disperseTimer;

        private void Start()
        {
            ResolvePlayer();
            playerHeight = ResolvePlayerHeight();
            currentBirdSize = Mathf.Max(0.03f, playerHeight * birdSizeFromPlayer * birdSizeScale);
            BuildFlock();
        }

        private void Update()
        {
            if (birdPrefab == null) return;

            if (player == null)
                ResolvePlayer();

            if (birdCount != birds.Count)
                BuildFlock();

            if (birds.Count == 0) return;

            Bounds bounds = GetFlightBounds();
            cachedBounds = bounds;

            bool hasTarget = playerTarget != null || player != null;
            if (!hasTarget)
            {
                playerAlert = false;
            }
            else
            {
                Vector3 targetPosition = GetPlayerPosition();

                // 优先用攻击范围 Cube；没有指定时退回球形 Detection Radius。
                if (attackArea != null && attackArea.enabled)
                {
                    playerAlert = attackArea.bounds.Contains(targetPosition);
                }
                else
                {
                    Vector3 closest = bounds.ClosestPoint(targetPosition);
                    float distanceToArea = Vector3.Distance(targetPosition, closest);
                    playerAlert = distanceToArea <= detectionRadius + (playerAlert ? returnHysteresis : 0f);
                }
            }

            playerHeight = ResolvePlayerHeight();
            float desiredBirdSize = Mathf.Max(0.03f, playerHeight * birdSizeFromPlayer * birdSizeScale);
            if (!Mathf.Approximately(desiredBirdSize, currentBirdSize))
            {
                currentBirdSize = desiredBirdSize;
                for (int i = 0; i < birds.Count; i++)
                    birds[i].SetSize(currentBirdSize);
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (enableSpaceDisperseTest
                && Keyboard.current != null
                && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Disperse();
            }

            Vector3 rawPlayerCenter = GetPlayerCenter();
            bool attackingForFollow = playerAlert && hasTarget;
            UpdateAttackFollow(rawPlayerCenter, attackingForFollow, dt);
            Vector3 playerCenter = attackFollowReady ? attackFollowCenter : rawPlayerCenter;
            activeAttackCollider = ResolveAttackCollider();

            if (disperseActive)
            {
                disperseTimer -= dt;
                if (disperseTimer <= 0f)
                    EndDisperse();
            }

            for (int i = 0; i < birds.Count; i++)
                UpdateBird(birds[i], bounds, dt, playerCenter);
        }

        [ContextMenu("重建鸟群")]
        public void BuildFlock()
        {
            if (birdsRoot != null)
            {
                if (Application.isPlaying) Destroy(birdsRoot.gameObject);
                else DestroyImmediate(birdsRoot.gameObject);
            }

            birds.Clear();
            if (birdPrefab == null) return;

            birdCount = Mathf.Clamp(birdCount, 1, 100);
            playerHeight = ResolvePlayerHeight();
            currentBirdSize = Mathf.Max(0.03f, playerHeight * birdSizeFromPlayer * birdSizeScale);

            birdsRoot = new GameObject("Birds").transform;
            birdsRoot.SetParent(transform, false);

            Bounds bounds = GetFlightBounds();
            cachedBounds = bounds;

            for (int i = 0; i < birdCount; i++)
            {
                Transform t = Instantiate(birdPrefab, birdsRoot);
                t.name = $"Bird_{i:00}";
                BirdAgent agent = t.GetComponent<BirdAgent>();
                if (agent == null) agent = t.gameObject.AddComponent<BirdAgent>();

                Vector3 spawn = RandomPointInBounds(bounds, areaMargin);
                spawn.y = Mathf.Max(RandomHeight(bounds), bounds.min.y);
                Transform avoidTarget = playerTarget != null ? playerTarget : player;
                if (avoidTarget != null)
                {
                    Vector3 playerPos = avoidTarget.position;
                    Vector3 away = spawn - playerPos;
                    if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
                    if (away.magnitude < playerHeight * 1.2f)
                        spawn = playerPos + away.normalized * playerHeight * 1.2f;
                }

                t.position = spawn;
                float sizeJitter = birdSizeRandom > 0f
                    ? Random.Range(1f - birdSizeRandom, 1f + birdSizeRandom)
                    : 1f;
                agent.Initialize(
                    currentBirdSize,
                    Random.Range(0f, Mathf.PI * 2f),
                    Random.value,
                    sizeJitter);
                agent.SetWingPhase(Random.value * wingPhaseRandom);
                agent.orbitRadius = GetOrbitRadius(bounds) * Random.Range(0.8f, 1.1f);
                // 均匀分到玩家周围的槽位，进入攻击时自然形成包围
                agent.attackAngle = (i / (float)birdCount) * Mathf.PI * 2f
                    + Random.Range(-0.18f, 0.18f);
                agent.velocity = Random.onUnitSphere * maxSpeed * 0.35f;
                agent.velocity.y = 0f;

                if (disperseActive)
                {
                    agent.state = BirdState.Disperse;
                    agent.disperseTarget = PickDisperseTarget(i, bounds);
                }

                birds.Add(agent);
            }
        }

        public void SetBirdCount(int count)
        {
            birdCount = Mathf.Clamp(count, 1, 100);
            if (Application.isPlaying) BuildFlock();
        }

        public bool IsDispersing => disperseActive;

        /// <summary>
        /// Public gameplay entry point. Bind this to an input action (for example
        /// E) or call it from an ability; no knowledge of the states inside is
        /// required.
        /// </summary>
        public void Disperse()
        {
            BeginDisperse(disperseDuration);
        }

        [ContextMenu("测试驱散")]
        public void BeginDisperse()
        {
            BeginDisperse(disperseDuration);
        }

        public void BeginDisperse(float duration)
        {
            disperseActive = true;
            disperseTimer = Mathf.Max(0.1f, duration);

            if (birds.Count > 0)
            {
                Bounds bounds = GetFlightBounds();
                for (int i = 0; i < birds.Count; i++)
                {
                    BirdAgent bird = birds[i];
                    if (bird == null) continue;
                    bird.state = BirdState.Disperse;
                    bird.disperseTarget = PickDisperseTarget(i, bounds);
                    bird.hasAttackPlane = false;
                    bird.attackTransitionTimer = 0f;
                }
            }

            onDisperseStarted?.Invoke();
        }

        public void CancelDisperse()
        {
            EndDisperse();
        }

        private void EndDisperse()
        {
            if (!disperseActive)
                return;

            disperseActive = false;
            disperseTimer = 0f;
            Bounds bounds = GetFlightBounds();

            for (int i = 0; i < birds.Count; i++)
            {
                BirdAgent bird = birds[i];
                if (bird == null) continue;

                bird.hasAttackPlane = false;
                bird.attackTransitionTimer = 0f;

                if (returnAfterDisperse)
                {
                    bird.state = BirdState.Return;
                    bird.returnTarget = PickReturnTarget(bird, bounds);
                    bird.returnTimer = 0f;
                }
                else
                {
                    bird.state = BirdState.Roam;
                }
            }

            onDisperseFinished?.Invoke();
        }

        private Vector3 PickDisperseTarget(int index, Bounds bounds)
        {
            float inset = Mathf.Clamp(areaMargin, 0f,
                Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.8f);
            float minX = bounds.min.x + inset;
            float maxX = bounds.max.x - inset;
            float minZ = bounds.min.z + inset;
            float maxZ = bounds.max.z - inset;

            int side = (index + Random.Range(0, 4)) % 4;
            float t = Random.value;
            Vector3 target;

            switch (side)
            {
                case 0:
                    target = new Vector3(minX, 0f, Mathf.Lerp(minZ, maxZ, t));
                    break;
                case 1:
                    target = new Vector3(maxX, 0f, Mathf.Lerp(minZ, maxZ, t));
                    break;
                case 2:
                    target = new Vector3(Mathf.Lerp(minX, maxX, t), 0f, minZ);
                    break;
                default:
                    target = new Vector3(Mathf.Lerp(minX, maxX, t), 0f, maxZ);
                    break;
            }

            float y = bounds.center.y + flightHeight
                + Random.Range(-heightVariation, heightVariation);
            target.y = Mathf.Clamp(y, bounds.min.y, Mathf.Max(bounds.min.y, bounds.max.y - inset));
            return target;
        }

        private Vector3 GetDisperseDesired(BirdAgent bird, Bounds bounds)
        {
            Vector3 toTarget = bird.disperseTarget - bird.transform.position;
            if (toTarget.sqrMagnitude < 0.0025f)
                return Vector3.zero;

            return toTarget.normalized * (maxSpeed * disperseSpeedMultiplier);
        }

        private void UpdateBird(BirdAgent bird, Bounds bounds, float dt, Vector3 playerCenter)
        {
            if (bird == null) return;

            Vector3 pos = bird.transform.position;
            Vector3 velocity = bird.velocity;
            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;

            bool attacking = playerAlert && (playerTarget != null || player != null);
            bool dispersing = disperseActive && disperseTimer > 0f;
            bool wasAttacking = bird.state == BirdState.Attack;

            // Force the approach phase to use the transition speed for a short
            // window. Distance alone is unreliable: some attack areas place the
            // birds almost on top of the player as soon as the player enters.
            if (dispersing)
            {
                bird.attackTransitionTimer = 0f;
            }
            else if (attacking && !wasAttacking)
            {
                bird.attackTransitionTimer = 1.25f;
            }
            else if (!attacking)
            {
                bird.attackTransitionTimer = 0f;
            }
            else
            {
                bird.attackTransitionTimer = Mathf.Max(0f, bird.attackTransitionTimer - dt);
            }

            if (dispersing)
            {
                bird.state = BirdState.Disperse;
            }
            else if (attacking)
            {
                bird.state = BirdState.Attack;
            }
            else if (bird.state == BirdState.Attack)
            {
                // 刚离开攻击范围：不要瞬移，也不要立刻切到绕圈目标；
                // 给每只鸟一个区域内的返航点，平滑飞回去。
                bird.state = BirdState.Return;
                bird.returnTarget = PickReturnTarget(bird, bounds);
                bird.returnTimer = 0f;
            }
            else if (bird.state == BirdState.Return)
            {
                bird.returnTimer += dt;
                if (Vector3.Distance(pos, bird.returnTarget) < 0.25f || bird.returnTimer > 8f)
                    bird.state = BirdState.Roam;
            }
            else
            {
                bird.state = BirdState.Roam;
            }

            if (!attacking || dispersing)
                bird.hasAttackPlane = false;

            if (bird.attackCooldown > 0f)
                bird.attackCooldown -= dt;

            Vector3 desired;

            if (bird.state == BirdState.Disperse)
            {
                desired = GetDisperseDesired(bird, bounds);
            }
            else if (attacking)
            {
                desired = GetAttackDesired(bird, pos, dt, playerCenter);
            }
            else if (bird.state == BirdState.Return)
            {
                desired = GetReturnDesired(bird, bounds, pos);
            }
            else
            {
                desired = GetRoamDesired(bird, bounds, dt);
                desired += GetBoundsForce(pos, bounds);
            }

            // ---- boids: separation / alignment / cohesion ----
            Vector3 separation = Vector3.zero;
            Vector3 alignment = Vector3.zero;
            Vector3 cohesion = Vector3.zero;
            int neighbors = 0;

            float neighborSqr = neighborRadius * neighborRadius;
            float separationSqr = separationRadius * separationRadius;

            for (int i = 0; i < birds.Count; i++)
            {
                BirdAgent other = birds[i];
                if (other == null || other == bird) continue;

                Vector3 offset = pos - other.transform.position;
                float sqr = offset.sqrMagnitude;
                if (sqr > neighborSqr) continue;

                if (sqr < separationSqr && sqr > 0.0001f)
                    separation += offset / sqr;

                alignment += other.velocity;
                cohesion += other.transform.position;
                neighbors++;
            }

            if (neighbors > 0)
            {
                Vector3 cohesionCenter = cohesion / neighbors;
                Vector3 cohesionDir = cohesionCenter - pos;
                alignment /= neighbors;

                float speed = attacking ? maxSpeed * attackSpeedMultiplier : maxSpeed;
                // 攻击时大幅降低分离力：否则鸟会被彼此推开，永远挤不到玩家身边。
                float flockScale = attacking ? 0.15f : 1f;
                float separationScale = attacking ? attackSeparationScale : 1f;
                if (separation.sqrMagnitude > 0.0001f)
                    desired += separation.normalized * speed * separationWeight * separationScale;
                if (alignment.sqrMagnitude > 0.0001f)
                    desired += alignment.normalized * speed * alignmentWeight * flockScale;
                if (cohesionDir.sqrMagnitude > 0.0001f)
                    desired += cohesionDir.normalized * speed * cohesionWeight * flockScale;
            }

            // wander / organic motion
            if (!attacking && bird.state == BirdState.Roam)
            {
                float n = Time.time * 0.35f + bird.noiseSeed * 10f;
                desired += new Vector3(
                    Mathf.PerlinNoise(n, bird.noiseSeed * 5f) - 0.5f,
                    (Mathf.PerlinNoise(n + 17f, bird.noiseSeed * 7f) - 0.5f) * 0.35f,
                    Mathf.PerlinNoise(n + 31f, bird.noiseSeed * 9f) - 0.5f)
                    * maxSpeed * wanderStrength;
            }

            // 高度：攻击时由玩家目标控制，平时锁在设定高度
            if (!attacking)
            {
                float targetY = center.y + flightHeight
                    + Mathf.Sin(Time.time * bobSpeed + bird.noiseSeed * 12f) * heightBob;
                targetY = Mathf.Max(targetY, bounds.min.y);
                desired.y += (targetY - pos.y) * heightWeight;
            }

            // Speed of the approach/return transition. Once a bird is close to
            // the attack orbit it switches back to normal attack speed.
            bool engaging = bird.state == BirdState.Attack;
            bool returning = bird.state == BirdState.Return;

            float distanceToPlayer = Vector3.Distance(pos, GetPlayerCenter());
            bool approaching = engaging
                && (bird.attackTransitionTimer > 0f
                    || distanceToPlayer > Mathf.Max(1f, attackOrbitRadius * 3f));
            float transitionMultiplier = dispersing
                ? 1f
                : ((returning || approaching) ? attackTransitionSpeed : 1f);

            float attackCurveMultiplier = 1f;
            if (engaging)
            {
                float range = Mathf.Max(1f, attackOrbitRadius * 4f);
                float progress = 1f - Mathf.Clamp01(distanceToPlayer / range);
                float exponent = Mathf.Max(0.01f, attackApproachExponent);
                float shaped = Mathf.Pow(progress, exponent);
                attackCurveMultiplier = Mathf.Lerp(
                    attackApproachMinSpeed,
                    1f,
                    shaped);
            }

            float speedMultiplier = transitionMultiplier * attackCurveMultiplier;
            float baseSpeed = dispersing
                ? maxSpeed * disperseSpeedMultiplier
                : (attacking ? maxSpeed * attackSpeedMultiplier : maxSpeed);

            // 速度平滑 + 限速
            float maxAllowed = baseSpeed * speedMultiplier;
            if (!dispersing)
                desired *= speedMultiplier;
            desired = Vector3.ClampMagnitude(desired, maxAllowed);
            float smooth = 1f - Mathf.Exp(-turnSpeed * dt);
            velocity = Vector3.Lerp(velocity, desired, smooth);
            velocity = Vector3.ClampMagnitude(velocity, maxAllowed);

            pos += velocity * dt;

            // Birds are never allowed inside the attack target's collider. This is
            // a hard positional correction, independent of steering/boids.
            if (engaging && activeAttackCollider != null)
                ResolveAttackCollider(bird, ref pos, ref velocity);

            // Smooth the attack-height and area constraints instead of snapping.
            // With Height=0 and Height Random=0 the birds converge onto the
            // target collider's center plane over a few frames.
            float transitionBlend = 1f - Mathf.Exp(-Mathf.Max(2f, turnSpeed) * dt);

            if (engaging && bird.hasAttackPlane)
                pos.y = Mathf.Lerp(pos.y, bird.attackPlaneY, transitionBlend);

            // Keep attack positions inside the attack trigger volume and keep
            // cruise positions above the flight box's bottom face. The floor is
            // derived from the active area, not a separate global setting.
            if (engaging && TryGetAttackBounds(out Bounds attackBounds))
            {
                Vector3 clamped = ClampToBounds(pos, attackBounds);
                pos = Vector3.Lerp(pos, clamped, transitionBlend);
            }

            float stateFloor = engaging ? GetAttackFloor(bounds) : bounds.min.y;
            if (pos.y < stateFloor)
            {
                pos.y = Mathf.Lerp(pos.y, stateFloor, transitionBlend);
                if (velocity.y < 0f) velocity.y = 0f;
            }

            // 不做硬夹取/瞬移：回程和漫游都由转向力平滑拉回区域，
            // 否则离开攻击范围时会出现整群鸟“瞬间吸回一个点”的跳变。
            bird.transform.position = pos;
            bird.velocity = velocity;
            bird.TickVisual(dt);
        }

        private Vector3 PickReturnTarget(BirdAgent bird, Bounds bounds)
        {
            Vector3 center = bounds.center;
            Vector3 target;

            if (flightMode == BirdFlightMode.绕圈)
            {
                float radius = Mathf.Clamp(
                    bird.orbitRadius,
                    0.1f,
                    Mathf.Max(0.1f, Mathf.Min(bounds.extents.x, bounds.extents.z) - areaMargin));
                target = center + new Vector3(
                    Mathf.Cos(bird.phase) * radius,
                    0f,
                    Mathf.Sin(bird.phase) * radius);
            }
            else if (flightMode == BirdFlightMode.漂浮)
            {
                float a = bird.phase;
                float r = Mathf.Min(floatSpread, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.8f);
                target = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }
            else
            {
                target = RandomPointInBounds(bounds, areaMargin);
            }

            float min = bounds.min.y;
            float max = Mathf.Max(min, bounds.max.y - areaMargin);
            target.y = Mathf.Clamp(
                center.y + flightHeight + Mathf.Sin(bird.noiseSeed * 19f) * heightVariation,
                min,
                max);
            return target;
        }

        private Vector3 GetReturnDesired(BirdAgent bird, Bounds bounds, Vector3 pos)
        {
            Vector3 target = bird.returnTarget;
            float min = bounds.min.y;
            float max = Mathf.Max(min, bounds.max.y - areaMargin);
            target.y = Mathf.Clamp(target.y, min, max);

            Vector3 toTarget = target - pos;
            if (toTarget.sqrMagnitude < 0.01f)
                return Vector3.zero;

            return toTarget.normalized * maxSpeed;
        }

        private Vector3 GetRoamDesired(BirdAgent bird, Bounds bounds, float dt)
        {
            Vector3 pos = bird.transform.position;
            Vector3 center = bounds.center;
            Vector3 desired = Vector3.zero;

            switch (flightMode)
            {
                case BirdFlightMode.绕圈:
                {
                    bird.phase += Mathf.Deg2Rad * orbitSpeed * dt * bird.orbitDirection;
                    float radius = Mathf.Clamp(bird.orbitRadius, 0.1f,
                        Mathf.Max(0.1f, Mathf.Min(bounds.extents.x, bounds.extents.z) - areaMargin));
                    Vector3 radial = pos - center;
                    radial.y = 0f;
                    if (radial.sqrMagnitude < 0.001f) radial = Vector3.forward;

                    Vector3 tangent = Vector3.Cross(Vector3.up, radial.normalized) * bird.orbitDirection;
                    Vector3 target = center + new Vector3(Mathf.Cos(bird.phase), 0f, Mathf.Sin(bird.phase)) * radius;
                    Vector3 seek = target - pos;
                    seek.y = 0f;

                    desired = tangent * maxSpeed + Vector3.ClampMagnitude(seek, 1f) * (maxSpeed * orbitSeek);
                    break;
                }

                case BirdFlightMode.漂浮:
                {
                    float t = Time.time * floatBobSpeed + bird.phase;
                    float r = floatSpread * (0.5f + 0.5f * Mathf.Sin(bird.noiseSeed * 13.17f));
                    Vector3 target = center + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * r;
                    target.y = center.y + flightHeight
                        + Mathf.Sin(t * 1.7f + bird.phase) * heightVariation;
                    desired = (target - pos).normalized * maxSpeed;
                    break;
                }

                case BirdFlightMode.漫游:
                default:
                {
                    bird.wanderTimer -= dt;
                    if (bird.wanderTimer <= 0f || !bounds.Contains(bird.wanderTarget))
                    {
                        Vector3 roamExtents = new Vector3(
                            bounds.extents.x * roamRadiusFactor,
                            bounds.extents.y * 0.6f,
                            bounds.extents.z * roamRadiusFactor);
                        bird.wanderTarget = bounds.center + Vector3.Scale(Random.insideUnitSphere, roamExtents);
                        bird.wanderTarget.y = RandomHeight(bounds);
                        bird.wanderTimer = roamRetargetTime * Random.Range(0.7f, 1.3f);
                    }

                    Vector3 target = bird.wanderTarget;
                    desired = (target - pos).normalized * maxSpeed;
                    break;
                }
            }

            return desired;
        }

        private Vector3 GetAttackDesired(BirdAgent bird, Vector3 pos, float dt, Vector3 playerCenter)
        {
            bird.state = BirdState.Attack;

            // 每只鸟围绕玩家占一个槽位；用噪声轻微扰动半径，避免看起来像机械圆环
            float angleNoise = Mathf.PerlinNoise(
                Time.time * 0.18f + bird.noiseSeed * 11.3f,
                bird.noiseSeed * 7.7f) - 0.5f;
            float radiusNoise = Mathf.PerlinNoise(
                bird.noiseSeed * 5.1f,
                Time.time * 0.22f + bird.noiseSeed * 9.3f) - 0.5f;

            float angle = bird.attackAngle + angleNoise * attackSpread * 2.0f;
            // 半径扰动按 orbit radius 比例缩放；否则 radius 很小时 attackSpread 会把鸟推远。
            float radius = Mathf.Max(0.01f,
                attackOrbitRadius * (1f + radiusNoise * attackSpread * 2.0f));

            Vector3 bodyCenter = activeAttackCollider != null
                ? activeAttackCollider.bounds.center
                : playerCenter;
            // Follow the delayed player position for the orbit, but keep the
            // body/collider center current for surface distance and height.
            Vector3 orbitCenter = playerCenter;

            // The attack plane is explicit: 0 = the attack target's center plane.
            // The per-bird random offset is added here, then deliberately re-applied
            // to the final target after the collider surface projection so a small
            // collider cannot flatten all birds back onto one height.
            float desiredAttackY = bodyCenter.y
                + attackHeight
                + bird.attackHeightJitter * attackHeightRandom;
            desiredAttackY = Mathf.Max(desiredAttackY, GetAttackFloor(cachedBounds));
            bird.attackPlaneY = desiredAttackY;
            bird.hasAttackPlane = true;

            Vector3 orbitPoint = orbitCenter + new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius);
            orbitPoint.y = desiredAttackY;

            // 每只鸟不同的啄击相位；来回快速啄
            float peck = 0.5f + 0.5f * Mathf.Sin(Time.time * peckSpeed * 6.2831853f
                                                + bird.phase * 6.2831853f);
            Vector3 target;

            if (activeAttackCollider != null)
            {
                Vector3 surface = GetColliderSurfacePoint(activeAttackCollider, bodyCenter, orbitPoint);
                Vector3 outward = surface - bodyCenter;
                if (outward.sqrMagnitude < 0.0001f)
                    outward = orbitPoint - bodyCenter;
                if (outward.sqrMagnitude < 0.0001f)
                    outward = Vector3.forward;
                outward.Normalize();

                float surfaceDistance = Mathf.Max(0f, attackSurfaceDistance);
                Vector3 safeSurfacePoint = surface + outward * surfaceDistance;
                target = Vector3.Lerp(orbitPoint, safeSurfacePoint, peck * peckAmount);
            }
            else
            {
                target = Vector3.Lerp(orbitPoint, playerCenter, peck * peckAmount);
            }

            target.y = desiredAttackY;
            target.y = Mathf.Max(target.y, GetAttackFloor(cachedBounds));
            if (TryGetAttackBounds(out Bounds attackTargetBounds))
                target = ClampToBounds(target, attackTargetBounds);

            Vector3 toTarget = target - pos;
            bool touchingTarget;

            if (activeAttackCollider != null)
            {
                Vector3 closest = activeAttackCollider.ClosestPoint(pos);
                touchingTarget = Vector3.Distance(pos, closest) <= Mathf.Max(0.001f, attackSurfaceDistance);
            }
            else
            {
                touchingTarget = Vector3.Distance(pos, playerCenter) <= attackHitDistance;
            }

            if (touchingTarget
                && bird.attackCooldown <= 0f
                && peck > 0.55f)
            {
                bird.attackCooldown = attackInterval;
                bird.PlayAttackFlash();
                onBirdAttack?.Invoke();
                BirdAttacked?.Invoke(bird);

                // 碰到攻击目标表面：沿表面法线回弹，避免继续往身体里钻。
                Vector3 recoil = pos - bodyCenter;
                if (recoil.sqrMagnitude < 0.0001f) recoil = Vector3.forward;
                bird.velocity += recoil.normalized * maxSpeed * attackKnockback;
            }

            return toTarget.normalized * (maxSpeed * attackSpeedMultiplier);
        }

        private bool TryGetAttackBounds(out Bounds bounds)
        {
            if (attackArea != null && attackArea.enabled)
            {
                bounds = attackArea.bounds;
                return true;
            }

            bounds = default;
            return false;
        }

        private float GetAttackFloor(Bounds flightBounds)
        {
            return TryGetAttackBounds(out Bounds attackBounds)
                ? attackBounds.min.y
                : flightBounds.min.y;
        }

        private static Vector3 ClampToBounds(Vector3 point, Bounds bounds)
        {
            point.x = Mathf.Clamp(point.x, bounds.min.x, bounds.max.x);
            point.y = Mathf.Clamp(point.y, bounds.min.y, bounds.max.y);
            point.z = Mathf.Clamp(point.z, bounds.min.z, bounds.max.z);
            return point;
        }

        private void UpdateAttackFollow(Vector3 rawCenter, bool attacking, float dt)
        {
            if (!attacking || attackFollowDelay <= 0.0001f)
            {
                attackFollowCenter = rawCenter;
                attackFollowVelocity = Vector3.zero;
                attackFollowReady = true;
                return;
            }

            if (!attackFollowReady)
            {
                attackFollowCenter = rawCenter;
                attackFollowVelocity = Vector3.zero;
                attackFollowReady = true;
                return;
            }

            attackFollowCenter = Vector3.SmoothDamp(
                attackFollowCenter,
                rawCenter,
                ref attackFollowVelocity,
                attackFollowDelay,
                Mathf.Infinity,
                dt);
        }

        private Collider ResolveAttackCollider()
        {
            if (attackTargetCollider != null && attackTargetCollider.enabled)
                return attackTargetCollider;

            if (playerTarget != null)
            {
                Collider c = playerTarget.GetComponent<Collider>();
                if (c == null) c = playerTarget.GetComponentInChildren<Collider>(true);
                if (c != null && c.enabled) return c;
            }

            if (player != null)
            {
                Collider c = player.GetComponent<Collider>();
                if (c == null) c = player.GetComponentInChildren<Collider>(true);
                if (c != null && c.enabled) return c;
            }

            return null;
        }

        private Vector3 GetColliderSurfacePoint(Collider collider, Vector3 center, Vector3 probe)
        {
            Vector3 closest = collider.ClosestPoint(probe);
            if ((closest - probe).sqrMagnitude > 0.000001f)
                return closest;

            // Probe was inside the collider: shoot a point far outside along the
            // same direction and use the surface hit there.
            Vector3 direction = probe - center;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.forward;
            direction.Normalize();

            Vector3 outside = center + direction * (collider.bounds.extents.magnitude + 0.5f);
            return collider.ClosestPoint(outside);
        }

        private void ResolveAttackCollider(BirdAgent bird, ref Vector3 pos, ref Vector3 velocity)
        {
            if (activeAttackCollider == null)
                return;

            Vector3 center = activeAttackCollider.bounds.center;
            Vector3 closest = activeAttackCollider.ClosestPoint(pos);
            float distance = Vector3.Distance(pos, closest);
            float surfaceDistance = Mathf.Max(0f, attackSurfaceDistance);
            if (distance >= surfaceDistance)
                return;

            Vector3 normal;
            if (distance > 0.0001f)
            {
                normal = (pos - closest).normalized;
            }
            else
            {
                normal = pos - center;
                if (normal.sqrMagnitude < 0.0001f)
                    normal = velocity.sqrMagnitude > 0.0001f ? -velocity.normalized : Vector3.forward;
                normal.Normalize();

                Vector3 probe = center + normal * (activeAttackCollider.bounds.extents.magnitude + 0.5f);
                closest = activeAttackCollider.ClosestPoint(probe);
            }

            pos = closest + normal * surfaceDistance;
            velocity = Vector3.ProjectOnPlane(velocity, normal);
        }

        private Vector3 GetBoundsForce(Vector3 pos, Bounds bounds)
        {
            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;
            Vector3 force = Vector3.zero;

            if (extents.x <= 0.001f || extents.y <= 0.001f || extents.z <= 0.001f)
                return force;

            Vector3 normalized = new Vector3(
                (pos.x - center.x) / extents.x,
                (pos.y - center.y) / extents.y,
                (pos.z - center.z) / extents.z);

            float threshold = 0.78f;
            if (Mathf.Abs(normalized.x) > threshold)
                force.x -= Mathf.Sign(normalized.x) * maxSpeed * boundsWeight;
            if (Mathf.Abs(normalized.y) > threshold)
                force.y -= Mathf.Sign(normalized.y) * maxSpeed * boundsWeight;
            if (Mathf.Abs(normalized.z) > threshold)
                force.z -= Mathf.Sign(normalized.z) * maxSpeed * boundsWeight;

            return force;
        }

        private Bounds GetFlightBounds()
        {
            if (flightArea != null && flightArea.enabled)
                return flightArea.bounds;

            return new Bounds(
                transform.position + Vector3.up * 2f,
                new Vector3(8f, 4f, 8f));
        }

        private float GetOrbitRadius(Bounds bounds)
        {
            float shortSide = Mathf.Min(bounds.extents.x, bounds.extents.z) * 2f;
            return Mathf.Max(0.15f, shortSide * 0.5f * orbitRadiusFactor);
        }

        private float RandomHeight(Bounds bounds)
        {
            float height = bounds.center.y + flightHeight
                + Random.Range(-heightVariation, heightVariation);
            float min = bounds.min.y;
            float max = Mathf.Max(min, bounds.max.y - areaMargin);
            return Mathf.Clamp(height, min, max);
        }

        private Vector3 RandomPointInBounds(Bounds bounds, float margin)
        {
            float x = Random.Range(bounds.min.x + margin, bounds.max.x - margin);
            float y = Random.Range(bounds.min.y + margin, bounds.max.y - margin);
            float z = Random.Range(bounds.min.z + margin, bounds.max.z - margin);
            return new Vector3(x, y, z);
        }

        private void ResolvePlayer()
        {
            if (player != null) return;

            GameObject go = null;
            try
            {
                go = GameObject.FindGameObjectWithTag("Player");
            }
            catch (UnityException)
            {
                // 项目里没有 Player Tag 时静默回退到名字查找
            }

            if (go == null) go = GameObject.Find("Player");
            if (go != null) player = go.transform;
        }

        private float ResolvePlayerHeight()
        {
            if (player == null) return Mathf.Max(0.05f, fallbackPlayerHeight);

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) return Mathf.Max(0.05f, controller.height);

            Renderer renderer = player.GetComponentInChildren<Renderer>();
            if (renderer != null) return Mathf.Max(0.05f, renderer.bounds.size.y);

            return Mathf.Max(0.05f, fallbackPlayerHeight);
        }

        private Vector3 GetPlayerPosition()
        {
            if (playerTarget != null) return playerTarget.position;
            if (player != null) return player.position;
            return transform.position;
        }

        private Vector3 GetPlayerCenter()
        {
            if (playerTarget != null) return playerTarget.position;
            if (player == null) return transform.position;

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null)
                return player.TransformPoint(controller.center);

            return player.position + Vector3.up * (playerHeight * 0.55f);
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos) return;

            Bounds bounds = GetFlightBounds();
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.65f);
            Gizmos.DrawWireCube(bounds.center, bounds.size);

            if (attackArea != null && attackArea.enabled)
            {
                Gizmos.color = new Color(1f, 0.18f, 0.12f, 0.75f);
                Gizmos.DrawWireCube(attackArea.bounds.center, attackArea.bounds.size);
            }
            else
            {
                Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.5f);
                Gizmos.DrawWireSphere(bounds.center, detectionRadius);
            }

            if (playerTarget != null || player != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, GetPlayerPosition());
            }
        }
    }
}

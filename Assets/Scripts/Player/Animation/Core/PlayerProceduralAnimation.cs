using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Adds secondary motion on top of the pose evaluated by the player's Animator.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class PlayerProceduralAnimation : MonoBehaviour
{
    [SerializeField, Tooltip("正式角色的完整骨架，含未映射到 Humanoid 的末端骨和装备骨。")]
    private Transform[] skeleton = Array.Empty<Transform>();
    [SerializeField, Tooltip("跟随父骨的背包部件。运行时按骨骼层级先父后子计算。")]
    private SecondaryMotion[] backpack = Array.Empty<SecondaryMotion>();
    [SerializeField, InspectorName("路牌晃动")]
    private PlayerSignSway signSway = new PlayerSignSway();
    private PlayerCC player;
    public IReadOnlyList<Transform> Skeleton => skeleton;

    [Serializable]
    private sealed class SecondaryMotion
    {
        public Transform bone;
        [Min(0.5f)] public float frequency = 3.8f;
        [Range(0.2f, 1f)] public float dampingRatio = 0.7f;
        [Range(0f, 1f)] public float turnLag = 0.45f;
        [Range(0f, 1f)] public float movementLag = 0.32f;
        [Min(0f), Tooltip("最大位移（世界米）。")] public float maxTravel = 0.018f;
        [Range(0f, 25f), Tooltip("最大附加转角（度）。")] public float maxAngle = 7f;

        [NonSerialized] private Vector3 previousAnchor, previousVelocity;
        [NonSerialized] private Quaternion previousRotation;
        [NonSerialized] private Vector3 displacement, velocity, angles, angularVelocity;
        [NonSerialized] private Vector3 inputPosition, outputPosition;
        [NonSerialized] private Quaternion inputRotation, outputRotation;
        [NonSerialized] private bool tracking, applied;

        public void Restore()
        {
            if (!applied || !bone) return;
            // An animation or another writer can already have replaced either channel.
            if (bone.localPosition == outputPosition) bone.localPosition = inputPosition;
            if (bone.localRotation == outputRotation) bone.localRotation = inputRotation;
            applied = false;
        }

        public void Reset()
        {
            Restore();
            tracking = false;
        }

        public void Evaluate(float dt)
        {
            if (!bone || !bone.parent) return;
            inputPosition = bone.localPosition;
            inputRotation = bone.localRotation;
            Vector3 anchor = bone.position;
            Quaternion rotation = bone.rotation;
            Vector3 step = anchor - previousAnchor;
            if (!tracking || dt > 0.12f || step.sqrMagnitude > 2.25f ||
                Quaternion.Angle(previousRotation, rotation) > 100f)
            {
                previousVelocity = displacement = velocity = angles = angularVelocity = Vector3.zero;
                tracking = true;
            }
            else
            {
                Vector3 anchorVelocity = step / dt;
                Vector3 speedChange = Vector3.ClampMagnitude(anchorVelocity - previousVelocity, 12f);
                previousVelocity = anchorVelocity;
                velocity -= movementLag * speedChange;
                angularVelocity -= movementLag * 14f * Vector3.Cross(Vector3.up, speedChange);

                Quaternion turn = rotation * Quaternion.Inverse(previousRotation);
                turn.ToAngleAxis(out float degrees, out Vector3 axis);
                if (degrees > 180f) degrees -= 360f;
                if (Mathf.Abs(degrees) > 0.001f) angles -= turnLag * degrees * axis;

                float omega = 2f * Mathf.PI * Mathf.Clamp(frequency, 0.5f, 15f);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dt * Mathf.Max(120f, omega * 4f)));
                float h = dt / steps;
                for (int i = 0; i < steps; i++)
                {
                    Integrate(ref displacement, ref velocity, maxTravel, omega, h);
                    Integrate(ref angles, ref angularVelocity, maxAngle, omega, h);
                }
            }

            previousAnchor = anchor;
            previousRotation = rotation;
            bone.localPosition = inputPosition + bone.parent.InverseTransformVector(displacement);
            float length = angles.magnitude;
            if (length > 0.001f) bone.rotation = Quaternion.AngleAxis(length, angles / length) * rotation;
            outputPosition = bone.localPosition;
            outputRotation = bone.localRotation;
            applied = true;
        }

        private void Integrate(ref Vector3 offset, ref Vector3 speed, float limit, float omega, float dt)
        {
            speed -= (omega * omega * offset + 2f * dampingRatio * omega * speed) * dt;
            offset += speed * dt;
            if (offset.sqrMagnitude <= limit * limit) return;
            Vector3 outward = offset.normalized;
            offset = outward * limit;
            speed -= Mathf.Max(0f, Vector3.Dot(speed, outward)) * outward;
        }
    }

    private SecondaryMotion[] ordered = Array.Empty<SecondaryMotion>();

    private void Awake()
    {
        player = GetComponentInParent<PlayerCC>();
        signSway.Initialize();
        var active = new List<SecondaryMotion>();
        var seen = new HashSet<Transform>();
        foreach (var motion in backpack)
            if (motion != null && motion.bone && seen.Add(motion.bone)) active.Add(motion);
        active.Sort((a, b) => Depth(a.bone).CompareTo(Depth(b.bone)));
        ordered = active.ToArray();
    }

    private static int Depth(Transform bone)
    {
        int depth = 0;
        for (; bone; bone = bone.parent) depth++;
        return depth;
    }

    private void RestorePose()
    {
        signSway.RestorePose();
        for (int i = ordered.Length - 1; i >= 0; i--) ordered[i].Restore();
    }

    private void Update()
    {
        if (Time.deltaTime > 0f && !PausePanelController.IsPaused) RestorePose();
    }

    private void FixedUpdate()
    {
        if (!PausePanelController.IsPaused) RestorePose();
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || PausePanelController.IsPaused) return;
        foreach (var motion in ordered) motion.Evaluate(dt);

        var brain = player ? player.AnimationBrain : null;
        if (!brain || !brain.isActiveAndEnabled || player.IsDead)
        {
            signSway.Reset();
            return;
        }
        signSway.Tick(dt, brain.ActualHorizontalSpeed, brain.VerticalSpeed);
    }

    private void OnDisable()
    {
        signSway.Reset();
        foreach (var motion in ordered) motion.Reset();
    }
}

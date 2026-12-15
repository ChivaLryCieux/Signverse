using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
internal sealed class PlayerSignSway
{
    [SerializeField, InspectorName("路牌骨（根）")]
    private Transform[] bones = Array.Empty<Transform>();

    [Header("速度突变判定")]
    [SerializeField, Range(0.02f, 0.3f), InspectorName("采样窗口（秒）")]
    private float window = 0.09f;
    [SerializeField, Min(0.1f), InspectorName("水平速度差（米/秒）")]
    private float horizontalThreshold = 3.2f;
    [SerializeField, Min(0.1f), InspectorName("竖直速度差（米/秒）")]
    private float verticalThreshold = 6f;
    [SerializeField, Min(0f), InspectorName("最短触发间隔（秒）")]
    private float cooldown = 0.12f;

    [Header("衰减正弦摆动")]
    [SerializeField, InspectorName("局部旋转轴"), Tooltip("X 轴填 (1,0,0)，反向填 (-1,0,0)。")]
    private Vector3 axis = Vector3.right;
    [SerializeField, Range(0f, 30f), InspectorName("振幅（度）")]
    private float amplitude = 10f;
    [SerializeField, Range(0.5f, 12f), InspectorName("频率（Hz）")]
    private float frequency = 4.2f;
    [SerializeField, Min(0.05f), InspectorName("收敛时间（秒）")]
    private float duration = 0.85f;
    [SerializeField, Range(0f, 0.2f), InspectorName("最大起始错位（秒）")]
    private float startSpread = 0.065f;
    [SerializeField, Range(0f, 0.5f), InspectorName("收敛时间随机比例")]
    private float durationVariation = 0.18f;
    [SerializeField, Range(0f, 0.3f), InspectorName("频率随机比例")]
    private float frequencyVariation = 0.08f;

    private struct Wave
    {
        public double start;
        public float duration;
        public float frequency;
        public float direction;
    }

    private sealed class Sign
    {
        public Transform bone;
        public readonly List<Wave> waves = new List<Wave>(10);
        private Quaternion original, applied;
        private bool rotated;

        public void Restore()
        {
            if (rotated && bone && bone.localRotation == applied)
                bone.localRotation = original;
            rotated = false;
        }

        public void Apply(double time, Vector3 axis, float amplitude)
        {
            float sum = 0f;
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                Wave wave = waves[i];
                float age = (float)(time - wave.start);
                if (age < 0f) continue;
                if (age >= wave.duration)
                {
                    waves.RemoveAt(i);
                    continue;
                }
                // A quadratic envelope reaches zero with zero slope. A second impulse
                // can start at zero while the first still returns to rest.
                float remaining = 1f - age / wave.duration;
                sum += wave.direction * remaining * remaining * Mathf.Sin(2f * Mathf.PI * wave.frequency * age);
            }
            if (!bone || sum == 0f) return;
            original = bone.localRotation;
            float angle = amplitude * Mathf.Clamp(sum, -1f, 1f);
            applied = original * Quaternion.AngleAxis(angle, axis);
            bone.localRotation = applied;
            rotated = true;
        }
    }

    private readonly List<Sign> signs = new List<Sign>(3);
    private readonly Queue<(double time, Vector2 speed)> history = new Queue<(double, Vector2)>(32);
    private readonly System.Random random = new System.Random();
    private double time, nextTrigger;
    private bool aboveThreshold;

    public void Initialize()
    {
        signs.Clear();
        var seen = new HashSet<Transform>();
        foreach (Transform bone in bones)
            if (bone && seen.Add(bone)) signs.Add(new Sign { bone = bone });
    }

    public void Tick(float dt, float horizontal, float vertical)
    {
        if (signs.Count == 0 || dt <= 0f) return;
        time += dt;
        var speed = new Vector2(horizontal, vertical);
        while (history.Count > 0 && time - history.Peek().time > window)
            history.Dequeue();

        // Compare against the whole time window so the threshold is independent
        // of frame rate and includes a reversal that ends near the initial speed.
        float strongest = 0f;
        foreach (var sample in history)
        {
            Vector2 change = speed - sample.speed;
            float x = change.x / horizontalThreshold;
            float y = change.y / verticalThreshold;
            float dominant = Mathf.Abs(x) >= Mathf.Abs(y) ? x : y;
            if (Mathf.Abs(dominant) > Mathf.Abs(strongest)) strongest = dominant;
        }
        history.Enqueue((time, speed));
        bool crossed = Mathf.Abs(strongest) >= 1f;
        if (crossed && !aboveThreshold && time >= nextTrigger)
        {
            Trigger(-Mathf.Sign(strongest));
            SVAudio.Play(SVCue.Backpack, null, Mathf.InverseLerp(.75f, 2.5f, Mathf.Abs(strongest)));
            nextTrigger = time + cooldown;
        }
        aboveThreshold = crossed;

        Vector3 localAxis = axis.sqrMagnitude > 0.000001f ? axis.normalized : Vector3.right;
        foreach (var sign in signs) sign.Apply(time, localAxis, amplitude);
    }

    private void Trigger(float direction)
    {
        // Assign different delay bands on each hit so the same sign doesn't always lead.
        int first = random.Next(signs.Count);
        for (int i = 0; i < signs.Count; i++)
        {
            float delay = i == 0 ? 0f : startSpread * (i - 0.5f * (float)random.NextDouble()) / (signs.Count - 1);
            signs[(first + i) % signs.Count].waves.Add(new Wave
            {
                start = time + delay,
                duration = duration * RandomFactor(durationVariation),
                frequency = frequency * RandomFactor(frequencyVariation),
                direction = direction
            });
        }
    }

    private float RandomFactor(float variation) => 1f + variation * (2f * (float)random.NextDouble() - 1f);

    public void RestorePose()
    {
        foreach (var sign in signs) sign.Restore();
    }

    public void Reset()
    {
        RestorePose();
        foreach (var sign in signs) sign.waves.Clear();
        history.Clear();
        time = nextTrigger = 0;
        aboveThreshold = false;
    }
}

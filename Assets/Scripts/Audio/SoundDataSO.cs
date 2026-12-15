using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(fileName = "NewSound", menuName = "Signverse/音频/声音")]
public class SoundDataSO : ScriptableObject
{
    [InspectorName("主素材")] public AudioClip clip;
    [Min(0), InspectorName("跳过主素材开头 (ms)"), Tooltip("仅用于一次性主素材的前置静音。换录音时先归零，随机候选和循环音不受影响。")]
    public int skipIntroMs;

    public void SkipIntro(AudioSource source)
    {
        if (skipIntroMs <= 0 || loop || !clip || source.clip != clip) return;
        int start = Mathf.RoundToInt(clip.frequency * (skipIntroMs * .001f));
        if (start > 0 && start < clip.samples) source.timeSamples = start;
    }

    [InspectorName("随机候选（包含主素材）")] public AudioClip[] variants;
    [InspectorName("避免连续重复")] public bool avoidRepeat = true;
    [Range(0, 1)] public float volume = .5f;
    [Range(.1f, 3)] public float pitch = 1;
    public bool randomPitch;
    public Vector2 pitchRange = new Vector2(.95f, 1.05f);
    public AudioMixerGroup output;
    public bool loop;
    [Range(0, 256)] public int priority = 128;
    [Range(0, 1)] public float spatialBlend;
    [Min(.01f)] public float minDistance = 3;
    [Min(.01f)] public float maxDistance = 22;
    [Min(1)] public int maxInstances = 4;
    [Min(0)] public float cooldown = .04f;
    [TextArea] public string note;

    [System.Serializable]
    private struct StepTrim
    {
        [InspectorName("录音")] public AudioClip clip;
        [InspectorName("衰减 (dB)"), Range(-30f, 0f)] public float decibels;
    }

    [SerializeField, HideInInspector] private StepTrim[] stepTrims;

    // 按录音匹配，调整随机候选的顺序或换入新素材时不会套用上一条的校准值。
    public float PlaybackVolume(AudioClip selected)
    {
        if (selected && stepTrims != null && stepTrims.Length > 0 && output && output.name == nameof(SVBus.Footstep))
            foreach (var trim in stepTrims)
                if (trim.clip == selected)
                    return volume * Mathf.Pow(10f, trim.decibels / 20f);
        return volume;
    }

    public AudioClip Choose(AudioClip previous)
    {
        AudioClip choice = null;
        int count = 0;
        for (int i = -1; i < (variants?.Length ?? 0); i++)
        {
            var candidate = i < 0 ? clip : variants[i];
            if (!candidate || (avoidRepeat && candidate == previous)) continue;
            if (Random.Range(0, ++count) == 0) choice = candidate;
        }
        if (!choice && previous) return Choose(null);
        return choice;
    }

    public float RollPitch() => Mathf.Clamp(pitch * (randomPitch ?
        Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y)) : 1), .1f, 3);
    public void Play() => SVAudio.Play(this);
}

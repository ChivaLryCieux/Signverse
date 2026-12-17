using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public enum SVBus { BGM, CinematicMusic, Footstep, Movement, Ability, PlayerFoley,
    Interaction, Machinery, Warning, Pickup, GlobalAmbience, LocalAmbience,
    Interface, Tutorial, Narrative, Transition, Cartoon }

[DefaultExecutionOrder(-9000)]
public sealed partial class SVAudio : MonoBehaviour
{
    public static SVAudio Instance { get; private set; }
    public TMPro.TMP_FontAsset font;
    public AudioMixer mixer;
    public SVSoundBank[] banks;
    public SVLevelAudio[] levels;
    [Header("声源预算")]
    [Min(1)] public int player = 6, footsteps = 4, foley = 3, ui = 6, mechanism = 8,
        warning = 4, world = 8, cinematic = 3;

    public string State { get; private set; }
    public string Surface { get; set; }
    public int Dropped { get; private set; }
    public int Requests { get; private set; }
    public bool Teaching { get; set; }
    public bool Dead { get; set; }
    public readonly Dictionary<SVCue, SoundDataSO> cues = new Dictionary<SVCue, SoundDataSO>();
    readonly Dictionary<(AudioClip, SVBus), SoundDataSO> legacy = new Dictionary<(AudioClip, SVBus), SoundDataSO>();
    readonly Dictionary<string, AudioMixerGroup> groups = new Dictionary<string, AudioMixerGroup>();
    readonly Dictionary<string, AudioMixerSnapshot> snapshots = new Dictionary<string, AudioMixerSnapshot>();
    static readonly string[] sliders = { "Master", "Music", "SFX", "Ambience", "UI" };
    readonly float[] values = new float[5];
    SVLevelAudio level;
    PlayerCC scenePlayer;
    float nextAmbient;
    float coverage;
    bool transitioning;
    public static float GetVolume(int i) => Instance.values[i];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Instance) return;
        var prefab = Resources.Load<GameObject>("SV_AudioManager")?.GetComponent<SVAudio>();
        if (prefab) Instantiate(prefab);
        else Debug.LogError("缺少 Resources/SV_AudioManager");
    }

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        foreach (var g in mixer.FindMatchingGroups("")) groups[g.name] = g;
        foreach (var name in new[]{"Gameplay","Narrative","Tutorial","Pause","Transition","Death"})
            snapshots[name] = mixer.FindSnapshot(name);
        foreach (var bank in banks)
        {
            if (!bank || bank.sounds == null) continue;
            foreach (var e in bank.sounds)
            {
                if (e == null || !e.sound) continue;
                if (e.cue != SVCue.Custom) cues[e.cue] = e.sound;
                if (e.legacy) legacy[(e.legacy,Route(e.sound))] = e.sound;
            }
        }
        for (int i=0;i<values.Length;i++) values[i] = Mathf.Clamp01(PlayerPrefs.GetFloat("SV.Volume."+sliders[i],1));
        BuildPools();
        SceneManager.sceneLoaded += Loaded;
    }

    private bool initializedScene;
    void Start()
    {
        // 编辑器关闭场景重载时，初始场景不会发出 sceneLoaded。
        if (!initializedScene) Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        for (int i=0;i<values.Length;i++) SetVolume(i, values[i], false);
        SetCoverage(coverage);
    }
    public void SetVolume(int i, float value, bool save = true)
    {
        values[i] = Mathf.Clamp01(value);
        mixer.SetFloat(sliders[i]+"Volume", Decibels(values[i]));
        if (i == 2) mixer.SetFloat("CinematicVolume", Decibels(values[i]));
        if (save) PlayerPrefs.SetFloat("SV.Volume."+sliders[i], values[i]);
    }
    static float Decibels(float x) => x <= .0001f ? -80f : 20f * Mathf.Log10(x);

    public void SetCoverage(float opacity)
    {
        coverage = Mathf.Clamp01(opacity);
        mixer.SetFloat("WorldFade", Decibels(1f-coverage));
    }
    public void SetTransition(bool value)
    {
        transitioning = value;
        if (!value) SetCoverage(0);
    }

    void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        initializedScene = true;
        Teaching = Dead = false;
        scenePlayer = FindObjectOfType<PlayerCC>();
        foreach (var v in voices)
            if (v.bus != SVBus.Transition && v.bus != SVBus.Cartoon && v.scene != scene.handle) v.Stop();
        // 已摆放的空间循环保留实例距离曲线与音量比例，统一应用 SO 素材。
        foreach (var root in scene.GetRootGameObjects())
        foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
        {
            if (source.outputAudioMixerGroup != Group(SVBus.LocalAmbience)) continue;
            var data = Lookup(source.clip, SVBus.LocalAmbience);
            if (!data || !data.output) continue;
            bool playing = source.isPlaying;
            if (source.clip != data.clip)
            {
                source.clip = data.clip;
                if (playing && source.clip) source.Play();
            }
            source.outputAudioMixerGroup = data.output;
            source.loop = data.loop;
            source.pitch *= data.RollPitch();
            if (source.TryGetComponent<ProximityDistanceSFX>(out var proximity)) proximity.SoundGain = data.volume;
            else source.volume *= data.volume;
        }
        zones.Clear();
        level = System.Array.Find(levels, x=> x && x.sceneIndex == scene.buildIndex);
        ChangeMusic(level ? level.music : null, 1, level ? level.crossfade : .5f);
        if (level)
        {
            if (level.ambience != null)
                foreach (var sound in level.ambience) Play(sound);
            ScheduleAmbient();
        }
        SVVolumePanel.Install(scene.buildIndex);
    }

    void ScheduleAmbient() => nextAmbient = Time.unscaledTime + Mathf.Max(1,Random.Range(level.interval.x,level.interval.y));
    void LateUpdate()
    {
        var panel = InteractionPanelController.Instance;
        string target = transitioning ? "Transition" : PausePanelController.IsPaused ? "Pause" :
            Dead ? "Death" : panel && panel.IsShowingDetail ? "Narrative" : Teaching ? "Tutorial" : "Gameplay";
        if (State != target)
        {
            State = target;
            snapshots[target]?.TransitionTo(target == "Gameplay" ? .4f : .3f);
        }
        if (level && level.randomSounds != null && level.randomSounds.Length>0 &&
            State=="Gameplay" && Time.unscaledTime>=nextAmbient)
        {
            ScheduleAmbient();
            Play(level.randomSounds[Random.Range(0,level.randomSounds.Length)]);
        }
        TickVoices();
        TickMusic();
    }

    void OnDestroy()
    {
        if (Instance!=this) return;
        SceneManager.sceneLoaded -= Loaded;
        Instance = null;
    }

    public static SoundDataSO Sound(SVCue id) =>
        Instance && Instance.cues.TryGetValue(id,out var sound) ? sound : null;
    public static SoundDataSO Lookup(AudioClip clip, SVBus bus=SVBus.BGM) =>
        Instance && clip && Instance.legacy.TryGetValue((clip,bus),out var sound) ? sound : null;
    public static AudioMixerGroup Group(SVBus bus) =>
        Instance && Instance.groups.TryGetValue(bus.ToString(),out var g) ? g : null;
}

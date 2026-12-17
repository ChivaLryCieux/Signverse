using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class SVAudio
{
    sealed class Voice
    {
        public AudioSource source;
        public SoundDataSO sound;
        public SVBus bus;
        public int scene, token;
        public Transform follow;
        public bool tracking;
        public void Stop()
        {
            ++token;
            source.Stop();
            source.clip = null;
            sound = null;
            follow = null;
            tracking = false;
        }
    }

    public readonly struct Handle
    {
        readonly SVAudio owner;
        readonly int index, token;
        internal Handle(SVAudio owner, int index, int token)
        {
            this.owner=owner; this.index=index; this.token=token;
        }
        Voice Current => owner && owner.voices[index].token==token ? owner.voices[index] : null;
        public bool Playing => Current?.source.isPlaying == true;
        public void Stop() => Current?.Stop();
        public void Gain(float amount)
        {
            var v = Current;
            if (v != null) v.source.volume = Mathf.Clamp01(amount * (v.sound ? v.sound.PlaybackVolume(v.source.clip) : 1));
        }
    }
    sealed class History
    {
        public AudioClip previous;
        public double next;
    }
    readonly Dictionary<SoundDataSO,History> history = new Dictionary<SoundDataSO,History>();
    readonly List<Voice> voices = new List<Voice>();
    readonly Dictionary<SVBus,List<int>> pools = new Dictionary<SVBus,List<int>>();
#if UNITY_EDITOR
    public readonly Queue<string> recent = new Queue<string>();
    public readonly HashSet<SVBus> muted = new HashSet<SVBus>();
#endif

    AudioSource MakeSource(string label)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform,false);
        var source=go.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.dopplerLevel=0;
        source.rolloffMode=AudioRolloffMode.Linear;
        return source;
    }

    void Pool(int count, params SVBus[] routes)
    {
        var indices = new List<int>();
        foreach (var route in routes) pools[route]=indices;
        for (int i=0; i<count; i++)
        {
            indices.Add(voices.Count);
            var source=MakeSource(routes[0]+" "+(i+1));
            source.outputAudioMixerGroup=Group(routes[0]);
            voices.Add(new Voice { source=source, bus=routes[0] });
        }
    }
    void BuildPools()
    {
        Pool(player, SVBus.Movement, SVBus.Ability);
        Pool(footsteps, SVBus.Footstep);
        Pool(foley, SVBus.PlayerFoley);
        Pool(ui, SVBus.Interface, SVBus.Tutorial, SVBus.Narrative);
        Pool(mechanism, SVBus.Machinery, SVBus.Interaction);
        Pool(warning, SVBus.Warning);
        Pool(world, SVBus.Pickup, SVBus.GlobalAmbience, SVBus.LocalAmbience);
        Pool(cinematic, SVBus.Transition, SVBus.Cartoon, SVBus.CinematicMusic);
        for (int i=0; i<2; i++)
        {
            music[i]=MakeSource("Music "+(i==0?"A":"B"));
            music[i].outputAudioMixerGroup=Group(SVBus.BGM);
            music[i].priority=20;
        }
    }

    public static Handle Play(SVCue cue, Transform at=null, float gain=1f) => Play(Sound(cue),at,gain);
    public static Handle Play(SoundDataSO sound, Transform at=null, float gain=1f)
    {
        if (!Instance || !sound || !sound.output) return default;
        return Instance.Emit(sound,null,Instance.Route(sound),at,gain);
    }

    // 旧的素材引用仅决定映射，已映射的音效从 SO 取素材、音高与并发策略。
    public static Handle Clip(AudioClip clip, SVBus route, Transform at=null, float gain=1f)
    {
        if (!Instance || !clip) return default;
        var sound=Lookup(clip,route);
        if (sound && Instance.Route(sound)!=route) sound=null;
        return Instance.Emit(sound,clip,route,at,gain);
    }

    readonly Dictionary<SoundDataSO,SVBus> routes = new Dictionary<SoundDataSO,SVBus>();
    SVBus Route(SoundDataSO sound)
    {
        if (!routes.TryGetValue(sound,out var bus))
        {
            if (!sound.output || !System.Enum.TryParse(sound.output.name,out bus)) bus=SVBus.Interface;
            routes[sound]=bus;
        }
        return bus;
    }

    Handle Emit(SoundDataSO sound, AudioClip legacyClip, SVBus bus, Transform at, float gain)
    {
        if ((gain<=0 && bus!=SVBus.Transition && bus!=SVBus.Cartoon) || (sound && sound.volume<=0)) return default;
        if (bus==SVBus.BGM) { ChangeMusic(sound,gain,1,legacyClip); return default; }
        // 远处同时通电的地板不能先占走角色身边的提示音。
        bool spatial = sound && sound.spatialBlend > 0 && at && scenePlayer &&
            (bus == SVBus.Warning || bus == SVBus.Machinery);
        Vector3 center = spatial ? scenePlayer.transform.position : Vector3.zero;
        float distanceSq = spatial ? (at.position-center).sqrMagnitude : 0f;
        if (spatial && distanceSq > sound.maxDistance*sound.maxDistance) return default;
        ++Requests;
        History record=null;
        var clip=legacyClip;
        if (sound)
        {
            if (!history.TryGetValue(sound,out record)) history.Add(sound,record=new History());
            if (Time.unscaledTimeAsDouble < record.next) return default;
            clip=sound.Choose(record.previous);
        }
        if (!clip) return default;
        int index=-1, concurrent=0, farther=-1;
        foreach (var i in pools[bus])
        {
            var voice=voices[i];
            // 关闭场景重载直接进 Play 时，Awake 中新建的空声源也可能报告正在播放。
            if (!voice.source.clip || !voice.source.isPlaying)
            {
                if (index<0) index=i;
            }
            else if (sound && voice.sound==sound)
            {
                concurrent++;
                if (!spatial) continue;
                float other=(voice.source.transform.position-center).sqrMagnitude;
                if (other>distanceSq) { distanceSq=other; farther=i; }
            }
        }
        if (farther>=0 && (index<0 || concurrent>=sound.maxInstances)) index=farther;
        if (index<0 || (sound && concurrent>=sound.maxInstances && index!=farther))
        {
            ++Dropped;
#if UNITY_EDITOR
            Log(bus+" 丢弃 "+clip.name+(index<0?" 池满":" 并发上限"));
#endif
            return default;
        }
        if (record!=null)
        {
            record.previous=clip;
            record.next=Time.unscaledTimeAsDouble+sound.cooldown;
        }
        var v=voices[index];
        v.Stop();
        v.bus=bus;
        v.sound=sound;
        v.scene=SceneManager.GetActiveScene().handle;
        var s=v.source;
        s.clip=clip;
        s.outputAudioMixerGroup=sound ? sound.output : Group(bus);
        s.volume=Mathf.Clamp01(gain*(sound ? sound.PlaybackVolume(clip) : 1));
        s.pitch=sound ? sound.RollPitch() : 1;
        s.loop=sound && sound.loop;
        s.priority=sound ? sound.priority : 128;
        s.spatialBlend=at ? (sound ? sound.spatialBlend : .65f) : 0;
        s.minDistance=sound ? sound.minDistance : 4;
        s.maxDistance=Mathf.Max(s.minDistance+.01f,sound ? sound.maxDistance : 30);
        s.transform.position=at ? at.position : Vector3.zero;
        v.tracking=s.loop && at;
        v.follow=v.tracking ? at : null;
#if UNITY_EDITOR
        s.mute=muted.Contains(bus);
        Log(bus+" "+clip.name+" ×"+s.pitch.ToString("F2"));
#endif
        if (sound) sound.SkipIntro(s);
        s.Play();
        return new Handle(this,index,v.token);
    }

    void TickVoices()
    {
        foreach (var v in voices)
        {
            if (v.tracking)
            {
                if (!v.follow || !v.follow.gameObject.activeInHierarchy) v.Stop();
                else v.source.transform.position=v.follow.position;
            }
#if UNITY_EDITOR
            if (v.source.mute!=muted.Contains(v.bus)) v.source.mute=muted.Contains(v.bus);
#endif
        }
    }
#if UNITY_EDITOR
    void Log(string row)
    {
        if (recent.Count>=20) recent.Dequeue();
        recent.Enqueue(Time.unscaledTime.ToString("F2")+"  "+row);
    }
    public IEnumerable<(AudioSource source, SoundDataSO sound, SVBus bus)> Inspect()
    {
        foreach (var v in voices) yield return (v.source,v.sound,v.bus);
        foreach (var s in music) yield return (s,s.clip ? Lookup(s.clip) : null,SVBus.BGM);
    }
#endif
}

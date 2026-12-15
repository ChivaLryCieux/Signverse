using System.Collections.Generic;
using UnityEngine;

public sealed partial class SVAudio
{
    readonly AudioSource[] music = new AudioSource[2];
    readonly float[] starts = new float[2], targets = new float[2];
    readonly Dictionary<AudioClip,int> positions = new Dictionary<AudioClip,int>();
    readonly List<BGMTrigger> zones = new List<BGMTrigger>();
    float elapsed, duration;
    int current=-1;

    public void Zone(BGMTrigger zone, bool enter)
    {
        zones.RemoveAll(z=> !z || z==zone);
        if (enter) zones.Add(zone);
        BGMTrigger best=null;
        foreach (var z in zones)
            if (!best || z.priority>=best.priority) best=z;
        if (best) best.PlayMusic();
        else ChangeMusic(level ? level.music : null,1,zone.fadeOut);
    }

    public void StopMusic(float seconds)
    {
        zones.Clear();
        ChangeMusic(null,0,seconds);
    }

    public void ChangeMusic(SoundDataSO sound, float gain, float fade, AudioClip fallback=null,
        bool resume=true, bool restart=false)
    {
        var clip=sound ? sound.clip : fallback;
        int next=-1;
        if (clip)
        {
            next=music[0].clip==clip ? 0 : music[1].clip==clip ? 1 :
                current<0 ? 0 : 1-current;
            var source=music[next];
            if (source.clip!=clip || restart || !source.isPlaying)
            {
                ReleaseMusic(source);
                source.clip=clip;
                source.volume=0;
                source.pitch=sound ? sound.pitch : 1;
                source.loop=!sound || sound.loop;
                source.outputAudioMixerGroup=sound && sound.output ? sound.output : Group(SVBus.BGM);
                if (resume && !restart && positions.TryGetValue(clip,out int sample) && sample<clip.samples)
                    source.timeSamples=sample;
                source.Play();
            }
        }
        current=next;
        for(int i=0;i<2;i++)
        {
            starts[i]=music[i].volume;
            targets[i]=i==next ? Mathf.Clamp01(gain*(sound ? sound.volume : 1)) : 0;
        }
        elapsed=0;
        duration=Mathf.Max(0,fade);
        if(duration==0) TickMusic();
    }

    void ReleaseMusic(AudioSource s)
    {
        if(s.clip && s.isPlaying) positions[s.clip]=s.timeSamples;
        s.Stop();
        s.clip=null;
    }
    void TickMusic()
    {
#if UNITY_EDITOR
        foreach (var s in music) s.mute=muted.Contains(SVBus.BGM);
#endif
        if (elapsed>duration) return;
        elapsed+=Time.unscaledDeltaTime;
        float t=duration>0 ? Mathf.Clamp01(elapsed/duration) : 1;
        for(int i=0;i<2;i++)
        {
            music[i].volume=Mathf.SmoothStep(starts[i],targets[i],t);
            if(t>=1 && i!=current && music[i].clip) ReleaseMusic(music[i]);
        }
        if (t>=1) elapsed=float.PositiveInfinity;
    }
}

using UnityEngine;

// 仅为旧 Prefab 和 UnityEvent 保留入口，播放和生命周期统一交给 SVAudio。
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    void Awake() { if (!Instance) Instance=this; }
    public void PlayBGM(AudioClip clip, float volume=.5f) =>
        SVAudio.Instance.ChangeMusic(SVAudio.Lookup(clip),volume,1,clip);
    public void StopBGM() => SVAudio.Instance.StopMusic(1);
    public void PlaySFX(AudioClip clip, float volume=1) => SVAudio.Clip(clip,SVBus.Interface,null,volume);
}

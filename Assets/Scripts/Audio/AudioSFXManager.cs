using UnityEngine;

public class AudioSFXManager : MonoBehaviour
{
    public static AudioSFXManager Instance;
    void Awake() { if (!Instance) Instance=this; }
    public void PlaySFX(AudioClip clip,float volume=1) => SVAudio.Clip(clip,SVBus.Interaction,null,volume);
    public void PlayLoop(AudioClip clip,float volume=1) =>
        SVAudio.Instance.ChangeMusic(SVAudio.Lookup(clip),volume,1,clip);
    public void FadeOutAndStop(float fadeDuration=1) => SVAudio.Instance.StopMusic(fadeDuration);
    public void StopAllAudioImmediately() => SVAudio.Instance.StopMusic(0);
}

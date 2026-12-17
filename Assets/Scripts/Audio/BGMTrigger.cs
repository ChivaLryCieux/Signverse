using UnityEngine;

// 保留原脚本 GUID 和字段，兼容场景内所有旧触发器。
public sealed class BGMTrigger : MonoBehaviour
{
    [SerializeField] SoundDataSO sound;
    [SerializeField, Tooltip("未设置 SO 时按原素材查找")] AudioClip bgmClip;
    [SerializeField, Range(0,1)] float volume=1;
    [SerializeField] bool playAsLoop, triggerOnlyOnce=true;
    [Min(0)] public float fadeIn=1.5f, fadeOut=1;
    [Tooltip("关闭时沿用原有的穿过后继续播放，等下一个触发器换曲。")]
    public bool onlyInside;
    public int priority;
    public bool resume=true, restart;
    bool played, registered;
    int contacts;

    void OnTriggerEnter(Collider other)
    {
        if (!other.GetComponentInParent<PlayerCC>() || (triggerOnlyOnce && played)) return;
        if (++contacts!=1) return;
        played=true;
        if (!playAsLoop)
        {
            if (sound) SVAudio.Play(sound,transform,volume);
            else SVAudio.Clip(bgmClip,SVBus.Interaction,transform,volume);
        }
        else if (onlyInside)
        {
            registered=true;
            SVAudio.Instance.Zone(this,true);
        }
        else PlayMusic();
    }
    public void PlayMusic() => SVAudio.Instance.ChangeMusic(sound ? sound : SVAudio.Lookup(bgmClip),
        volume,fadeIn,bgmClip,resume,restart);
    void OnTriggerExit(Collider other)
    {
        if (!other.GetComponentInParent<PlayerCC>()) return;
        if (contacts>0 && --contacts==0) Leave();
    }
    void OnDisable() { contacts=0; Leave(); }
    void Leave()
    {
        if (registered && SVAudio.Instance) SVAudio.Instance.Zone(this,false);
        registered=false;
    }
}

using UnityEngine;

public class CanvasAudio : MonoBehaviour
{
    // 旧场景仍有这两个覆盖项，保留序列化兼容。
    [SerializeField, HideInInspector] AudioClip linkedDiamondBgSFX, linkedDiamondLineSFX;
    [Tooltip("可按场景覆盖联动底图声音，留空用 UI/LinkedBackground。")]
    [SerializeField] SoundDataSO linkedBackground;

    public void showNarrative() => SVAudio.Play(SVCue.NarrativeOpen);
    public void closeNarrative() => SVAudio.Play(SVCue.NarrativeClose);
    public void PlayPauseButtonSFX() => SVAudio.Play(SVCue.Pause);
    public void PlayLinkedDiamondLineSFX() => SVAudio.Play(SVCue.LinkedLine);
    public void PlayLinkedDiamondBgSFX() => SVAudio.Play(linkedBackground ? linkedBackground : SVAudio.Sound(SVCue.LinkedBackground));
}

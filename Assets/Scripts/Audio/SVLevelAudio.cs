using UnityEngine;

[CreateAssetMenu(menuName = "Signverse/音频/关卡音景")]
public sealed class SVLevelAudio : ScriptableObject
{
    public int sceneIndex;
    [Tooltip("留空时由区域触发器启动音乐")] public SoundDataSO music;
    [Min(0)] public float crossfade = 1.5f;
    public SoundDataSO[] ambience;
    public SoundDataSO[] randomSounds;
    public Vector2 interval = new Vector2(12, 30);
}

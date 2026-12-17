using UnityEngine;

// 固定用途用 Cue，保留旧 Prefab 的素材作为迁移键，换声音只需改 sound。
public enum SVCue
{
    Custom, Jump, Boost, Charge, Dash, UltraDash, Flight, Death, Cloak, Climb, Vault,
    StepOther, StepNature, StepWater, LandOther, LandNature, LandWater,
    HeavyOther, HeavyNature, HeavyWater, Friction, Backpack,
    Hover, Unequip, Denied, NoBolt, Detail, TutorialOpen, TutorialStep, TutorialComplete,
    NarrativeOpen, NarrativeClose, Type, Page, Vortex, Aim, Fire, Electric, Door, Pause,
    Mimic, MimicExit, Equip, LinkedLine, LinkedBackground, DragValid, Bookmark, CloakExit,
    ChargeRelease, Grip, FlightLoop, MimicLoop, ChargeLoop, Arrow, CartoonOpen, FloorCharge,
    StopOther, StopNature, StopWater
}

[CreateAssetMenu(menuName = "Signverse/音频/分类表")]
public sealed class SVSoundBank : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public SVCue cue;
        public SoundDataSO sound;
        [Tooltip("旧场景的素材引用，只用于兼容旧播放点。修改声音请编辑上面的 SO。")]
        public AudioClip legacy;
    }
    public Entry[] sounds;
}

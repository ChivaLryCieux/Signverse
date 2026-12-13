using UnityEngine;

/// <summary>基础标志的共享配置。解锁、模仿和装配状态由每个 HUD 单独管理。</summary>
[CreateAssetMenu(menuName = "Signverse/UI/技能图标", fileName = "SkillIcon")]
public sealed class SkillIconDefinition : ScriptableObject
{
    [SerializeField, InspectorName("技能 ID"), Tooltip("对应存档的 Item1～Item5，依次为移动、跳跃、冲刺、隐身、模仿者。")]
    private PickupItemId id;
    [SerializeField, InspectorName("普通图标")] private Sprite icon;
    [SerializeField, InspectorName("模仿暗色图标")] private Sprite mimicIcon;
    [SerializeField, Min(0), InspectorName("螺栓消耗"), Tooltip("模仿者使用目标技能的消耗。")]
    private int boltCost;
    [SerializeField, InspectorName("组合后缀"), Tooltip("可留空，沿用原有技能编号前缀匹配。")]
    private string comboCode;

    public PickupItemId Id => id;
    public Sprite Icon => icon;
    public Sprite MimicIcon => mimicIcon;
    public int BoltCost => Mathf.Max(0, boltCost);
    public string ComboCode => comboCode;
}

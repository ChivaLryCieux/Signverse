// 夜林教学按稳定 ID 和步骤顺序绑定。文案、标题、排版和高亮可独立编辑。
public static class TutorialRules
{
    public enum Entry { Interact, Opening, FirstRestrictedSurface, FirstJumpPickup, FirstDashPickup, FirstZone }
    public enum End { Confirm, EquipMove, Walk, EquipJump, GroundJump, OpenDetail }
    public const float WalkDistance = 0.6f;
    public const PickupItemId MoveItem = PickupItemId.Item1;
    public const PickupItemId JumpItem = PickupItemId.Item2;

    public static Entry StartFor(string key) => key switch
    {
        "move" => Entry.Opening,
        "surface" => Entry.FirstRestrictedSurface,
        "jump" => Entry.FirstJumpPickup,
        "rewind" => Entry.FirstZone,
        "combine" => Entry.FirstZone,
        "bolts" => Entry.FirstDashPickup,
        _ => Entry.Interact
    };

    public static bool MatchesPickup(string key, PickupItemId item) => StartFor(key) switch
    {
        Entry.FirstJumpPickup => item == JumpItem,
        Entry.FirstDashPickup => item == PickupItemId.Item3,
        _ => false
    };

    // 索引从 0 开始。普通说明页按 E 或单击左键推进。
    public static End EndFor(string key, int index) => (key, index) switch
    {
        ("move", 0) => End.EquipMove,
        ("move", 1) => End.Walk,
        ("jump", 0) => End.EquipJump,
        ("jump", 1) => End.GroundJump,
        ("jump", 2) => End.OpenDetail,
        _ => End.Confirm
    };

#if UNITY_EDITOR
    public static string DescribeStart(string key) => StartFor(key) switch
    {
        Entry.Opening => "新游戏或直接运行夜林时自动开始。继续游戏不自动重播，可在帮助中回顾。",
        Entry.FirstRestrictedSurface => "首次站上禁止换装的地面自动开启。按 E 或左键单击关闭后本存档不再触发。",
        Entry.FirstZone when key == "rewind" => "首次进入任一回溯触发区时自动开启。两处共用一次完成记录。",
        Entry.FirstZone => "首次进入触发区自动开启，确认最后一页后本存档不再触发。",
        Entry.FirstDashPickup => "首次在场景中拾取并解锁冲刺标识。其他教学进行中时排队等待。",
        Entry.FirstJumpPickup => "首次在场景中拾取并解锁跳跃标识。其他教学进行中时排队等待。",
        _ => "在对应问号旁按 E，或由外部信号启动。"
    };

    public static string DescribeEnd(string key, int index) => EndFor(key, index) switch
    {
        End.EquipMove => "将移动标识装入任一主位",
        End.Walk => $"在地面主动移动至少 {WalkDistance:0.##} 米（水平净位移）",
        End.EquipJump => "将跳跃标识装入任一主位",
        End.GroundJump => "成功从地面起跳一次",
        End.OpenDetail => "左键单击任一已获得的标识，成功打开详情页（左右栏均可）",
        _ => "淡入完成后按 E 或单击鼠标左键"
    };
#endif
}

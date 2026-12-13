using System;
using System.Collections.Generic;

// 装备/拾取 UI 状态的存档快照。由 PickupUIController 采集与恢复。
[Serializable]
public class PickupSaveState
{
    public List<PickupItemId> unlockedItems = new List<PickupItemId>();
    public List<PickupItemId> equippedSlotItems = new List<PickupItemId>();
    public List<bool> equippedSlotOccupied = new List<bool>();
    public bool fifthEquippedSlotUnlocked;
    public bool hasMimicTarget;
    public int mimicTargetRightSideIndex;
    public string mimicTargetComboCode;
}

// 单存档位的完整存档数据。JSON 序列化到 persistentDataPath。
[Serializable]
public class SaveData
{
    public int sceneBuildIndex = -1;
    public float checkpointX;
    public float checkpointY;
    public float checkpointZ;
    public int checkpointIndex = -1;
    public PickupSaveState pickup;
    public int boltUnlockedCount;
    public List<string> shownTutorials = new List<string>();
    public List<string> completedTutorials = new List<string>();
    // 保留旧版 02、04 的完成记录，用于兼容旧档。
    public bool surfaceTutorialCompleted;
    public bool rewindTutorialCompleted;
    public List<string> unlockedSkillIds = new List<string>();
}

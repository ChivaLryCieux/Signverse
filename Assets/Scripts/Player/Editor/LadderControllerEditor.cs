using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LadderController))]
public sealed class LadderControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var ladder = (LadderController)target;
        DrawDefaultInspector();
        if (ladder.Settings)
        {
            if (GUILayout.Button("定位共享参数 SO")) EditorGUIUtility.PingObject(ladder.Settings);
            var s = ladder.Settings;
            EditorGUILayout.LabelField($"扒沿至 {s.LiftStart:F2}    {s.PlantFoot} 脚匹配 {s.MatchStart:F2} → {s.MatchEnd:F2}");
        }
        else EditorGUILayout.HelpBox("请指定 LadderDefaults。", MessageType.Error);

        if (ladder.Segments)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("分段梯 · 固定顶端，向下延长", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(ladder)))
            {
                int count = Mathf.Clamp(EditorGUILayout.DelayedIntField("梯子段数 (回车确认)", ladder.SegmentCount), 2, 200);
                EditorGUILayout.LabelField($"每段 {SegmentHeight:F1} m，当前总长 {ladder.SegmentCount * SegmentHeight:F1} m");
                if (count != ladder.SegmentCount || GUILayout.Button("重新排列梯段与入口"))
                    Rebuild(ladder, count);
            }
            EditorGUILayout.HelpBox("在场景或 Prefab 模式改段数。顶端放平台边缘，沿世界 Y 轴旋转 180° 可换边。保持根缩放为 1。入口与 Segments 下的模型由工具维护。", MessageType.Info);
            if (Mathf.Abs(ladder.transform.right.x) < 0.9999f || ladder.transform.up.y < 0.9999f ||
                ladder.transform.lossyScale != Vector3.one)
                EditorGUILayout.HelpBox("分段梯需竖直放置，避免父级缩放或倾斜导致入口偏移。", MessageType.Warning);
        }
        else EditorGUILayout.HelpBox("关卡原有手摆梯面和独立模型。新增可调段数的梯子请拖入 Prefabs/Ladder。", MessageType.Info);

        if (!ladder.ValidPath)
            EditorGUILayout.HelpBox("检查三处锚点、顶部站点是否偏向平台内侧，以及挂点是否高于第一步。", MessageType.Warning);
        else
        {
            EditorGUILayout.LabelField("脚底站点 (世界)", ladder.Stand.ToString("F3"));
            EditorGUILayout.LabelField("触发高度 (下 / 上)", $"{ladder.LowY:F3} / {ladder.HighY:F3} m");
        }
    }

    public const float SegmentHeight = 2f;

    // 只操作专用容器。场景实例不能删除继承自 Prefab 的子物体，缩短时复用并停用多余段。
    public static void Rebuild(LadderController ladder, int count)
    {
        var root = ladder.Segments;
        if (!root || root.childCount == 0 || !ladder.Configured) return;
        count = Mathf.Clamp(count, 2, 200);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("调整梯段和入口");
        Undo.RegisterFullObjectHierarchyUndo(ladder.gameObject, "调整梯段和入口");
        ladder.SegmentCount = count;
        while (root.childCount < count)
        {
            var clone = Instantiate(root.GetChild(0).gameObject, root);
            Undo.RegisterCreatedObjectUndo(clone, "增加梯段");
        }
        for (int i = 0; i < root.childCount; i++)
        {
            Transform segment = root.GetChild(i);
            segment.name = $"Segment_{i + 1:000}";
            segment.gameObject.SetActive(i < count);
            segment.localPosition = Vector3.down * ((i + 1) * SegmentHeight);
            Record(segment);
            Record(segment.gameObject);
        }
        float height = count * SegmentHeight;
        ladder.BottomRung.position = root.TransformPoint(Vector3.down * height);
        ladder.TopRung.position = root.position;
        var box = ladder.GetComponent<BoxCollider>();
        box.center = Vector3.down * (height * 0.5f);
        box.size = new Vector3(3f, height + 1f, 1.5f);
        ladder.SyncEntries();
        Record(box);
        Record(ladder);
        Record(ladder.BottomRung);
        Record(ladder.TopRung);
        Record(ladder.BottomTrigger.transform);
        Record(ladder.TopTrigger.transform);
        Record(ladder.BottomTrigger);
        Record(ladder.TopTrigger);
        Undo.CollapseUndoOperations(group);
        SceneView.RepaintAll();
    }

    private static void Record(Object obj)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        EditorUtility.SetDirty(obj);
    }
}

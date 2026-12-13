using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TutorialGuide))]
public sealed class TutorialGuideEditor : Editor
{
    private static readonly string[] Items = { "移动", "跳跃", "冲刺", "隐身", "构限提取" };
    private bool settings;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var lessons = serializedObject.FindProperty("lessons");
        EditorGUILayout.LabelField($"教学手册    /    {lessons.arraySize} 组", EditorStyles.boldLabel);
        settings = EditorGUILayout.Foldout(settings, "字体、墨痕、笔触与淡入淡出", true);
        if (settings)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("font"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ink"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("sketch"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("accent"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("jitter"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("redrawRate"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("fadeIn"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("fadeOut"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("padding"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("flow"));
        }
        EditorGUILayout.HelpBox("条件由代码按 ID 和步骤顺序决定。增删或移动步骤后，请核对下方条件。正文支持 TMP 标签。", MessageType.None);
        var ids = new HashSet<string>();
        for (int n = 0; n < lessons.arraySize; n++)
        {
            var entry = lessons.GetArrayElementAtIndex(n);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var id = entry.FindPropertyRelative("key");
                EditorGUILayout.PropertyField(id, new GUIContent($"教学 {n+1:00}   ID"));
                if (string.IsNullOrWhiteSpace(id.stringValue) || !ids.Add(id.stringValue))
                    EditorGUILayout.HelpBox("教学 ID 不能为空或重复。", MessageType.Error);
                EditorGUILayout.HelpBox("开启条件　" + TutorialRules.DescribeStart(id.stringValue), MessageType.None);
                var steps = entry.FindPropertyRelative("steps");
                if (steps.arraySize == 0) EditorGUILayout.HelpBox("请添加步骤。", MessageType.Warning);
                for (int i = 0; i < steps.arraySize; i++)
                {
                    var s = steps.GetArrayElementAtIndex(i);
                    EditorGUILayout.Space(5);
                    var title = s.FindPropertyRelative("title");
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"{i+1:00}", EditorStyles.boldLabel, GUILayout.Width(24));
                        title.stringValue = EditorGUILayout.TextField(title.stringValue);
                        using (new EditorGUI.DisabledScope(i == 0))
                            if (GUILayout.Button("↑", GUILayout.Width(25))) steps.MoveArrayElement(i, i-1);
                        using (new EditorGUI.DisabledScope(i == steps.arraySize-1))
                            if (GUILayout.Button("↓", GUILayout.Width(25))) steps.MoveArrayElement(i, i+1);
                        if (GUILayout.Button("−", GUILayout.Width(25)) &&
                            EditorUtility.DisplayDialog("删除步骤", title.stringValue, "删除", "取消"))
                        {
                            steps.DeleteArrayElementAtIndex(i);
                            break;
                        }
                    }
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("text"), GUIContent.none);
                    var anchor = s.FindPropertyRelative("anchor");
                    EditorGUILayout.PropertyField(anchor, new GUIContent("屏幕锚点", "左下 (0,0)，居中 (0.5,0.5)，右上 (1,1)。"));
                    var point = anchor.vector2Value;
                    anchor.vector2Value = new Vector2(Mathf.Clamp01(point.x), Mathf.Clamp01(point.y));
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("offset"), new GUIContent("偏移 (X / Y)", "向右、向上为正。"));
                    string action = i == steps.arraySize - 1 ? "结束教学" : "进入下一步";
                    EditorGUILayout.HelpBox(action + "　" + TutorialRules.DescribeEnd(id.stringValue, i), MessageType.None);
                    var focus = s.FindPropertyRelative("focus");
                    EditorGUILayout.PropertyField(focus, new GUIContent("高亮位置"));
                    var f = (TutorialGuide.Focus)focus.enumValueIndex;
                    if (f == TutorialGuide.Focus.DragToMain || f == TutorialGuide.Focus.Item)
                    {
                        var item = s.FindPropertyRelative("item");
                        item.enumValueIndex = EditorGUILayout.Popup("高亮标识", item.enumValueIndex, Items);
                    }
                    EditorGUILayout.PropertyField(s.FindPropertyRelative("dim"), new GUIContent("背景暗度"));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("添加步骤")) AddStep(steps);
                    if (GUILayout.Button("删除本组") && EditorUtility.DisplayDialog("删除教学", id.stringValue, "删除", "取消"))
                    {
                        lessons.DeleteArrayElementAtIndex(n);
                        break;
                    }
                }
            }
        }
        if (GUILayout.Button("添加一组教学"))
        {
            lessons.arraySize++;
            var entry = lessons.GetArrayElementAtIndex(lessons.arraySize-1);
            entry.FindPropertyRelative("key").stringValue = "lesson_" + lessons.arraySize;
            var steps = entry.FindPropertyRelative("steps");
            steps.ClearArray();
            AddStep(steps);
        }
        serializedObject.ApplyModifiedProperties();
    }

    private static void AddStep(SerializedProperty steps)
    {
        steps.arraySize++;
        var step = steps.GetArrayElementAtIndex(steps.arraySize-1);
        step.FindPropertyRelative("title").stringValue = "新步骤";
        step.FindPropertyRelative("text").stringValue = "";
        step.FindPropertyRelative("anchor").vector2Value = new Vector2(0.5f, 0f);
        step.FindPropertyRelative("offset").vector2Value = new Vector2(0f, 36f);
        step.FindPropertyRelative("focus").enumValueIndex = 0;
        step.FindPropertyRelative("item").enumValueIndex = 0;
        step.FindPropertyRelative("dim").floatValue = 0.45f;
    }
}

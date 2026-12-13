using Animancer;
#if UNITY_EDITOR
using Animancer.Editor;
using Animancer.Units;
using UnityEditor;
using UnityEngine;
#endif

/// <summary>为 SO 顶层时间字段提供其 Transition 的时长和帧率。</summary>
public class PK_ActionTimeAttribute : SelfDrawerAttribute
{
#if UNITY_EDITOR
    private readonly AnimationTimeAttribute time = new AnimationTimeAttribute(AnimationTimeAttribute.Units.Normalized)
    {
        Rule = Validate.Value.ZeroToOne
    };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (property.serializedObject.isEditingMultipleObjects) return EditorGUIUtility.singleLineHeight;
        using (TransitionDrawer.DrawerContext.Get(property.serializedObject.FindProperty("_Transition")))
            return time.GetPropertyHeight(property, label);
    }

    public override void OnGUI(Rect area, SerializedProperty property, GUIContent label)
    {
        // 多选可包含不同长度或帧率的 Clip，只有归一化时间可以共用。
        if (property.serializedObject.isEditingMultipleObjects)
        {
            EditorGUI.Slider(area, property, 0f, 1f, label);
            return;
        }

        using (TransitionDrawer.DrawerContext.Get(property.serializedObject.FindProperty("_Transition")))
            time.OnGUI(area, property, label);
    }
#endif
}

/// <summary>在共用 AS 下方集中绘制当前动作的专用 AS，保留原有序列化位置。</summary>
public sealed class PK_SharedASTimeAttribute : PK_ActionTimeAttribute
{
#if UNITY_EDITOR
    private static SerializedProperty MovingLanding(SerializedProperty property)
    {
        foreach (var target in property.serializedObject.targetObjects)
            if (!(target is PK_ClipTransitionSO action) || !(action.Transition is PK_MovingLandingClipTransition))
                return null;
        return property.serializedObject.FindProperty("_Transition");
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = base.GetPropertyHeight(property, label);
        var landing = MovingLanding(property);
        if (landing == null) return height;
        return height + 4f * EditorGUIUtility.standardVerticalSpacing +
            EditorGUI.GetPropertyHeight(landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.UseReleaseAS))) +
            EditorGUI.GetPropertyHeight(landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.ReleaseAS))) +
            EditorGUI.GetPropertyHeight(landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.UseTurnAS))) +
            EditorGUI.GetPropertyHeight(landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.TurnAS)));
    }

    public override void OnGUI(Rect area, SerializedProperty property, GUIContent label)
    {
        area.height = base.GetPropertyHeight(property, label);
        base.OnGUI(area, property, label);
        var landing = MovingLanding(property);
        if (landing == null) return;
        DrawNext(ref area, landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.UseReleaseAS)), "启用松键停步 AS");
        DrawNext(ref area, landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.ReleaseAS)), "松键停步 AS");
        DrawNext(ref area, landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.UseTurnAS)), "启用奔跑转身 AS");
        DrawNext(ref area, landing.FindPropertyRelative(nameof(PK_MovingLandingClipTransition.TurnAS)), "奔跑转身 AS");
    }

    private static void DrawNext(ref Rect area, SerializedProperty property, string label)
    {
        area.y = area.yMax + EditorGUIUtility.standardVerticalSpacing;
        area.height = EditorGUI.GetPropertyHeight(property);
        EditorGUI.PropertyField(area, property, new GUIContent(label, property.tooltip));
    }
#endif
}

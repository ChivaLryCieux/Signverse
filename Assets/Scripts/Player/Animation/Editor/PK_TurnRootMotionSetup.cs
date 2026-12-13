using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>按动作实际裁切区间测量根旋转；只在用户主动执行时采样，不在游戏每帧测量。</summary>
public static class PK_TurnRootMotionSetup
{
    [MenuItem("Tools/Signverse/Animation/Measure Selected Turn Root Rotation")]
    public static void MeasureSelected()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出 Play Mode 后测量转身动作。");
        foreach (PK_ClipTransitionSO action in Selection.GetFiltered<PK_ClipTransitionSO>(SelectionMode.DeepAssets))
        {
            if (action.HasTransition && action.Transition is PK_Turn180ClipTransition)
            {
                Measure(action);
                AssetDatabase.SaveAssetIfDirty(action);
            }
        }
    }

    public static void Measure(PK_ClipTransitionSO action)
    {
        var transition = action.Transition as PK_Turn180ClipTransition;
        if (transition == null || !transition.IsValid)
            throw new ArgumentException("需要有效的 PK_Turn180ClipTransition 动作。");
        AnimationClip clip = transition.Clip;
        float start = float.IsNaN(transition.NormalizedStartTime)
            ? (transition.Speed < 0f ? 1f : 0f) : transition.NormalizedStartTime;
        float end = transition.Events.NormalizedEndTime;
        if (float.IsNaN(end)) end = transition.Speed < 0f ? 0f : 1f;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Player/Player Bundle更新版.prefab");
        if (prefab == null) throw new InvalidOperationException("缺少正式玩家 prefab，无法按该角色 Avatar 测量。");

        GameObject character = null;
        PlayableGraph graph = default;
        try
        {
            character = UnityEngine.Object.Instantiate(prefab);
            character.hideFlags = HideFlags.HideAndDontSave;
            character.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (PK_RootMotionRelay relay in character.GetComponentsInChildren<PK_RootMotionRelay>())
                UnityEngine.Object.DestroyImmediate(relay);
            Animator animator = character.GetComponentInChildren<PK_PlayerControllerBrain>(true).GetComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = true;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("PK Turn Root Rotation Measurement");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetSpeed(end >= start ? 1d : -1d);
            playable.SetTime(start * clip.length);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Root Rotation", animator);
            output.SetSourcePlayable(playable);
            graph.Play();
            graph.Evaluate(0f);

            float duration = Mathf.Abs(end - start) * clip.length;
            int steps = Mathf.Max(1, Mathf.CeilToInt(duration * SamplesPerSecond));
            float angle = 0f;
            for (int i = 0; i < steps; i++)
            {
                graph.Evaluate(duration / steps);
                angle += Vector3.SignedAngle(Vector3.forward,
                    animator.deltaRotation * Vector3.forward, Vector3.up);
            }
            Undo.RecordObject(action, "Measure turn root rotation");
            transition.RootMotionTurnAngle = angle;
            EditorUtility.SetDirty(action);
            float missing = (angle < 0f ? -180f : 180f) - angle;
            Debug.Log(action.name + "：当前区间根旋转 " + angle.ToString("F2") +
                "°，补足 180° 需要叠加 " + missing.ToString("F2") + "°。", action);
        }
        finally
        {
            if (graph.IsValid()) graph.Destroy();
            if (character != null) UnityEngine.Object.DestroyImmediate(character);
        }
    }

    private const float SamplesPerSecond = 60f;
}

using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[DisallowMultipleComponent]
public sealed class IdleRetargetComparison : MonoBehaviour
{
    public Animator source, liveTarget, bakedTarget;
    public Avatar calibratedSource;
    public AnimationClip raw, donorIdle, productionIdle;
    public Camera comparisonCamera;

    private HumanPoseHandler reader, writer;
    private HumanPose pose;
    private AnimationClip rawSampler;
    private PlayableGraph graph;
    private AnimationClipPlayable playable;
    private Vector3 sourceOrigin, liveOrigin, bakedOrigin;
    private float seconds;
    private bool paused, showDonor, useCalibration, feetView, sourceWasEnabled;

    private void OnEnable()
    {
        if (!source || !liveTarget || !bakedTarget || !calibratedSource ||
            !raw || !productionIdle || !donorIdle || !comparisonCamera)
        {
            Debug.LogError("Idle comparison is missing a rig, clip, avatar or camera.", this);
            enabled = false;
            return;
        }

        sourceOrigin = source.transform.position;
        liveOrigin = liveTarget.transform.position;
        bakedOrigin = bakedTarget.transform.position;
        sourceWasEnabled = source.enabled;
        source.enabled = false;
        // Sample the original local bone curves directly, before Humanoid conversion.
        rawSampler = Instantiate(raw);
        rawSampler.legacy = true;
        reader = OpenReader();
        writer = new HumanPoseHandler(liveTarget.avatar, liveTarget.transform);
        BuildGraph();
        Sample(seconds);
        FrameCamera();
    }

    private HumanPoseHandler OpenReader()
    {
        return new HumanPoseHandler(useCalibration ? calibratedSource : source.avatar, source.transform);
    }

    private void BuildGraph()
    {
        if (graph.IsValid()) graph.Destroy();
        graph = PlayableGraph.Create("Idle comparison");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        playable = AnimationClipPlayable.Create(graph, showDonor ? donorIdle : productionIdle);
        playable.SetApplyFootIK(false);
        AnimationPlayableOutput.Create(graph, "Baked Idle", bakedTarget).SetSourcePlayable(playable);
        graph.Play();
    }

    public void SelectDonor(bool enabled)
    {
        if (showDonor == enabled) return;
        showDonor = enabled;
        BuildGraph();
        Sample(seconds);
    }

    public void SelectCalibration(bool enabled)
    {
        if (useCalibration == enabled) return;
        useCalibration = enabled;
        reader.Dispose();
        reader = OpenReader();
        Sample(seconds);
    }

    public void SetFeetView(bool enabled)
    {
        feetView = enabled;
        Sample(seconds);
        FrameCamera();
    }

    public void Sample(float time)
    {
        seconds = Mathf.Clamp(time, 0f, raw.length);
        // HumanPose uses a shared origin. Apply the display separation after transfer.
        source.transform.position = liveTarget.transform.position = Vector3.zero;
        rawSampler.SampleAnimation(source.gameObject, seconds);
        reader.GetHumanPose(ref pose);
        writer.SetHumanPose(ref pose);
        float spacing = feetView ? .30f : 1f;
        source.transform.position = Vector3.Lerp(liveOrigin, sourceOrigin, spacing);
        liveTarget.transform.position = liveOrigin;
        bakedTarget.transform.position = Vector3.Lerp(liveOrigin, bakedOrigin, spacing);
        playable.SetTime(seconds);
        graph.Evaluate(0f);
    }

    private void FrameCamera()
    {
        float halfWidth = feetView ? 1.20f : 3.80f;
        float halfHeight = feetView ? .33f : 1.30f;
        comparisonCamera.orthographicSize = Mathf.Max(halfHeight, halfWidth / comparisonCamera.aspect);
        comparisonCamera.transform.position = new Vector3(9f, feetView ? .18f : .91f, 0f);
    }

    private void LateUpdate()
    {
        if (!paused) Sample(Mathf.Repeat(seconds + Time.deltaTime, raw.length));
        FrameCamera();
    }

    private void OnDisable()
    {
        if (!rawSampler) return;
        if (graph.IsValid()) graph.Destroy();
        reader.Dispose();
        writer.Dispose();
        if (source)
        {
            source.transform.position = sourceOrigin;
            source.enabled = sourceWasEnabled;
        }
        if (liveTarget) liveTarget.transform.position = liveOrigin;
        if (bakedTarget) bakedTarget.transform.position = bakedOrigin;
        if (Application.isPlaying) Destroy(rawSampler);
        else DestroyImmediate(rawSampler);
        rawSampler = null;
    }

    private void OnGUI()
    {
        float w = Screen.width / 3f;
        GUI.Box(new Rect(4, 8, w - 8, 25), "Inside · 原始骨骼");
        GUI.Box(new Rect(w + 4, 8, w - 8, 25), useCalibration ? "标示界 · 校准后源 Avatar" : "标示界 · 原始源 Avatar");
        GUI.Box(new Rect(2 * w + 4, 8, w - 8, 25), showDonor ? "标示界 · Inside 原烘焙" : "标示界 · 正式 Idle");
        GUILayout.BeginArea(new Rect(8, Screen.height - 66, Screen.width - 16, 62), GUI.skin.box);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(paused ? "播放" : "暂停", GUILayout.Width(66))) paused = !paused;
        float t = GUILayout.HorizontalSlider(seconds, 0f, raw.length);
        if (Mathf.Abs(t - seconds) > .001f)
        {
            paused = true;
            Sample(t);
        }
        GUILayout.Label(seconds.ToString("0.00") + " s", GUILayout.Width(62));
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(feetView ? "看全身" : "看脚部")) SetFeetView(!feetView);
        if (GUILayout.Button(useCalibration ? "中间切回原 Avatar" : "中间试校准 Avatar")) SelectCalibration(!useCalibration);
        if (GUILayout.Button(showDonor ? "右侧切回正式 Idle" : "右侧对照原烘焙")) SelectDonor(!showDonor);
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }
}

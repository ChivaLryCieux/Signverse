using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

[CustomEditor(typeof(SoundDataSO))]
public sealed class SVSoundInspector : Editor
{
    AudioSource preview;
    AudioClip previous;
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var data=(SoundDataSO)target;
        if (!data.output) EditorGUILayout.HelpBox("请分配 Signverse Mixer 的输出子组。",MessageType.Warning);
        else if (data.output.name == nameof(SVBus.Footstep))
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("stepTrims"),
                new GUIContent("脚步逐条校准", "0 dB 保持原音量。整类响度用 Volume 调整。"), true);
            serializedObject.ApplyModifiedProperties();
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("试听主素材")) Play(data,data.clip);
            if (GUILayout.Button("随机试听")) Play(data,data.Choose(previous));
            if (GUILayout.Button("停止")) Stop();
        }
        if (preview && preview.clip) EditorGUILayout.LabelField(preview.clip.name);
    }
    void Play(SoundDataSO data, AudioClip clip)
    {
        Stop();
        if (!clip) return;
        previous=clip;
        var go=EditorUtility.CreateGameObjectWithHideFlags("声音试听", HideFlags.HideAndDontSave, typeof(AudioSource));
        preview=go.GetComponent<AudioSource>();
        preview.volume=data.PlaybackVolume(clip);
        preview.pitch=data.RollPitch();
        preview.clip=clip;
        preview.outputAudioMixerGroup=data.output;
        preview.loop=data.loop;
        data.SkipIntro(preview);
        preview.Play();
        EditorApplication.update+=Tick;
    }
    void Tick() { if(!preview || !preview.isPlaying) Stop(); }
    void Stop()
    {
        EditorApplication.update-=Tick;
        if(preview) DestroyImmediate(preview.gameObject);
    }
    void OnDisable() => Stop();
}

public sealed class SVAudioTools : EditorWindow
{
    Vector2 scroll;
    [MenuItem("Tools/Signverse/Audio/实时监听")]
    static void Open() => GetWindow<SVAudioTools>("标示界 · 声音");
    void OnInspectorUpdate() => Repaint();
    void OnGUI()
    {
        if (GUILayout.Button("检查声音配置和输出")) Validate();
        var audio=SVAudio.Instance;
        if (!Application.isPlaying || !audio)
        {
            EditorGUILayout.HelpBox("进入播放模式后可监听各组，点击声音名称定位 SO。",MessageType.Info);
            return;
        }
        var voices=audio.Inspect().ToArray();
        EditorGUILayout.LabelField("状态 "+audio.State+"   地面 "+audio.Surface);
        EditorGUILayout.LabelField($"播放 {voices.Count(v=>v.source.isPlaying)} / {voices.Length}    请求 {audio.Requests}    满员丢弃 {audio.Dropped}");
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach (SVBus bus in System.Enum.GetValues(typeof(SVBus)))
        {
            bool muted=EditorGUILayout.ToggleLeft("静音  "+bus,audio.muted.Contains(bus));
            if (muted) audio.muted.Add(bus); else audio.muted.Remove(bus);
            foreach (var v in voices.Where(v=>v.bus==bus && v.source.isPlaying))
            {
                var s=v.source;
                if(GUILayout.Button($"  {s.clip.name}   音量 {s.volume:F2}    音高 {s.pitch:F2}"))
                    EditorGUIUtility.PingObject(v.sound ? (Object)v.sound : s.clip);
            }
        }
        if (GUILayout.Button("恢复监听")) audio.muted.Clear();
        EditorGUILayout.LabelField("最近事件",EditorStyles.boldLabel);
        foreach (var row in audio.recent.Reverse()) EditorGUILayout.LabelField(row);
        EditorGUILayout.EndScrollView();
    }

    [MenuItem("Tools/Signverse/Audio/检查声音配置和输出")]
    public static void Validate()
    {
        int warnings=0, optional=0, events=0;
        void Warn(string message, Object context=null)
        {
            warnings++;
            Debug.LogWarning("[声音检查] "+message,context);
        }
        var root=Resources.Load<GameObject>("SV_AudioManager")?.GetComponent<SVAudio>();
        var used=new HashSet<SoundDataSO>();
        if (!root || !root.mixer) { Warn("缺少 SV_AudioManager 或混音器"); return; }
        foreach (var bank in root.banks)
        {
            if (!bank) { Warn("分类表丢失",root); continue; }
            foreach (var row in bank.sounds)
            {
                if(!row.sound) Warn(bank.name+" 缺少声音 "+row.cue,bank);
                else used.Add(row.sound);
            }
        }
        foreach(var guid in AssetDatabase.FindAssets("t:SoundDataSO"))
        {
            var s=AssetDatabase.LoadAssetAtPath<SoundDataSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (!s || !s.output || s.output.audioMixer!=root.mixer ||
                !System.Enum.TryParse<SVBus>(s.output.name,out _)) Warn("输出无效 "+guid,s);
            if (!s) continue;
            if (!s.clip && !(s.variants?.Any(x=>x)??false))
            {
                if (!string.IsNullOrEmpty(s.note) && s.note.Contains("可选")) optional++;
                else Warn(s.name+" 未配置素材",s);
            }
            if (s.loop && !used.Contains(s)) Warn(s.name+" 循环音请确认持有者负责停止",s);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:PK_ClipTransitionSO"))
        {
            var a=AssetDatabase.LoadAssetAtPath<PK_ClipTransitionSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (!a || !(a.Transition is PK_ClipTransition t) || !t.Clip) continue;
            var legacy=AnimationUtility.GetAnimationEvents(t.Clip).Any(e=>e.functionName=="PlayFootstep" ||
                e.functionName=="PlayClimbingSFX" || e.functionName=="PlayVautingSFX");
            if (legacy && a.soundEvents?.Length>0) Warn(a.name+" 存在旧声音和新事件，请检查重复",a);
            if(a.soundEvents==null) continue;
            float start=float.IsNaN(t.NormalizedStartTime)?0:t.NormalizedStartTime;
            float end=t.Events.NormalizedEndTime;
            if(float.IsNaN(end)) end=1;
            foreach(var e in a.soundEvents)
            {
                events++;
                if (t.IsLooping ? (e.time<0 || e.time>=1) : (e.time<Mathf.Min(start,end) || e.time>Mathf.Max(start,end)))
                    Warn(a.name+" 事件超出区间 "+e.time,a);
                if (!e.sound && !e.IsSurfaceEvent) Warn(a.name+" 事件未设置声音",a);
                if (e.sound && e.sound.loop) Warn(a.name+" 动作踩点请使用一次性声音",a);
            }
        }
        var paths=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path)
            .Concat(AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Audio","Assets/Prefabs"})
                .Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".prefab")));
        foreach (string path in paths)
        {
            if(!File.Exists(path)) continue;
            foreach (var line in File.ReadLines(path))
                if(line.Contains("OutputAudioMixerGroup: {fileID: 0}")) Warn("未分组 "+path);
        }
        foreach (var s in Object.FindObjectsOfType<AudioSource>(true))
        {
            if (!s.outputAudioMixerGroup) Warn("未路由 "+s.name,s);
            if (s.clip && s.playOnAwake && !s.loop) Warn("请检查自动播放 "+s.name,s);
            if (s.loop && s.isPlaying && !s.GetComponentInParent<SVAudio>() && !s.playOnAwake &&
                !s.GetComponent<ProximityDistanceSFX>()) Warn("确认循环有停止入口 "+s.name,s);
        }
        Debug.Log($"[声音检查] 分类声音 {used.Count}，动作事件 {events}，预留空位 {optional}，待检查 {warnings}");
    }
}

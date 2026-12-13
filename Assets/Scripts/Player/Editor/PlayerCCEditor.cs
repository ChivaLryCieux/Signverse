using Skills;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlayerCC)), CanEditMultipleObjects]
public sealed class PlayerCCEditor : Editor
{
    private static readonly string[] JumpLabels = { "20 · 标准跳", "21 · 蓄力跳", "22 · 三段跳（单次）", "23 · 喷气跳（满蓄）" };
    private static readonly string[] JumpIds = { "20-StdJump", "21-jm", "22-jj", "23-jd" };
    private int previewIndex;
    private bool previewOpen = true;
    private bool obstaclesOpen, advancedOpen, deathOpen, debugOpen, runtimeOpen;

    public override bool RequiresConstantRepaint() => runtimeOpen && Application.isPlaying;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var player = (PlayerCC)target;
        var brain = player.GetComponent<PK_PlayerControllerBrain>();
        bool single = !serializedObject.isEditingMultipleObjects;

        EditorGUILayout.LabelField("重力与起跳", EditorStyles.boldLabel);
        var gravity = Field(nameof(PlayerCC.gravity), "基础重力 (m/s²)");
        var multiplier = Field(nameof(PlayerCC.fallMultiplier), "下落倍率");
        Field("groundJumpCooldown", "地面起跳 CD (s)");
        EditorGUILayout.LabelField("上升和下落都想加快，调重力。只改下落，调倍率。", EditorStyles.wordWrappedMiniLabel);

        if (single)
        {
            var skills = player.GetComponent<SkillController>();
            DrawPreview(gravity.floatValue, multiplier.floatValue, skills, brain);
            if (Application.IsPlaying(player) && Section(ref runtimeOpen, "运行状态 · 只读"))
                DrawRuntime(player, brain);
        }
        else
            EditorGUILayout.HelpBox("多选只修改共同参数。单选玩家可查看跳跃估算和配置入口。", MessageType.Info);

        if (Section(ref obstaclesOpen, "地面贴合与前方障碍"))
        {
            var probe = serializedObject.FindProperty("obstacleProbe");
            if (single && player.GetCharacterController() is CharacterController body)
                EditorGUILayout.LabelField($"Character Controller  ·  坡度上限 {body.slopeLimit:0.#}°  ·  CC 原生台阶 {body.stepOffset:0.##} m",
                    EditorStyles.wordWrappedMiniLabel);
            var offset = probe.FindPropertyRelative(nameof(PlayerObstacleProbe.GroundOffset));
            EditorGUILayout.PropertyField(offset);
            if (single && offset.prefabOverride)
                EditorGUILayout.HelpBox("地面 Offset 已由当前实例覆盖。要统一各关卡，请在玩家 Prefab 中调整，并还原实例上的这个字段。", MessageType.Info);
            EditorGUILayout.PropertyField(probe.FindPropertyRelative(nameof(PlayerObstacleProbe.GroundFollowSpeed)));
            EditorGUILayout.LabelField("腰、头被挡先停。脚前小台阶由地面 Offset 控制，连续坡面按左右行走方向与 Slope Limit 比较。下坡悬脚时提高下贴速度。",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);
            foreach (var key in ProbeFields)
                EditorGUILayout.PropertyField(probe.FindPropertyRelative(key));
            EditorGUILayout.LabelField("头、腰、膝从胶囊底部 0 到顶部 1。脚边射线跟随可迈高度，胶囊扫掠补足空隙。", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Scene 检测 Gizmos · 选中玩家时", EditorStyles.boldLabel);
            foreach (var key in GizmoFields)
                EditorGUILayout.PropertyField(probe.FindPropertyRelative(key));
            if (Application.isPlaying)
                EditorGUILayout.PropertyField(probe.FindPropertyRelative(nameof(PlayerObstacleProbe.PreviewAtRest)));
            EditorGUILayout.HelpBox("紫色胶囊扫掠，蓝色预抬球扫，青色脚下支撑和台阶抬升。浅色为起点，亮色为最大范围。橙色空心圈是理论切点。红点为阻挡，绿点为支撑，黄箭头为命中法线。\n编辑时预览静态范围。运行时默认仅显示实际执行的查询，提前拦停后会跳过后续检测。", MessageType.None);
        }
        if (Section(ref advancedOpen, "碰顶与翻越"))
        {
            var ceiling = Field("ceilingHitFallVelocity", "碰顶后速度 (m/s)", "上升撞到天花板后立即使用的竖直速度，越负回落越快。");
            if (!ceiling.hasMultipleDifferentValues && ceiling.floatValue >= 0f)
                EditorGUILayout.HelpBox("非负值会回退到 −0.5 m/s。", MessageType.Warning);
            if (brain == null) Field("climbExitUpInputLockDuration", "旧版上翻输入锁定 (s)", "仅旧控制器使用。");
            else EditorGUILayout.HelpBox("梯顶用 LadderController 的顶端地面或 TopStandPoint。单架调顶部 Y 微调，共用的上翻匹配时间在 LadderDefaults。", MessageType.Info);
            if (brain == null && single)
                Field("turnInputThreshold", "旧版转向阈值", "仅未挂载动作 Brain 的角色使用。");
        }
        if (Section(ref deathOpen, "死亡标志与音效"))
        {
            var sign = Field("deathSign", "死亡标志");
            if (sign.objectReferenceValue == null || sign.hasMultipleDifferentValues)
                Field("deathSignName", "备用查找名称", "未指定死亡标志时，按此名称查找子物体。");
            Field("hideDeathSignOnAwake", "启动时隐藏标志");
            Field(nameof(PlayerCC.audioSource), "播放音源");
            Field(nameof(PlayerCC.deathSFX), "死亡音效");
        }
        if (Section(ref debugOpen, "地面调试与任务道具"))
        {
            var draw = Field("drawGroundedGizmo", "接地状态参考球", "常驻的接地状态示意。实际球扫在「地面贴合与前方障碍」中显示。");
            if (draw.boolValue || draw.hasMultipleDifferentValues)
                Field("groundedGizmoOffsetY", "绘制偏移 Y (m)", "只移动辅助线，不改变碰撞和接地判定。");
            Field(nameof(PlayerCC.hasDoorPickup), "持有开门道具");
        }
        if (serializedObject.ApplyModifiedProperties()) SceneView.RepaintAll();
    }

    private static readonly string[] ProbeFields =
    {
        nameof(PlayerObstacleProbe.Layers), nameof(PlayerObstacleProbe.Clearance),
        nameof(PlayerObstacleProbe.Head), nameof(PlayerObstacleProbe.Waist),
        nameof(PlayerObstacleProbe.Knee)
    };

    private static readonly string[] GizmoFields =
    {
        nameof(PlayerObstacleProbe.DrawRays), nameof(PlayerObstacleProbe.DrawTangent),
        nameof(PlayerObstacleProbe.DrawCapsule), nameof(PlayerObstacleProbe.DrawGround), nameof(PlayerObstacleProbe.DrawRise),
        nameof(PlayerObstacleProbe.DrawHits), nameof(PlayerObstacleProbe.DrawNormals)
    };

    private SerializedProperty Field(string key, string label, string tip = null)
    {
        var property = serializedObject.FindProperty(key);
        EditorGUILayout.PropertyField(property, new GUIContent(label, tip ?? property.tooltip));
        return property;
    }

    private static bool Section(ref bool open, string label)
    {
        EditorGUILayout.Space(3);
        return open = EditorGUILayout.Foldout(open, label, true, EditorStyles.foldoutHeader);
    }

    private void DrawPreview(float gravity, float multiplier, SkillController skills, PK_PlayerControllerBrain brain)
    {
        if (!(gravity < 0f) || !(multiplier > 0f) || float.IsInfinity(gravity * multiplier))
        {
            EditorGUILayout.HelpBox("基础重力必须小于 0，下落倍率必须大于 0。建议从 −25 和 1.6 开始。", MessageType.Error);
            return;
        }
        if (multiplier < 1f)
            EditorGUILayout.HelpBox("倍率低于 1 时实际下落变慢，但起跳动画的时长计算仍按 1 倍处理。", MessageType.Warning);

        EditorGUILayout.LabelField("下落加速度", $"{gravity * multiplier:0.##} m/s²");
        if (!Section(ref previewOpen, "同高跳跃估算与配置")) return;
        var air = brain != null ? brain.AirAnimations : null;
        var database = skills != null ? skills.MasterDatabase : null;
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            SkillBase skill;
            using (new EditorGUILayout.HorizontalScope())
            {
                previewIndex = EditorGUILayout.Popup(previewIndex, JumpLabels);
                skill = database != null ? database.GetSkillByID(JumpIds[previewIndex]) : null;
                Open("跳高 SO", skill);
            }
            float height = PreviewHeight(skill);
            if (height > 0f && !float.IsInfinity(height))
                DrawEstimate(height, gravity, multiplier, air);
            else
                EditorGUILayout.HelpBox("请检查 SkillController 的技能库、对应技能和目标高度。", MessageType.Warning);
            using (new EditorGUILayout.HorizontalScope())
            {
                Open("空中控制", brain);
                Open("落地阈值", air);
                Open("技能库", database);
            }
            EditorGUILayout.LabelField("切换预览不会换装。修改 SO 会影响共用它的角色。", EditorStyles.wordWrappedMiniLabel);
        }
    }

    private static float PreviewHeight(SkillBase skill) => skill switch
    {
        Skill20StdJump jump => jump.jumpHeight,
        Skill21JMStandingLongJump jump => jump.jumpHeight,
        Skill22JJZAxisJump jump => jump.jumpHeight,
        Skill23JDBlinkJump jump => jump.maxThrustHeight,
        _ => 0f
    };

    private static void Open(string label, Object config)
    {
        using (new EditorGUI.DisabledScope(config == null))
            if (GUILayout.Button(label, EditorStyles.miniButton))
                EditorUtility.OpenPropertyEditor(config);
    }

    private static void DrawEstimate(float height, float gravity, float multiplier, PK_AirLandingSetSO air)
    {
        float takeoff = PK_JumpMotion.TakeoffSpeed(height, gravity);
        float rise = takeoff / -gravity;
        float fall = Mathf.Sqrt(2f * height / (-gravity * multiplier));
        float impact = -gravity * multiplier * fall;
        EditorGUILayout.LabelField($"目标高 {height:0.##} m     起跳 {takeoff:0.##} m/s     滞空 {rise + fall:0.00} s", EditorStyles.wordWrappedLabel);
        EditorGUILayout.LabelField($"上升 {rise:0.00} s     下落 {fall:0.00} s     触地 {impact:0.00} m/s", EditorStyles.wordWrappedLabel);
        if (air != null)
        {
            bool heavy = impact >= air.HeavyLandingSpeed;
            EditorGUILayout.LabelField($"预计{(heavy ? "重" : "轻")}落地     重落地阈值 ≥ {air.HeavyLandingSpeed:0.##} m/s", EditorStyles.wordWrappedLabel);
        }
        EditorGUILayout.LabelField("按无障碍、同高度起落估算。实际结果受帧步长和碰撞影响。", EditorStyles.wordWrappedMiniLabel);
    }

    private static void DrawRuntime(PlayerCC player, PK_PlayerControllerBrain brain)
    {
        EditorGUILayout.LabelField("竖直速度", $"{player.VerticalVelocity:0.00} m/s");
        EditorGUILayout.LabelField("地面跳跃 CD", player.GroundJumpReady ? "已就绪" : "冷却中");
        EditorGUILayout.LabelField("当前姿态", player.CurrentPosture.ToString());
        EditorGUILayout.LabelField("接地 / 隐身 / 免摔", string.Join(" / ",
            player.isGrounded ? "是" : "否", player.IsCloaked ? "是" : "否", player.isClimbInvincible ? "是" : "否"));
        var death = player.GetComponent<PlayerDeath>();
        if (death != null)
            EditorGUILayout.LabelField(death.IsDead ? "重生点（已死亡）" : "重生点", death.CurrentCheckpoint.ToString("F1"));
        if (brain == null) return;
        EditorGUILayout.LabelField("实际水平速度", $"{brain.ActualHorizontalSpeed:0.00} m/s");
        EditorGUILayout.LabelField(new GUIContent("可继承水平速度", "起跳和离台使用的有效速度，已排除碰撞挤出与侧面阻挡。"),
            new GUIContent($"{brain.InheritableHorizontalSpeed:0.00} m/s"));
        if (brain.LastLandingVerticalSpeed < 0f)
            EditorGUILayout.LabelField("上次触地", $"{-brain.LastLandingVerticalSpeed:0.00} m/s · " +
                (brain.LastLandingWasMoving ? "移动" : "原地") + (brain.LastLandingWasHeavy ? "重落地" : "轻落地"));
    }
}

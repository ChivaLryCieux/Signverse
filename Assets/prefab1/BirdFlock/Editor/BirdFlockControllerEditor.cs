using StillTime.Birds;
using UnityEditor;
using UnityEngine;

namespace StillTime.Birds.EditorTools
{
    [CustomEditor(typeof(BirdFlockController))]
    public sealed class BirdFlockControllerEditor : UnityEditor.Editor
    {
        private SerializedObject so;
        private SerializedProperty prop;

        private void OnEnable()
        {
            so = serializedObject;
        }

        public override void OnInspectorGUI()
        {
            so.Update();

            Section("区域 / 预制体");
            P("flightArea", "飞行区域");
            P("birdPrefab", "鸟预制体");

            Section("攻击范围");
            P("attackArea", "攻击范围");

            Section("玩家目标点");
            P("player", "玩家");
            P("playerTarget", "玩家目标点");
            P("attackTargetCollider", "攻击目标碰撞体");

            SerializedProperty targetProp = so.FindProperty("playerTarget");
            SerializedProperty colliderProp = so.FindProperty("attackTargetCollider");
            Transform targetTransform = targetProp != null ? targetProp.objectReferenceValue as Transform : null;
            Collider targetCollider = colliderProp != null ? colliderProp.objectReferenceValue as Collider : null;
            if (targetTransform != null && targetCollider == null && targetTransform.GetComponent<Collider>() == null)
            {
                EditorGUILayout.HelpBox(
                    "Player Target 上没有 Collider。请给这个空物体加 CapsuleCollider / BoxCollider，再把该 Collider 拖到“攻击目标碰撞体”；否则鸟只能使用 Player 上的 CharacterController，或者回退到中心攻击。",
                    MessageType.Warning);
            }

            Section("鸟群");
            P("birdCount", "鸟数量");
            P("flightMode", "飞行模式");
            P("birdSizeFromPlayer", "鸟尺寸比例");
            P("birdSizeScale", "鸟尺寸缩放");
            P("birdSizeRandom", "鸟尺寸随机");
            P("wingPhaseRandom", "振翅相位随机");
            P("fallbackPlayerHeight", "备用角色高度");

            Section("飞行高度（相对区域中心）");
            P("flightHeight", "飞行高度");
            P("heightVariation", "高度随机");
            P("heightBob", "上下浮动");
            P("bobSpeed", "浮动速度");

            Section("鸟群行为");
            P("maxSpeed", "最大速度");
            P("turnSpeed", "转向速度");
            P("neighborRadius", "邻居半径");
            P("separationRadius", "分离半径");
            P("separationWeight", "分离权重");
            P("alignmentWeight", "对齐权重");
            P("cohesionWeight", "聚合权重");
            P("boundsWeight", "边界回推");
            P("heightWeight", "高度回正");
            P("wanderStrength", "随机扰动");
            P("areaMargin", "区域边距");

            Section("绕圈模式");
            P("orbitRadiusFactor", "绕圈半径比例");
            P("orbitSpeed", "绕圈速度");
            P("orbitSeek", "绕圈回正");

            Section("漂浮模式");
            P("floatSpread", "漂浮散布");
            P("floatBobSpeed", "漂浮起伏速度");

            Section("漫游模式");
            P("roamRadiusFactor", "漫游半径比例");
            P("roamRetargetTime", "漫游换点时间");

            Section("攻击");
            P("detectionRadius", "检测半径（备用）");
            P("attackSpeedMultiplier", "扑击速度倍率");
            P("attackTransitionSpeed", "攻击转场速度");
            P("attackApproachMinSpeed", "攻击起始速度");
            P("attackApproachExponent", "攻击加速指数");
            P("attackSpread", "攻击散布");
            P("attackFollowDelay", "攻击跟随延迟");
            P("attackHeight", "攻击高度");
            P("attackHeightRandom", "攻击高度随机");
            P("attackOrbitRadius", "攻击环绕半径");
            P("attackSeparationScale", "攻击时分离强度");
            P("peckAmount", "啄击深入");
            P("peckSpeed", "啄击速度");
            P("attackHitDistance", "命中距离");
            P("attackSurfaceDistance", "攻击表面距离");
            P("attackInterval", "啄击间隔");
            P("attackKnockback", "啄击回弹");
            P("returnHysteresis", "返回缓冲（备用）");

            Section("驱散");
            P("disperseDuration", "驱散持续时间");
            P("disperseSpeedMultiplier", "驱散速度倍率");
            P("returnAfterDisperse", "驱散后返回");
            P("enableSpaceDisperseTest", "空格测试驱散");
            P("onDisperseStarted", "驱散开始");
            P("onDisperseFinished", "驱散结束");

            if (GUILayout.Button("测试驱散"))
                ((BirdFlockController)target).Disperse();

            Section("事件");
            P("onBirdAttack", "鸟命中玩家时");

            Section("调试");
            P("drawGizmos", "绘制辅助线");

            so.ApplyModifiedProperties();
        }

        private void Section(string title)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private void P(string name, string label)
        {
            prop = so.FindProperty(name);
            if (prop == null)
            {
                EditorGUILayout.HelpBox("缺少字段：" + name, MessageType.Warning);
                return;
            }

            EditorGUILayout.PropertyField(prop, new GUIContent(label), true);
        }
    }
}

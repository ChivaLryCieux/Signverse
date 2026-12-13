using UnityEngine;

namespace Skills
{
    [CreateAssetMenu(fileName = "23-jd", menuName = "Game/Skills/23 JD Jetpack")]
    public class Skill23JDBlinkJump : SkillBase
    {
        // ===== 元数据 =====

        // ===== 物理控制 =====
        [Header("喷气背包")]
        public float startHeight = 1f;
        public float accumulateThrustSpeed = 1f;
        public float maxThrustHeight = 5f;
        public float PureThrustTime = 0.5f;

        [Header("运行时")]
        public float ThrustHeight;

        private bool isCharging;

        // 激活喷气背包蓄力流程。
        public override void OnActivate(GameObject user, PlayerCC controller, PlayerCC.Posture posture)
        {
            if (posture == PlayerCC.Posture.Grounded)
            {
                BeginCharge();
            }
        }

        // 每帧处理按住蓄力和松开发射。
        public override void OnUpdate(GameObject user, PlayerCC controller, PlayerCC.Posture posture)
        {
            if (controller.WasJumpPressed() && posture == PlayerCC.Posture.Grounded)
            {
                BeginCharge();
            }

            if (!isCharging)
            {
                return;
            }

            if (!controller.CanReadInput || posture != PlayerCC.Posture.Grounded)
            {
                CancelCharge();
                return;
            }

            if (controller.IsJumpPressed())
            {
                bool standardMove = controller.UsesEquippedSkillLoadout
                    ? controller.HasEquippedSkill<Skill10StdMove>()
                    : controller.HasUnlockedSkill<Skill10StdMove>();
                controller.ShowCharge(preferLocomotion: standardMove);
                ThrustHeight = Mathf.Min(maxThrustHeight, ThrustHeight + accumulateThrustSpeed * Time.deltaTime);
                return;
            }

            if (controller.WasJumpReleased())
            {
                Launch(controller);
            }
        }

        // 初始化蓄力状态和起始推力高度。
        private void BeginCharge()
        {
            isCharging = true;
            ThrustHeight = Mathf.Clamp(startHeight, 0f, maxThrustHeight);
        }

        private void CancelCharge()
        {
            isCharging = false;
            ThrustHeight = 0f;
        }

        // 根据蓄力高度设置竖直速度，并短暂禁用横向输入。
        private void Launch(PlayerCC controller)
        {
            isCharging = false;

            float launchHeight = Mathf.Clamp(ThrustHeight, 0f, maxThrustHeight);
            if (!controller.TryJump(launchHeight, boosted: true)) return;
            controller.DisableMoveXFor(PureThrustTime);
        }

        // ===== 动画控制 =====
    }
}

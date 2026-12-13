using UnityEngine;

namespace Skills
{
    [CreateAssetMenu(fileName = "20-StdJump", menuName = "Game/Skills/20 Standard Jump")]
    public class Skill20StdJump : SkillBase
    {
        [Header("基础跳跃")]
        public float jumpHeight = 3f;
        [Tooltip("起跳瞬间横向输入超过该值时，JumpType 记为跑动跳。0=静立跳，1=跑动跳。")]
        public float runJumpInputThreshold = 0.1f;

        public override void OnActivate(GameObject user, PlayerCC controller, PlayerCC.Posture posture)
        {
            if (posture != PlayerCC.Posture.Grounded)
            {
                return;
            }

            controller.TryJump(jumpHeight);
        }

        public override void OnUpdate(GameObject user, PlayerCC controller, PlayerCC.Posture posture)
        {
            if (controller.WasJumpPressed())
            {
                OnActivate(user, controller, posture);
            }
        }
    }
}

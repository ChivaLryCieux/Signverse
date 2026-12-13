using System;

/// <summary>与帧率无关的跳跃积分、飞行时间与入地速度计算。</summary>
public static class PK_JumpMotion
{
    /// <summary>继承带方向的水平速度，按本帧输入推进速度，返回本帧水平位移（米）。</summary>
    public static float AdvanceAirHorizontal(ref float speed, int input, float runSpeed,
        float acceleration, float deltaTime)
    {
        if (deltaTime <= 0f) return 0f;
        if (runSpeed <= 0f || acceleration <= 0f) return speed * deltaTime;

        // 松键保留惯性。若离台时带有额外速度，只逐步回落超出跑速的部分。
        float target = input == 0 ? Math.Clamp(speed, -runSpeed, runSpeed) : input * runSpeed;
        float difference = target - speed;
        if (difference == 0f) return speed * deltaTime;

        // 先积分匀加速段，再用目标速度走完帧内剩余时间。
        float timeToTarget = Math.Abs(difference) / acceleration;
        float acceleratingTime = Math.Min(deltaTime, timeToTarget);
        float previous = speed;
        speed = timeToTarget <= deltaTime ? target : speed + Math.Sign(difference) * acceleration * deltaTime;
        return (previous + speed) * 0.5f * acceleratingTime + speed * (deltaTime - acceleratingTime);
    }

    public static float TakeoffSpeed(float height, float gravity)
    {
        return gravity < 0f && height > 0f ? (float)Math.Sqrt(-2d * gravity * height) : 0f;
    }

    public static float FlightTime(float height, float gravity, float fallMultiplier = 1f)
    {
        if (gravity >= 0f || height <= 0f) return 0f;
        return TakeoffSpeed(height, gravity) / -gravity +
            (float)Math.Sqrt(2d * height / (-gravity * Math.Max(1f, fallMultiplier)));
    }
}

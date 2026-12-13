using System;

[Serializable]
public sealed class PK_RunStartClipTransition : PK_ClipTransition
{
    public override void OnEnd(PK_PlayerControllerBrain brain)
    {
        brain.CompleteRunStart();
    }
}

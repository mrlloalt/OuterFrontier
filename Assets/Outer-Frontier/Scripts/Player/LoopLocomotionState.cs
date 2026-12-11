using UnityEngine;

public sealed class LoopLocomotionState : StateMachineBehaviour
{
    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator == null || animator.IsInTransition(layerIndex) || stateInfo.loop || stateInfo.normalizedTime < 0.985f)
            return;

        animator.Play(stateInfo.fullPathHash, layerIndex, 0f);
    }
}
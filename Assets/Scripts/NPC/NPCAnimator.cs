using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Drives NPC Animator based on NavMeshAgent movement speed.
/// Falls back gracefully if no AnimatorController is assigned.
/// </summary>
public class NPCAnimator : MonoBehaviour
{
    Animator animator;
    NavMeshAgent agent;
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    bool hasController;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();

        if (animator != null)
        {
            hasController = animator.runtimeAnimatorController != null;
            if (!hasController)
            {
                // Try loading controller at runtime
                var controller = Resources.Load<RuntimeAnimatorController>("NPC_Controller");
                if (controller != null)
                {
                    animator.runtimeAnimatorController = controller;
                    hasController = true;
                }
                else
                {
                    // No controller available — disable animator to prevent T-pose
                    // NPC will just slide around but won't T-pose
                    animator.enabled = false;
                }
            }
        }
    }

    void Update()
    {
        if (!hasController || animator == null || agent == null) return;
        float speed = agent.velocity.magnitude / Mathf.Max(agent.speed, 0.01f);
        animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
    }
}

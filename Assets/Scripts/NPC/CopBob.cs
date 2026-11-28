using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Simple walk bob for the Bean Cop (no humanoid rig).
/// Bobs up/down and tilts side-to-side while moving.
/// </summary>
public class CopBob : MonoBehaviour
{
    NavMeshAgent agent;
    Transform model;
    float bobPhase;
    Vector3 modelBasePos;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        model = transform.Find("Model");
        if (model != null)
            modelBasePos = model.localPosition;
    }

    void Update()
    {
        if (agent == null || model == null) return;

        float speed = agent.velocity.magnitude;
        if (speed > 0.2f)
        {
            bobPhase += Time.deltaTime * 8f;
            float bob = Mathf.Sin(bobPhase) * 0.08f;
            float tilt = Mathf.Sin(bobPhase * 0.5f) * 3f;
            model.localPosition = modelBasePos + new Vector3(0, bob, 0);
            model.localRotation = Quaternion.Euler(0, 0, tilt);
        }
        else
        {
            model.localPosition = Vector3.Lerp(model.localPosition, modelBasePos, Time.deltaTime * 5f);
            model.localRotation = Quaternion.Lerp(model.localRotation, Quaternion.identity, Time.deltaTime * 5f);
        }
    }
}

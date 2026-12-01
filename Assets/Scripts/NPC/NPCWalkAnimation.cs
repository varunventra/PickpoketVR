using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Procedural walk animation for Quaternius NPC models (Generic rig).
/// Swings upper legs and upper arms using world-space rotation around
/// the NPC's right axis, so it works regardless of bone local orientation.
/// </summary>
public class NPCWalkAnimation : MonoBehaviour
{
    float bobSpeed = 8f;
    float legSwing = 20f;       // degrees of upper leg swing
    float armSwing = 12f;       // degrees of upper arm swing

    NavMeshAgent agent;
    float cycleTimer;
    float smoothSpeed;

    // Bone references
    Transform upperLegL, upperLegR;
    Transform upperArmL, upperArmR;

    // Base rotations (rest pose)
    Quaternion upperLegLBase, upperLegRBase;
    Quaternion upperArmLBase, upperArmRBase;

    public void Setup(NPCPersonality personality)
    {
        switch (personality.visualType)
        {
            case NPCPersonality.NPCVisualType.Businessman:
            case NPCPersonality.NPCVisualType.Businesswoman:
                bobSpeed = 10f; legSwing = 15f; armSwing = 8f;
                break;
            case NPCPersonality.NPCVisualType.Adventurer:
                bobSpeed = 7f; legSwing = 25f; armSwing = 15f;
                break;
            case NPCPersonality.NPCVisualType.ConstructionMale:
            case NPCPersonality.NPCVisualType.ConstructionFemale:
                bobSpeed = 7f; legSwing = 22f; armSwing = 14f;
                break;
            case NPCPersonality.NPCVisualType.ElderlyMale:
            case NPCPersonality.NPCVisualType.ElderlyFemale:
                bobSpeed = 4f; legSwing = 12f; armSwing = 6f;
                break;
            case NPCPersonality.NPCVisualType.BrokeMale:
            case NPCPersonality.NPCVisualType.BrokeFemale:
                bobSpeed = 6f; legSwing = 16f; armSwing = 8f;
                break;
            case NPCPersonality.NPCVisualType.Punk:
                bobSpeed = 6f; legSwing = 18f; armSwing = 12f;
                break;
            case NPCPersonality.NPCVisualType.Cop:
                bobSpeed = 9f; legSwing = 18f; armSwing = 10f;
                break;
            default:
                bobSpeed = 8f; legSwing = 18f; armSwing = 10f;
                break;
        }

        bobSpeed += Random.Range(-0.5f, 0.5f);
        cycleTimer = Random.Range(0f, Mathf.PI * 2f);
    }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        FindBones();
        SaveBaseRotations();
    }

    void FindBones()
    {
        foreach (var t in GetComponentsInChildren<Transform>())
        {
            string n = t.name;
            if (n == "UpperLeg.L" || n == "LeftUpLeg" || n == "Thigh.L") upperLegL = t;
            if (n == "UpperLeg.R" || n == "RightUpLeg" || n == "Thigh.R") upperLegR = t;
            if (n == "UpperArm.L" || n == "LeftArm") upperArmL = t;
            if (n == "UpperArm.R" || n == "RightArm") upperArmR = t;
        }
    }

    void SaveBaseRotations()
    {
        if (upperLegL) upperLegLBase = upperLegL.localRotation;
        if (upperLegR) upperLegRBase = upperLegR.localRotation;
        if (upperArmL) upperArmLBase = upperArmL.localRotation;
        if (upperArmR) upperArmRBase = upperArmR.localRotation;
    }

    void LateUpdate()
    {
        if (agent == null) return;

        float currentSpeed = agent.velocity.magnitude;
        smoothSpeed = Mathf.Lerp(smoothSpeed, currentSpeed, Time.deltaTime * 6f);
        float moveFactor = Mathf.Clamp01(smoothSpeed / Mathf.Max(agent.speed, 0.1f));

        if (moveFactor < 0.05f)
        {
            LerpToRest(Time.deltaTime * 4f);
            return;
        }

        cycleTimer += Time.deltaTime * bobSpeed * moveFactor;
        float sin = Mathf.Sin(cycleTimer);
        float m = moveFactor;

        // Swing axis: NPC's right direction in world space.
        // Rotating around this axis swings limbs forward/back
        // regardless of bone local orientation.
        Vector3 swingAxis = transform.right;

        // Upper legs: swing forward/back alternately
        if (upperLegL != null)
        {
            upperLegL.localRotation = upperLegLBase;
            upperLegL.rotation = Quaternion.AngleAxis(sin * legSwing * m, swingAxis) * upperLegL.rotation;
        }
        if (upperLegR != null)
        {
            upperLegR.localRotation = upperLegRBase;
            upperLegR.rotation = Quaternion.AngleAxis(-sin * legSwing * m, swingAxis) * upperLegR.rotation;
        }

        // Upper arms: counter-swing (opposite to legs)
        if (upperArmL != null)
        {
            upperArmL.localRotation = upperArmLBase;
            upperArmL.rotation = Quaternion.AngleAxis(-sin * armSwing * m, swingAxis) * upperArmL.rotation;
        }
        if (upperArmR != null)
        {
            upperArmR.localRotation = upperArmRBase;
            upperArmR.rotation = Quaternion.AngleAxis(sin * armSwing * m, swingAxis) * upperArmR.rotation;
        }
    }

    void LerpToRest(float t)
    {
        if (upperLegL) upperLegL.localRotation = Quaternion.Slerp(upperLegL.localRotation, upperLegLBase, t);
        if (upperLegR) upperLegR.localRotation = Quaternion.Slerp(upperLegR.localRotation, upperLegRBase, t);
        if (upperArmL) upperArmL.localRotation = Quaternion.Slerp(upperArmL.localRotation, upperArmLBase, t);
        if (upperArmR) upperArmR.localRotation = Quaternion.Slerp(upperArmR.localRotation, upperArmRBase, t);
    }
}

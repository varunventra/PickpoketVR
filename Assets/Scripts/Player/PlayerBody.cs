using UnityEngine;

/// <summary>
/// Creates a visible player body that follows the camera.
/// Uses a dedicated layer so the main camera culls body parts that are too close,
/// while they remain visible from third-person or in mirrors.
/// Shows hands at controller positions + torso/legs when looking down.
/// </summary>
public class PlayerBody : MonoBehaviour
{
    [Header("Body Parts")]
    public Transform cameraTransform;
    public Transform leftHandTarget;
    public Transform rightHandTarget;

    [Header("Settings")]
    public int bodyLayer = 6; // layer index for player body (must not conflict)
    public float cameraNearClip = 0.2f; // near clip to avoid seeing torso too close

    // Created at runtime
    Transform bodyRoot;
    Transform torso;
    Transform leftArm;
    Transform rightArm;
    Transform leftHandVisual;
    Transform rightHandVisual;

    Material bodyMat;
    Material handMat;
    Material pantsMat;
    Material shoeMat;

    void Start()
    {
        if (cameraTransform == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }
        if (leftHandTarget == null)
            leftHandTarget = transform.Find("Camera Offset/Left Hand Controller");
        if (rightHandTarget == null)
            rightHandTarget = transform.Find("Camera Offset/Right Hand Controller");

        // Set camera near clip plane so we don't see body parts clipping
        if (cameraTransform != null)
        {
            var cam = cameraTransform.GetComponent<Camera>();
            if (cam != null)
                cam.nearClipPlane = cameraNearClip;
        }

        CreateBody();
    }

    void CreateBody()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        // Materials — Schedule 1 style muted colors
        bodyMat = new Material(shader);
        bodyMat.color = new Color(0.35f, 0.45f, 0.38f); // olive green hoodie

        handMat = new Material(shader);
        handMat.color = new Color(0.85f, 0.72f, 0.58f); // skin tone

        pantsMat = new Material(shader);
        pantsMat.color = new Color(0.25f, 0.25f, 0.3f); // dark jeans

        shoeMat = new Material(shader);
        shoeMat.color = new Color(0.2f, 0.18f, 0.15f); // dark shoes

        bodyRoot = new GameObject("PlayerBodyVisual").transform;
        bodyRoot.SetParent(transform);
        bodyRoot.localPosition = Vector3.zero;

        // === TORSO (visible when looking down) ===
        torso = CreatePart("Torso", bodyRoot, PrimitiveType.Capsule,
            new Vector3(0, 0.85f, 0.05f), new Vector3(0.35f, 0.3f, 0.2f), bodyMat);

        // === LEGS ===
        CreatePart("LeftLeg", bodyRoot, PrimitiveType.Capsule,
            new Vector3(-0.1f, 0.4f, 0), new Vector3(0.13f, 0.25f, 0.13f), pantsMat);
        CreatePart("RightLeg", bodyRoot, PrimitiveType.Capsule,
            new Vector3(0.1f, 0.4f, 0), new Vector3(0.13f, 0.25f, 0.13f), pantsMat);

        // === SHOES ===
        CreatePart("LeftShoe", bodyRoot, PrimitiveType.Cube,
            new Vector3(-0.1f, 0.08f, 0.05f), new Vector3(0.12f, 0.08f, 0.2f), shoeMat);
        CreatePart("RightShoe", bodyRoot, PrimitiveType.Cube,
            new Vector3(0.1f, 0.08f, 0.05f), new Vector3(0.12f, 0.08f, 0.2f), shoeMat);

        // === ARMS ===
        leftArm = CreatePart("LeftArm", bodyRoot, PrimitiveType.Capsule,
            new Vector3(-0.25f, 0.95f, 0), new Vector3(0.08f, 0.18f, 0.08f), bodyMat);
        rightArm = CreatePart("RightArm", bodyRoot, PrimitiveType.Capsule,
            new Vector3(0.25f, 0.95f, 0), new Vector3(0.08f, 0.18f, 0.08f), bodyMat);

        // === HANDS ===
        leftHandVisual = CreateHand("LeftHandVisual", bodyRoot, handMat);
        rightHandVisual = CreateHand("RightHandVisual", bodyRoot, handMat);
    }

    Transform CreatePart(string name, Transform parent, PrimitiveType type,
        Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = mat;

        // Remove collider so body doesn't interfere with physics
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        return go.transform;
    }

    Transform CreateHand(string name, Transform parent, Material mat)
    {
        var hand = new GameObject(name);
        hand.transform.SetParent(parent);

        // Palm
        var palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        palm.name = "Palm";
        palm.transform.SetParent(hand.transform);
        palm.transform.localPosition = Vector3.zero;
        palm.transform.localScale = new Vector3(0.08f, 0.03f, 0.1f);
        palm.GetComponent<Renderer>().sharedMaterial = mat;
        Destroy(palm.GetComponent<Collider>());

        // Fingers
        for (int i = 0; i < 4; i++)
        {
            var finger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            finger.name = $"Finger_{i}";
            finger.transform.SetParent(hand.transform);
            float x = -0.025f + i * 0.018f;
            finger.transform.localPosition = new Vector3(x, 0, 0.065f);
            finger.transform.localScale = new Vector3(0.012f, 0.02f, 0.04f);
            finger.GetComponent<Renderer>().sharedMaterial = mat;
            Destroy(finger.GetComponent<Collider>());
        }

        // Thumb
        var thumb = GameObject.CreatePrimitive(PrimitiveType.Cube);
        thumb.name = "Thumb";
        thumb.transform.SetParent(hand.transform);
        thumb.transform.localPosition = new Vector3(0.045f, 0, 0.02f);
        thumb.transform.localRotation = Quaternion.Euler(0, -30, 0);
        thumb.transform.localScale = new Vector3(0.015f, 0.02f, 0.035f);
        thumb.GetComponent<Renderer>().sharedMaterial = mat;
        Destroy(thumb.GetComponent<Collider>());

        return hand.transform;
    }

    void LateUpdate()
    {
        if (cameraTransform == null || bodyRoot == null) return;

        // Body follows player position, only rotates on Y axis
        float yRot = cameraTransform.eulerAngles.y;
        bodyRoot.position = transform.position;
        bodyRoot.rotation = Quaternion.Euler(0, yRot, 0);

        // Hands follow the *virtual* hand pose from PickpocketHand (pseudo-haptics:
        // C/D lag, tremor, weight dip, scale) — falls back to the raw controller pose.
        ApplyHandVisual(leftHandVisual, leftHandTarget, ref leftPickpocket);
        ApplyHandVisual(rightHandVisual, rightHandTarget, ref rightPickpocket);

        // Arms stretch toward hands
        StretchArm(leftArm, leftHandVisual != null ? leftHandVisual : leftHandTarget, new Vector3(-0.2f, 1.05f, 0));
        StretchArm(rightArm, rightHandVisual != null ? rightHandVisual : rightHandTarget, new Vector3(0.2f, 1.05f, 0));
    }

    PickpocketHand leftPickpocket, rightPickpocket;

    void ApplyHandVisual(Transform visual, Transform target, ref PickpocketHand pickpocket)
    {
        if (visual == null || target == null) return;
        if (pickpocket == null) pickpocket = target.GetComponent<PickpocketHand>();

        if (pickpocket != null)
        {
            visual.position = pickpocket.VisualPosition;
            visual.localScale = Vector3.one * pickpocket.VisualScale;
        }
        else
        {
            visual.position = target.position;
        }
        visual.rotation = target.rotation;
    }

    void StretchArm(Transform arm, Transform handTarget, Vector3 shoulderOffset)
    {
        if (arm == null || handTarget == null || bodyRoot == null) return;

        Vector3 shoulder = bodyRoot.TransformPoint(shoulderOffset);
        arm.position = Vector3.Lerp(shoulder, handTarget.position, 0.5f);
        arm.LookAt(handTarget.position);
        arm.Rotate(90, 0, 0);
        float dist = Vector3.Distance(shoulder, handTarget.position);
        arm.localScale = new Vector3(0.07f, dist * 0.5f, 0.07f);
    }
}

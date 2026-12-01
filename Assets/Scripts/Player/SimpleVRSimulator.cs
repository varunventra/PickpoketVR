using UnityEngine;

/// <summary>
/// Keyboard+mouse controller (primary platform) — also drives locomotion when a headset is active.
/// WASD = move, Shift = sprint (fast but loud: nearby pedestrians and cops notice), mouse = look.
/// Debug: hold Left Alt / Space + mouse to move the left / right hand manually.
/// </summary>
public class SimpleVRSimulator : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    [Tooltip("Shift. Faster than a chasing cop (4 m/s) — you CAN outrun them, but running draws attention")]
    public float sprintSpeed = 5.5f;
    public float lookSpeed = 2f;
    public float handMoveSpeed = 2f;

    [Header("References")]
    public Transform cameraTransform;
    public Transform leftHand;
    public Transform rightHand;

    float rotX;
    float rotY;
    bool controllingLeftHand;
    bool controllingRightHand;
    CharacterController cc;

    void Start()
    {
        // Tracking stays off until a headset is actually running (see ApplyVRMode)
        foreach (var tpd in GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>(true))
            tpd.enabled = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cc = GetComponent<CharacterController>();

        // Auto-find references if not set
        if (cameraTransform == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }
        if (leftHand == null)
        {
            var lh = transform.Find("Camera Offset/Left Hand Controller");
            if (lh != null) leftHand = lh;
        }
        if (rightHand == null)
        {
            var rh = transform.Find("Camera Offset/Right Hand Controller");
            if (rh != null) rightHand = rh;
        }
    }

    [Header("VR Locomotion (headset only)")]
    public float vrMoveSpeed = 2.5f;
    public float snapTurnDegrees = 45f;

    bool vrModeApplied;
    bool snapTurnLatched;

    /// <summary>True while the player is sprinting (read by Pedestrian/CopAI for "running draws attention").</summary>
    public static bool IsSprinting { get; private set; }

    void Update()
    {
        if (!GameManager.Instance || !GameManager.Instance.isGameActive)
        {
            // Still allow looking around even if game hasn't started
            // But start the game on first input
            if (Input.anyKeyDown && GameManager.Instance != null)
                GameManager.Instance.StartGame();
        }

        // Switch rigs when a headset comes online (or goes away)
        bool headset = VRMode.IsDeviceActive;
        if (headset != vrModeApplied) ApplyVRMode(headset);

        if (headset)
        {
            // Headset: tracking drives camera + hands; keyboard still works for movement
            HandleMovement();
            HandleVRLocomotion();
            return;
        }

        HandleCursor();
        HandleLook();
        HandleMovement();
        HandleHands();
        HandleGrab();
    }

    /// <summary>Enable head/hand tracking only when a headset is running, so desktop control isn't overwritten.</summary>
    void ApplyVRMode(bool headset)
    {
        vrModeApplied = headset;
        foreach (var tpd in GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>(true))
            tpd.enabled = headset;

        if (headset)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        Debug.Log($"[SimpleVRSimulator] {(headset ? "Headset detected — VR tracking ON" : "No headset — desktop controls")}");
    }

    void HandleVRLocomotion()
    {
        var left = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
        var right = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);

        // Left stick: smooth move relative to where the head is facing
        if (left.isValid && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 stick)
            && stick.sqrMagnitude > 0.04f && cameraTransform != null)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 rightDir = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            float speed = VRSprintHeld() ? sprintSpeed : vrMoveSpeed;
            IsSprinting |= VRSprintHeld();
            Vector3 move = (fwd * stick.y + rightDir * stick.x) * speed * Time.deltaTime;
            if (cc != null) cc.Move(move + Vector3.down * 9.8f * Time.deltaTime);
            else transform.position += move;
        }

        // Right stick: snap turn around the head position
        if (right.isValid && right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 turn))
        {
            if (!snapTurnLatched && Mathf.Abs(turn.x) > 0.7f && cameraTransform != null)
            {
                transform.RotateAround(cameraTransform.position, Vector3.up, Mathf.Sign(turn.x) * snapTurnDegrees);
                snapTurnLatched = true;
            }
            else if (Mathf.Abs(turn.x) < 0.3f)
            {
                snapTurnLatched = false;
            }
        }
    }

    void HandleCursor()
    {
        // Escape normally frees the cursor — but mid-steal Escape means "back out of the pocket",
        // and an unlocked cursor would hit the screen edge during the mouse pull-back
        if (Input.GetKeyDown(KeyCode.Escape) && !PickpocketHand.IsAnyHandActive)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void HandleLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;
        if (controllingLeftHand || controllingRightHand) return;
        // Don't move camera while pickpocketing (right-click controls reach)
        if (PickpocketHand.IsAnyHandActive) return;

        rotX += Input.GetAxis("Mouse X") * lookSpeed;
        rotY -= Input.GetAxis("Mouse Y") * lookSpeed;
        rotY = Mathf.Clamp(rotY, -80f, 80f);

        transform.rotation = Quaternion.Euler(0, rotX, 0);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(rotY, 0, 0);
    }

    void HandleMovement()
    {
        float h = TestHooks.MoveInput?.x ?? Input.GetAxis("Horizontal");
        float v = TestHooks.MoveInput?.y ?? Input.GetAxis("Vertical");

        Vector3 move = transform.right * h + transform.forward * v;
        move.y = 0;
        if (move.sqrMagnitude > 1f) move.Normalize(); // diagonal isn't faster

        bool wantsSprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || VRSprintHeld() || TestHooks.Sprint;
        IsSprinting = wantsSprint && move.sqrMagnitude > 0.01f && !PickpocketHand.IsAnyHandActive;
        float speed = IsSprinting ? sprintSpeed : moveSpeed;

        if (cc != null)
        {
            cc.Move(move * speed * Time.deltaTime + Vector3.down * 9.8f * Time.deltaTime);
        }
        else
        {
            transform.position += move * speed * Time.deltaTime;
        }
    }

    /// <summary>VR: click the left stick to sprint.</summary>
    bool VRSprintHeld()
    {
        if (!vrModeApplied) return false;
        var left = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
        return left.isValid && left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool click) && click;
    }

    void HandleHands()
    {
        // Don't manually control hands during pickpocketing
        if (PickpocketHand.IsAnyHandActive) return;

        // Debug hand control (Shift is sprint)
        controllingLeftHand = Input.GetKey(KeyCode.LeftAlt);
        controllingRightHand = Input.GetKey(KeyCode.Space);

        if (Cursor.lockState != CursorLockMode.Locked) return;

        Transform hand = null;
        if (controllingLeftHand) hand = leftHand;
        if (controllingRightHand) hand = rightHand;

        if (hand != null)
        {
            float mx = Input.GetAxis("Mouse X") * handMoveSpeed * Time.deltaTime;
            float my = Input.GetAxis("Mouse Y") * handMoveSpeed * Time.deltaTime;
            hand.localPosition += new Vector3(mx, my, 0);

            // Scroll wheel to push hand forward/back
            float scroll = Input.GetAxis("Mouse ScrollWheel") * 0.5f;
            hand.localPosition += new Vector3(0, 0, scroll);
        }
    }

    void HandleGrab()
    {
        // Pickpocketing input lives in PickpocketHand (G / mouse / Escape).
    }

    void OnDisable()
    {
        IsSprinting = false;
    }
}

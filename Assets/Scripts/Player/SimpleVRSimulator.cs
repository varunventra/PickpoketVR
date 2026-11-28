using UnityEngine;

/// <summary>
/// Simple keyboard+mouse controller for testing without VR headset.
/// WASD to move, mouse to look, left shift = move left hand, space = move right hand.
/// Left click = grab/steal with active hand.
/// </summary>
public class SimpleVRSimulator : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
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

    void Update()
    {
        if (!GameManager.Instance || !GameManager.Instance.isGameActive)
        {
            // Still allow looking around even if game hasn't started
            // But start the game on first input
            if (Input.anyKeyDown && GameManager.Instance != null)
                GameManager.Instance.StartGame();
        }

        HandleCursor();
        HandleLook();
        HandleMovement();
        HandleHands();
        HandleGrab();
    }

    void HandleCursor()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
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

        rotX += Input.GetAxis("Mouse X") * lookSpeed;
        rotY -= Input.GetAxis("Mouse Y") * lookSpeed;
        rotY = Mathf.Clamp(rotY, -80f, 80f);

        transform.rotation = Quaternion.Euler(0, rotX, 0);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(rotY, 0, 0);
    }

    void HandleMovement()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        Vector3 move = transform.right * h + transform.forward * v;
        move.y = 0;

        if (cc != null)
        {
            cc.Move(move * moveSpeed * Time.deltaTime + Vector3.down * 9.8f * Time.deltaTime);
        }
        else
        {
            transform.position += move * moveSpeed * Time.deltaTime;
        }
    }

    void HandleHands()
    {
        controllingLeftHand = Input.GetKey(KeyCode.LeftShift);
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
        // Grab-based pickpocket — no button needed.
        // Hand movement into pocket zone triggers everything automatically.
    }
}

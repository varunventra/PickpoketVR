using UnityEngine;
using UnityEditor;
using Unity.XR.CoreUtils;

public class SceneSetup
{
    [MenuItem("PickpoketVR/Setup Scene")]
    public static void SetupScene()
    {
        // ===== 1. CLEAN DEFAULT OBJECTS =====
        var oldCam = GameObject.Find("Main Camera");
        if (oldCam != null) Undo.DestroyObjectImmediate(oldCam);

        // ===== 2. XR ORIGIN =====
        var xrOriginGo = new GameObject("XR Origin");
        Undo.RegisterCreatedObjectUndo(xrOriginGo, "Create XR Origin");
        var xrOrigin = xrOriginGo.AddComponent<XROrigin>();

        var cameraOffset = new GameObject("Camera Offset");
        cameraOffset.transform.SetParent(xrOriginGo.transform);
        cameraOffset.transform.localPosition = Vector3.zero;

        var camGo = new GameObject("Main Camera");
        camGo.transform.SetParent(cameraOffset.transform);
        camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        camGo.AddComponent<AudioListener>();
        AddTrackedPose(camGo, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation", "<XRHMD>/trackingState");

        xrOrigin.CameraFloorOffsetObject = cameraOffset;
        xrOrigin.Camera = cam;

        // Left Hand
        var leftHand = new GameObject("Left Hand Controller");
        leftHand.transform.SetParent(cameraOffset.transform);
        leftHand.transform.localPosition = new Vector3(-0.2f, 1.3f, 0.3f);
        // Add sphere collider as hand trigger for pickpocket
        var leftCol = leftHand.AddComponent<SphereCollider>();
        leftCol.isTrigger = true;
        leftCol.radius = 0.15f;
        leftHand.AddComponent<Rigidbody>().isKinematic = true;
        leftHand.AddComponent<PickpocketHand>();
        AddTrackedPose(leftHand, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/deviceRotation", "<XRController>{LeftHand}/trackingState");

        // Right Hand
        var rightHand = new GameObject("Right Hand Controller");
        rightHand.transform.SetParent(cameraOffset.transform);
        rightHand.transform.localPosition = new Vector3(0.2f, 1.3f, 0.3f);
        var rightCol = rightHand.AddComponent<SphereCollider>();
        rightCol.isTrigger = true;
        rightCol.radius = 0.15f;
        rightHand.AddComponent<Rigidbody>().isKinematic = true;
        rightHand.AddComponent<PickpocketHand>();
        AddTrackedPose(rightHand, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/deviceRotation", "<XRController>{RightHand}/trackingState");

        // XR Interaction Toolkit expects one interaction manager in the scene (VR path)
        var xrimGo = new GameObject("XR Interaction Manager");
        Undo.RegisterCreatedObjectUndo(xrimGo, "Create XR Interaction Manager");
        xrimGo.AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();

        // Player body: collision, keyboard/mouse movement, visible hands. Spawn beside the fountain.
        var controller = xrOriginGo.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.3f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        xrOriginGo.AddComponent<SimpleVRSimulator>();
        xrOriginGo.AddComponent<PlayerBody>();
        xrOriginGo.transform.position = new Vector3(6f, 0f, 6f);

        // ===== 3. GAME MANAGERS =====
        var managersGo = new GameObject("--- Managers ---");
        Undo.RegisterCreatedObjectUndo(managersGo, "Create Managers");

        var gmGo = new GameObject("GameManager");
        gmGo.transform.SetParent(managersGo.transform);
        gmGo.AddComponent<GameManager>();

        var dmGo = new GameObject("DetectionManager");
        dmGo.transform.SetParent(managersGo.transform);
        dmGo.AddComponent<DetectionManager>();

        var spawnerGo = new GameObject("NPCSpawner");
        spawnerGo.transform.SetParent(managersGo.transform);
        var spawner = spawnerGo.AddComponent<NPCSpawner>();
        spawner.RefreshModelRegistry(); // builds can only spawn models listed in this registry

        AddManager<PseudoHaptics>(managersGo, "PseudoHaptics");
        AddManager<MoralTracker>(managersGo, "MoralTracker");
        AddManager<VisualEffects>(managersGo, "VisualEffects");
        AddManager<WorldPocketUI>(managersGo, "WorldPocketUI");
        AddManager<EventLogger>(managersGo, "EventLogger");
        AddManager<SessionSummary>(managersGo, "SessionSummary");

        // ===== 4. STREET BUILDER + NPC DESTINATIONS =====
        // StreetBuilder adds and bakes its own NavMeshSurface when you run PickpoketVR > Build Street.
        var streetGo = new GameObject("StreetBuilder");
        Undo.RegisterCreatedObjectUndo(streetGo, "Create StreetBuilder");
        streetGo.AddComponent<StreetBuilder>();

        var waypointGo = new GameObject("WaypointManager");
        Undo.RegisterCreatedObjectUndo(waypointGo, "Create WaypointManager");
        waypointGo.AddComponent<WaypointManager>();

        // ===== 5. UI CANVAS =====
        SetupUI();

        // ===== 6. ADD POCKEZONE TAG =====
        AddTag("PocketZone");

        Selection.activeGameObject = xrOriginGo;
        Debug.Log("[PickpoketVR] Scene setup complete! Next: PickpoketVR > Build Street (generates the city and bakes the NavMesh), save the scene, then press Play.");
    }

    /// <summary>VR path: drive a camera or hand from the headset / a controller. Ignored on keyboard + mouse.</summary>
    static void AddTrackedPose(GameObject go, string position, string rotation, string trackingState)
    {
        var tpd = go.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        tpd.trackingType = UnityEngine.InputSystem.XR.TrackedPoseDriver.TrackingType.RotationAndPosition;
        tpd.updateType = UnityEngine.InputSystem.XR.TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        tpd.positionInput = new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction(binding: position));
        tpd.rotationInput = new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction(binding: rotation));
        tpd.trackingStateInput = new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction(binding: trackingState));
    }

    static void AddManager<T>(GameObject parent, string name) where T : Component
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.AddComponent<T>();
    }

    static void SetupUI()
    {
        // Screen-space canvas. Every UI script below builds its own widgets at runtime,
        // so each one only needs an (active) host object under this canvas.
        var canvasGo = new GameObject("--- UI ---");
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create UI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        AddUI<DetectionBarUI>(canvasGo, "DetectionBar");          // detection meter (top)
        AddUI<ScoreUI>(canvasGo, "ScoreText");                    // $ counter
        AddUI<StealNotification>(canvasGo, "StealNotification");  // "+$120" pop-up
        // Game over + reflection screen. GameOverUI must sit on an object that stays active;
        // ReflectionUI is created by GameManager when the game starts.
        AddUI<GameOverUI>(canvasGo, "GameOverUI_Host");
        AddUI<PocketPeekUI>(canvasGo, "PocketPeekUI");            // screen-space pocket panel (fallback)
        AddUI<PickpocketTimingUI>(canvasGo, "PickpocketTimingUI");// reach/withdraw speed gauge
    }

    static void AddUI<T>(GameObject canvas, string name) where T : Component
    {
        var go = new GameObject(name);
        go.transform.SetParent(canvas.transform, false);
        go.AddComponent<T>();
    }

    static void AddTag(string tag)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tagsProp = tagManager.FindProperty("tags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
        Debug.Log($"[PickpoketVR] Added tag: {tag}");
    }
}

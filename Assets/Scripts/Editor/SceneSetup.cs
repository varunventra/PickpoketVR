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

        // Right Hand
        var rightHand = new GameObject("Right Hand Controller");
        rightHand.transform.SetParent(cameraOffset.transform);
        rightHand.transform.localPosition = new Vector3(0.2f, 1.3f, 0.3f);
        var rightCol = rightHand.AddComponent<SphereCollider>();
        rightCol.isTrigger = true;
        rightCol.radius = 0.15f;
        rightHand.AddComponent<Rigidbody>().isKinematic = true;
        rightHand.AddComponent<PickpocketHand>();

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
        spawnerGo.AddComponent<NPCSpawner>();

        var peekUIGo = new GameObject("PocketPeekUI");
        peekUIGo.transform.SetParent(managersGo.transform);
        peekUIGo.AddComponent<PocketPeekUI>();

        var moralGo = new GameObject("MoralTracker");
        moralGo.transform.SetParent(managersGo.transform);
        moralGo.AddComponent<MoralTracker>();

        // ===== 4. STREET BUILDER =====
        var streetGo = new GameObject("StreetBuilder");
        Undo.RegisterCreatedObjectUndo(streetGo, "Create StreetBuilder");
        streetGo.AddComponent<StreetBuilder>();

        // ===== 5. UI CANVAS =====
        SetupUI();

        // ===== 6. ADD POCKEZONE TAG =====
        AddTag("PocketZone");

        EditorUtility.DisplayDialog("PickpoketVR", "Scene setup complete!\n\nHit Play to generate the street and spawn NPCs.\n\nRemember to bake NavMesh after the street generates.", "OK");
        Debug.Log("[PickpoketVR] Scene setup complete!");
    }

    static void SetupUI()
    {
        // Create UI Canvas
        var canvasGo = new GameObject("--- UI ---");
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create UI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // Detection Bar
        var detBarGo = new GameObject("DetectionBar");
        detBarGo.transform.SetParent(canvasGo.transform, false);
        var detBarRect = detBarGo.AddComponent<RectTransform>();
        detBarRect.anchorMin = new Vector2(0.3f, 0.92f);
        detBarRect.anchorMax = new Vector2(0.7f, 0.96f);
        detBarRect.offsetMin = Vector2.zero;
        detBarRect.offsetMax = Vector2.zero;

        // Background
        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(detBarGo.transform, false);
        var bgRect = bgGo.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

        // Fill
        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(detBarGo.transform, false);
        var fillRect = fillGo.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
        fillImg.color = Color.green;
        fillImg.type = UnityEngine.UI.Image.Type.Filled;
        fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;

        var detBar = detBarGo.AddComponent<DetectionBarUI>();
        // Assign fill bar via reflection since field might be private
        var fillField = typeof(DetectionBarUI).GetField("fillBar", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (fillField != null) fillField.SetValue(detBar, fillImg);

        // Score Text
        var scoreGo = new GameObject("ScoreText");
        scoreGo.transform.SetParent(canvasGo.transform, false);
        var scoreRect = scoreGo.AddComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(0.02f, 0.9f);
        scoreRect.anchorMax = new Vector2(0.2f, 0.98f);
        scoreRect.offsetMin = Vector2.zero;
        scoreRect.offsetMax = Vector2.zero;
        var scoreTMP = scoreGo.AddComponent<TMPro.TextMeshProUGUI>();
        scoreTMP.text = "$0";
        scoreTMP.fontSize = 36;
        scoreTMP.color = Color.white;
        var scoreUI = scoreGo.AddComponent<ScoreUI>();
        var scoreField = typeof(ScoreUI).GetField("scoreText", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (scoreField != null) scoreField.SetValue(scoreUI, scoreTMP);

        // Steal Notification
        var notifGo = new GameObject("StealNotification");
        notifGo.transform.SetParent(canvasGo.transform, false);
        var notifRect = notifGo.AddComponent<RectTransform>();
        notifRect.anchorMin = new Vector2(0.3f, 0.45f);
        notifRect.anchorMax = new Vector2(0.7f, 0.55f);
        notifRect.offsetMin = Vector2.zero;
        notifRect.offsetMax = Vector2.zero;
        var cg = notifGo.AddComponent<CanvasGroup>();
        cg.alpha = 0;
        var notifTMP = notifGo.AddComponent<TMPro.TextMeshProUGUI>();
        notifTMP.text = "";
        notifTMP.fontSize = 28;
        notifTMP.alignment = TMPro.TextAlignmentOptions.Center;
        var stealNotif = notifGo.AddComponent<StealNotification>();
        var notifTextField = typeof(StealNotification).GetField("notificationText", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (notifTextField != null) notifTextField.SetValue(stealNotif, notifTMP);
        var cgField = typeof(StealNotification).GetField("canvasGroup", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (cgField != null) cgField.SetValue(stealNotif, cg);

        // Game Over Panel
        var goPanel = new GameObject("GameOverPanel");
        goPanel.transform.SetParent(canvasGo.transform, false);
        var goPanelRect = goPanel.AddComponent<RectTransform>();
        goPanelRect.anchorMin = Vector2.zero;
        goPanelRect.anchorMax = Vector2.one;
        goPanelRect.offsetMin = Vector2.zero;
        goPanelRect.offsetMax = Vector2.zero;
        var panelImg = goPanel.AddComponent<UnityEngine.UI.Image>();
        panelImg.color = new Color(0, 0, 0, 0.85f);
        goPanel.SetActive(false);

        var titleGo = new GameObject("TitleText");
        titleGo.transform.SetParent(goPanel.transform, false);
        var titleRect = titleGo.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.1f, 0.55f);
        titleRect.anchorMax = new Vector2(0.9f, 0.75f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        var titleTMP = titleGo.AddComponent<TMPro.TextMeshProUGUI>();
        titleTMP.text = "YOU'VE BEEN CAUGHT!";
        titleTMP.fontSize = 54;
        titleTMP.color = Color.red;
        titleTMP.alignment = TMPro.TextAlignmentOptions.Center;

        var finalScoreGo = new GameObject("FinalScoreText");
        finalScoreGo.transform.SetParent(goPanel.transform, false);
        var fsRect = finalScoreGo.AddComponent<RectTransform>();
        fsRect.anchorMin = new Vector2(0.2f, 0.4f);
        fsRect.anchorMax = new Vector2(0.8f, 0.55f);
        fsRect.offsetMin = Vector2.zero;
        fsRect.offsetMax = Vector2.zero;
        var fsTMP = finalScoreGo.AddComponent<TMPro.TextMeshProUGUI>();
        fsTMP.text = "Score: $0";
        fsTMP.fontSize = 36;
        fsTMP.color = Color.white;
        fsTMP.alignment = TMPro.TextAlignmentOptions.Center;

        // Reflection UI (moral dimension)
        var reflectGo = new GameObject("ReflectionUI");
        reflectGo.transform.SetParent(canvasGo.transform, false);
        reflectGo.AddComponent<ReflectionUI>();

        var gameOverUI = goPanel.AddComponent<GameOverUI>();
        var panelField = typeof(GameOverUI).GetField("gameOverPanel", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (panelField != null) panelField.SetValue(gameOverUI, goPanel);
        var titleField = typeof(GameOverUI).GetField("titleText", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (titleField != null) titleField.SetValue(gameOverUI, titleTMP);
        var fsField = typeof(GameOverUI).GetField("finalScoreText", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (fsField != null) fsField.SetValue(gameOverUI, fsTMP);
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

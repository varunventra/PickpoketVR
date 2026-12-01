using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual polish effects:
/// 1. Screen vignette that intensifies with detection level
/// 2. Particle burst on successful steal
/// 3. Cop siren flash (red/blue) when chasing
/// </summary>
public class VisualEffects : MonoBehaviour
{
    public static VisualEffects Instance { get; private set; }

    [Header("Vignette")]
    public Color vignetteColor = new Color(0.6f, 0f, 0f, 0.5f);
    public float vignetteMaxAlpha = 0.5f;

    [Header("Steal Particles")]
    public int particleCount = 12;
    public float particleLifetime = 0.8f;

    [Header("Cop Siren")]
    public float sirenFlashRate = 3f;

    // Runtime
    Image vignetteImage;
    Image sirenOverlay;
    float currentVignetteAlpha;
    ParticleSystem stealParticles;
    float sirenTimer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        BuildVignette();
        BuildSirenOverlay();
        BuildStealParticles();

        if (DetectionManager.Instance != null)
            DetectionManager.Instance.onDetectionChanged.AddListener(OnDetectionChanged);
    }

    void BuildVignette()
    {
        Canvas canvas = FindOverlayCanvas();
        if (canvas == null) return;

        var go = new GameObject("Vignette");
        go.transform.SetParent(canvas.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        vignetteImage = go.AddComponent<Image>();
        vignetteImage.color = new Color(vignetteColor.r, vignetteColor.g, vignetteColor.b, 0f);
        vignetteImage.raycastTarget = false;

        // Use a radial gradient texture (or fake it with sprite)
        // For now, use a solid overlay that simulates vignette via transparency
        var tex = new Texture2D(256, 256);
        for (int y = 0; y < 256; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                float dx = (x - 128f) / 128f;
                float dy = (y - 128f) / 128f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((dist - 0.4f) / 0.6f);
                alpha *= alpha; // quadratic falloff
                tex.SetPixel(x, y, new Color(0, 0, 0, alpha));
            }
        }
        tex.Apply();
        vignetteImage.sprite = Sprite.Create(tex, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));
        vignetteImage.type = Image.Type.Simple;

        // Start invisible — set behind other UI
        go.transform.SetAsFirstSibling();
    }

    void BuildSirenOverlay()
    {
        Canvas canvas = FindOverlayCanvas();
        if (canvas == null) return;

        var go = new GameObject("SirenOverlay");
        go.transform.SetParent(canvas.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        sirenOverlay = go.AddComponent<Image>();
        sirenOverlay.color = new Color(1f, 0f, 0f, 0f);
        sirenOverlay.raycastTarget = false;
        go.transform.SetAsFirstSibling();
    }

    void BuildStealParticles()
    {
        var go = new GameObject("StealParticles");
        go.transform.SetParent(transform);

        stealParticles = go.AddComponent<ParticleSystem>();
        var main = stealParticles.main;
        main.loop = false;
        main.startLifetime = particleLifetime;
        main.startSpeed = 2f;
        main.startSize = 0.03f;
        main.maxParticles = 50;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.4f, 0.9f, 0.3f), new Color(1f, 0.84f, 0f));
        main.gravityModifier = 0.5f;

        var emission = stealParticles.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, particleCount)
        });

        var shape = stealParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

        var sizeOverLife = stealParticles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));

        // URP particle shader (the old built-in "Particles/Standard Unlit" doesn't exist in URP
        // and is null in builds). Must be listed in Graphics > Always Included Shaders.
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                  ?? Shader.Find("Universal Render Pipeline/Unlit")
                  ?? Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            renderer.material = new Material(shader);
            renderer.material.color = Color.white;
        }
        else Debug.LogWarning("[VisualEffects] No particle shader found — steal particles use default material");

        stealParticles.Stop();
    }

    void OnDetectionChanged(float level)
    {
        float norm = level / (DetectionManager.Instance != null ? DetectionManager.Instance.gameOverThreshold : 100f);
        currentVignetteAlpha = norm * vignetteMaxAlpha;
    }

    void Update()
    {
        UpdateVignette();
        UpdateSiren();
    }

    void UpdateVignette()
    {
        if (vignetteImage == null) return;
        var c = vignetteImage.color;
        c.a = Mathf.Lerp(c.a, currentVignetteAlpha, 5f * Time.deltaTime);
        // Tint shifts from dark to red as detection rises
        c.r = Mathf.Lerp(0f, vignetteColor.r, currentVignetteAlpha / Mathf.Max(vignetteMaxAlpha, 0.01f));
        vignetteImage.color = c;
    }

    void UpdateSiren()
    {
        if (sirenOverlay == null) return;

        bool anyChasing = false;
        foreach (var cop in FindObjectsByType<CopAI>(FindObjectsSortMode.None))
        {
            if (cop.state == CopAI.CopState.Chasing)
            {
                anyChasing = true;
                break;
            }
        }

        if (anyChasing)
        {
            sirenTimer += Time.deltaTime * sirenFlashRate;
            float flash = (Mathf.Sin(sirenTimer * Mathf.PI * 2f) + 1f) * 0.5f;
            // Alternate red/blue
            Color sirenColor = flash > 0.5f
                ? new Color(1f, 0f, 0f, 0.15f * flash)
                : new Color(0f, 0f, 1f, 0.15f * (1f - flash));
            sirenOverlay.color = sirenColor;
        }
        else
        {
            sirenTimer = 0f;
            sirenOverlay.color = Color.Lerp(sirenOverlay.color, new Color(0, 0, 0, 0), 5f * Time.deltaTime);
        }
    }

    /// <summary>
    /// Play steal success particle burst at the given world position.
    /// </summary>
    public void PlayStealEffect(Vector3 worldPos)
    {
        if (stealParticles == null) return;
        stealParticles.transform.position = worldPos;
        stealParticles.Play();
    }

    Canvas FindOverlayCanvas()
    {
        var uiRoot = GameObject.Find("--- UI ---");
        if (uiRoot != null)
        {
            var c = uiRoot.GetComponent<Canvas>();
            if (c != null) return c;
        }
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.renderMode == RenderMode.ScreenSpaceOverlay) return c;
        return null;
    }

    void OnDestroy()
    {
        if (DetectionManager.Instance != null)
            DetectionManager.Instance.onDetectionChanged.RemoveListener(OnDetectionChanged);
    }
}

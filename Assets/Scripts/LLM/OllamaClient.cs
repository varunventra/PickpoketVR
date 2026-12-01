using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Text;

/// <summary>
/// HTTP client for local Ollama REST API (localhost:11434).
/// Uses small models (Llama 3.1 8B / Mistral 7B) for NPC dialogue generation.
/// Falls back gracefully to DialogueBank when Ollama is unavailable.
/// </summary>
public class OllamaClient : MonoBehaviour
{
    public static OllamaClient Instance { get; private set; }

    [Header("Connection")]
    public string host = "http://localhost:11434";
    public string model = "llama3.1:8b";
    public float timeoutSeconds = 5f;

    [Header("Mode")]
    public bool useLiveLLM = true;

    bool ollamaAvailable;
    bool checkedAvailability;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (useLiveLLM)
            StartCoroutine(CheckOllamaAvailability());
    }

    IEnumerator CheckOllamaAvailability()
    {
        // Wait 3 seconds before checking — don't slow down play mode entry
        yield return new WaitForSeconds(3f);

        using var req = UnityWebRequest.Get($"{host}/api/tags");
        req.timeout = (int)timeoutSeconds;
        yield return req.SendWebRequest();

        ollamaAvailable = req.result == UnityWebRequest.Result.Success;
        checkedAvailability = true;

        if (ollamaAvailable)
            Debug.Log($"[OllamaClient] Connected — model: {model}");
        else
            Debug.Log("[OllamaClient] Not available — using DialogueBank fallback");
    }

    /// <summary>
    /// Whether live LLM is enabled and Ollama is reachable.
    /// </summary>
    public bool IsAvailable => useLiveLLM && checkedAvailability && ollamaAvailable;

    /// <summary>
    /// Generate a dialogue line for an NPC. Calls onResult with the generated text,
    /// or null if generation fails (caller should fall back to DialogueBank).
    /// </summary>
    public void GenerateDialogue(string npcName, string occupation, string temperament,
        string backstory, string situation, Action<string> onResult, string possessions = null)
    {
        if (!IsAvailable)
        {
            onResult?.Invoke(null);
            return;
        }

        StartCoroutine(GenerateCoroutine(npcName, occupation, temperament, backstory, situation, possessions, onResult));
    }

    IEnumerator GenerateCoroutine(string npcName, string occupation, string temperament,
        string backstory, string situation, string possessions, Action<string> onResult)
    {
        // Keep overheard lines honest: the NPC may only allude to things it really carries
        string itemsRule = possessions == null ? "" :
            $" On you right now: {possessions}. If you mention belongings, only these, and only " +
            "indirectly (a gesture or feeling, never the item's price). Never mention items not on that list.";
        string systemPrompt = $"You are {npcName}, a {occupation} who is {temperament}. " +
            $"Background: {backstory}. " +
            "You are on a city street. Speak ONE short sentence aloud — a thought, comment, " +
            "or remark to a passerby. Stay in character. No quotation marks. No narration. " +
            "Keep it under 15 words." + itemsRule;

        string userPrompt = $"You are currently: {situation}. Say something aloud.";

        string json = JsonUtility.ToJson(new OllamaRequest
        {
            model = model,
            prompt = userPrompt,
            system = systemPrompt,
            stream = false
        });

        using var req = new UnityWebRequest($"{host}/api/generate", "POST");
        byte[] body = Encoding.UTF8.GetBytes(json);
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = (int)timeoutSeconds;

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            var response = JsonUtility.FromJson<OllamaResponse>(req.downloadHandler.text);
            string line = response?.response?.Trim();
            if (!string.IsNullOrEmpty(line))
            {
                line = line.Trim('"', '\u201C', '\u201D', '\'');
                if (line.Length > 100) line = line.Substring(0, 100) + "...";
            }
            onResult?.Invoke(string.IsNullOrEmpty(line) ? null : line);
        }
        else
        {
            Debug.LogWarning($"[OllamaClient] Request failed: {req.error}");
            onResult?.Invoke(null);
        }
    }

    [Serializable]
    class OllamaRequest
    {
        public string model;
        public string prompt;
        public string system;
        public bool stream;
    }

    [Serializable]
    class OllamaResponse
    {
        public string response;
    }
}

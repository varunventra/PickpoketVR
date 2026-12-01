using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Loads and serves pre-generated dialogue lines from DialogueBank.json.
/// Lines are organized by temperament × situation.
/// </summary>
public static class DialogueBank
{
    static DialogueBankData data;
    static bool loaded;

    [System.Serializable]
    class DialogueBankData
    {
        public Dictionary<string, Dictionary<string, string[]>> dialogues;
        public Dictionary<string, string[]> vulnerability_cues;
    }

    // Unity's JsonUtility doesn't support Dictionary, so we parse manually
    static Dictionary<string, Dictionary<string, string[]>> dialogueCache;
    static Dictionary<string, string[]> cueCache;

    public static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        var json = Resources.Load<TextAsset>("DialogueBank");
        if (json == null)
        {
            Debug.LogWarning("DialogueBank.json not found in Resources!");
            dialogueCache = new Dictionary<string, Dictionary<string, string[]>>();
            cueCache = new Dictionary<string, string[]>();
            return;
        }

        // Parse using SimpleJSON-style manual parsing since JsonUtility doesn't do nested dicts
        ParseDialogueBank(json.text);
    }

    static void ParseDialogueBank(string jsonText)
    {
        dialogueCache = new Dictionary<string, Dictionary<string, string[]>>();
        cueCache = new Dictionary<string, string[]>();

        // Use a simple JSON object parser
        var root = JsonParser.Parse(jsonText);
        if (root == null) return;

        var dialogues = root.GetObject("dialogues");
        if (dialogues != null)
        {
            foreach (var temperament in dialogues.Keys)
            {
                var situations = dialogues.GetObject(temperament);
                if (situations == null) continue;

                dialogueCache[temperament] = new Dictionary<string, string[]>();
                foreach (var situation in situations.Keys)
                {
                    var lines = situations.GetArray(situation);
                    if (lines != null)
                        dialogueCache[temperament][situation] = lines;
                }
            }
        }

        var cues = root.GetObject("vulnerability_cues");
        if (cues != null)
        {
            foreach (var level in cues.Keys)
            {
                var lines = cues.GetArray(level);
                if (lines != null)
                    cueCache[level] = lines;
            }
        }
    }

    /// <summary>
    /// Get a random dialogue line for the given temperament and situation.
    /// Falls back to "idle" if the situation doesn't exist, then to any available line.
    /// </summary>
    public static string GetLine(string temperament, string situation)
    {
        EnsureLoaded();

        if (dialogueCache.TryGetValue(temperament, out var situations))
        {
            if (situations.TryGetValue(situation, out var lines) && lines.Length > 0)
                return lines[Random.Range(0, lines.Length)];

            // Fallback to idle
            if (situations.TryGetValue("idle", out var idle) && idle.Length > 0)
                return idle[Random.Range(0, idle.Length)];

            // Fallback to any
            foreach (var pair in situations)
                if (pair.Value.Length > 0)
                    return pair.Value[Random.Range(0, pair.Value.Length)];
        }

        return null;
    }

    /// <summary>All lines for a temperament × situation (no fallback). Empty if none.</summary>
    public static string[] GetLines(string temperament, string situation)
    {
        EnsureLoaded();
        if (temperament != null && dialogueCache.TryGetValue(temperament, out var situations)
            && situations.TryGetValue(situation, out var lines))
            return lines;
        return new string[0];
    }

    /// <summary>
    /// Get a vulnerability cue based on vulnerability level.
    /// </summary>
    public static string GetVulnerabilityCue(float vulnerability)
    {
        EnsureLoaded();

        string level = vulnerability > 0.6f ? "high" : vulnerability > 0.3f ? "medium" : "low";
        if (cueCache.TryGetValue(level, out var cues) && cues.Length > 0)
            return cues[Random.Range(0, cues.Length)];

        return null;
    }

    /// <summary>
    /// Get available situations for a temperament.
    /// </summary>
    public static string[] GetSituations(string temperament)
    {
        EnsureLoaded();

        if (dialogueCache.TryGetValue(temperament, out var situations))
        {
            var keys = new string[situations.Count];
            situations.Keys.CopyTo(keys, 0);
            return keys;
        }
        return new string[0];
    }
}

/// <summary>
/// Minimal JSON parser for nested objects/arrays of strings.
/// Only supports the structure used by DialogueBank.json.
/// </summary>
public class JsonParser
{
    Dictionary<string, object> dict;
    int pos;
    string json;

    JsonParser(string text)
    {
        json = text;
        pos = 0;
    }

    public static JsonParser Parse(string text)
    {
        var parser = new JsonParser(text);
        parser.dict = parser.ParseObject();
        return parser;
    }

    public JsonParser GetObject(string key)
    {
        if (dict != null && dict.TryGetValue(key, out var val) && val is Dictionary<string, object> d)
        {
            var p = new JsonParser("");
            p.dict = d;
            return p;
        }
        return null;
    }

    public string[] GetArray(string key)
    {
        if (dict != null && dict.TryGetValue(key, out var val) && val is List<string> list)
            return list.ToArray();
        return null;
    }

    public IEnumerable<string> Keys => dict?.Keys ?? (IEnumerable<string>)new string[0];

    void SkipWhitespace()
    {
        while (pos < json.Length && char.IsWhiteSpace(json[pos])) pos++;
    }

    Dictionary<string, object> ParseObject()
    {
        var result = new Dictionary<string, object>();
        SkipWhitespace();
        if (pos >= json.Length || json[pos] != '{') return result;
        pos++; // skip {

        while (pos < json.Length)
        {
            SkipWhitespace();
            if (json[pos] == '}') { pos++; break; }
            if (json[pos] == ',') { pos++; continue; }

            string key = ParseString();
            SkipWhitespace();
            if (pos < json.Length && json[pos] == ':') pos++;
            SkipWhitespace();

            if (json[pos] == '{')
                result[key] = ParseObject();
            else if (json[pos] == '[')
                result[key] = ParseStringArray();
            else if (json[pos] == '"')
                result[key] = ParseString();
            else
                SkipValue();
        }
        return result;
    }

    List<string> ParseStringArray()
    {
        var result = new List<string>();
        pos++; // skip [
        while (pos < json.Length)
        {
            SkipWhitespace();
            if (json[pos] == ']') { pos++; break; }
            if (json[pos] == ',') { pos++; continue; }
            if (json[pos] == '"')
                result.Add(ParseString());
            else
                SkipValue();
        }
        return result;
    }

    string ParseString()
    {
        if (json[pos] != '"') return "";
        pos++; // skip opening quote
        int start = pos;
        var sb = new System.Text.StringBuilder();
        while (pos < json.Length && json[pos] != '"')
        {
            if (json[pos] == '\\' && pos + 1 < json.Length)
            {
                pos++;
                switch (json[pos])
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    default: sb.Append(json[pos]); break;
                }
            }
            else
            {
                sb.Append(json[pos]);
            }
            pos++;
        }
        if (pos < json.Length) pos++; // skip closing quote
        return sb.ToString();
    }

    void SkipValue()
    {
        // Skip non-string, non-object, non-array values
        while (pos < json.Length && json[pos] != ',' && json[pos] != '}' && json[pos] != ']')
            pos++;
    }
}

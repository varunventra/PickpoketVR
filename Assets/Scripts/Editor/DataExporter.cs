using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;
using System.Collections.Generic;

/// <summary>
/// Editor tool to view and export behavioral data logs.
/// Menu: PickpoketVR > Data Export
/// </summary>
public class DataExporter : EditorWindow
{
    Vector2 scrollPos;
    string[] logFiles = new string[0];
    string[] summaryFiles = new string[0];
    string selectedContent = "";
    string selectedFile = "";

    [MenuItem("PickpoketVR/Data Export")]
    static void Open()
    {
        GetWindow<DataExporter>("Data Export");
    }

    void OnEnable()
    {
        RefreshFiles();
    }

    void RefreshFiles()
    {
        string logsDir = Path.Combine(Application.persistentDataPath, "Logs");
        if (!Directory.Exists(logsDir))
        {
            logFiles = new string[0];
            summaryFiles = new string[0];
            return;
        }

        logFiles = Directory.GetFiles(logsDir, "session_*.jsonl");
        summaryFiles = Directory.GetFiles(logsDir, "summary_*.json");
        System.Array.Sort(logFiles);
        System.Array.Sort(summaryFiles);
        System.Array.Reverse(logFiles);
        System.Array.Reverse(summaryFiles);
    }

    void OnGUI()
    {
        GUILayout.Label("Behavioral Data Logs", EditorStyles.boldLabel);
        GUILayout.Label($"Log directory: {Path.Combine(Application.persistentDataPath, "Logs")}");

        if (GUILayout.Button("Refresh"))
            RefreshFiles();

        EditorGUILayout.Space();

        // Summaries
        GUILayout.Label($"Session Summaries ({summaryFiles.Length})", EditorStyles.boldLabel);
        foreach (var f in summaryFiles)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(Path.GetFileName(f), GUILayout.Width(250)))
            {
                selectedFile = f;
                selectedContent = File.ReadAllText(f);
            }
            if (GUILayout.Button("Export CSV", GUILayout.Width(100)))
                ExportSummaryCSV(f);
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space();

        // Event logs
        GUILayout.Label($"Event Logs ({logFiles.Length})", EditorStyles.boldLabel);
        foreach (var f in logFiles)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(Path.GetFileName(f), GUILayout.Width(250)))
            {
                selectedFile = f;
                selectedContent = File.ReadAllText(f);
            }
            if (GUILayout.Button("Export CSV", GUILayout.Width(100)))
                ExportEventCSV(f);
            EditorGUILayout.EndHorizontal();
        }

        // Preview
        if (!string.IsNullOrEmpty(selectedContent))
        {
            EditorGUILayout.Space();
            GUILayout.Label($"Preview: {Path.GetFileName(selectedFile)}", EditorStyles.boldLabel);
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(300));
            EditorGUILayout.TextArea(selectedContent, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
    }

    void ExportSummaryCSV(string jsonPath)
    {
        string csvPath = Path.ChangeExtension(jsonPath, ".csv");
        string json = File.ReadAllText(jsonPath);

        // Simple key-value JSON to CSV
        var sb = new StringBuilder();
        var lines = json.Split('\n');
        var headers = new List<string>();
        var values = new List<string>();

        foreach (var line in lines)
        {
            string trimmed = line.Trim().TrimEnd(',');
            if (trimmed.Contains(":"))
            {
                int colon = trimmed.IndexOf(':');
                string key = trimmed.Substring(0, colon).Trim().Trim('"');
                string val = trimmed.Substring(colon + 1).Trim().Trim('"');
                headers.Add(key);
                values.Add(val);
            }
        }

        sb.AppendLine(string.Join(",", headers));
        sb.AppendLine(string.Join(",", values));
        File.WriteAllText(csvPath, sb.ToString());
        Debug.Log($"Exported CSV to {csvPath}");
        EditorUtility.RevealInFinder(csvPath);
    }

    void ExportEventCSV(string jsonlPath)
    {
        string csvPath = Path.ChangeExtension(jsonlPath, ".csv");
        var lines = File.ReadAllLines(jsonlPath);
        var sb = new StringBuilder();
        sb.AppendLine("timestamp,event,data");

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            // Extract t and event from the JSONL line
            string t = ExtractJsonValue(line, "t");
            string evt = ExtractJsonValue(line, "event");
            // Everything else is data
            string escaped = line.Replace("\"", "\"\"");
            sb.AppendLine($"{t},{evt},\"{escaped}\"");
        }

        File.WriteAllText(csvPath, sb.ToString());
        Debug.Log($"Exported CSV to {csvPath}");
        EditorUtility.RevealInFinder(csvPath);
    }

    static string ExtractJsonValue(string json, string key)
    {
        string search = $"\"{key}\":";
        int idx = json.IndexOf(search);
        if (idx < 0) return "";
        int start = idx + search.Length;
        // Skip whitespace
        while (start < json.Length && json[start] == ' ') start++;
        if (start >= json.Length) return "";

        if (json[start] == '"')
        {
            int end = json.IndexOf('"', start + 1);
            return end > start ? json.Substring(start + 1, end - start - 1) : "";
        }
        else
        {
            int end = start;
            while (end < json.Length && json[end] != ',' && json[end] != '}') end++;
            return json.Substring(start, end - start);
        }
    }
}

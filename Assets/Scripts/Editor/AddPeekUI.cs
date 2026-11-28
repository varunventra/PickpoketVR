using UnityEngine;
using UnityEditor;

public static class AddPeekUI
{
    [MenuItem("PickpoketVR/Add PocketPeekUI to Scene")]
    public static void Add()
    {
        var managers = GameObject.Find("--- Managers ---");
        Transform parent = managers != null ? managers.transform : null;
        int added = 0;

        if (Object.FindAnyObjectByType<PocketPeekUI>() == null)
        {
            var go = new GameObject("PocketPeekUI");
            if (parent != null) go.transform.SetParent(parent);
            go.AddComponent<PocketPeekUI>();
            Undo.RegisterCreatedObjectUndo(go, "Add PocketPeekUI");
            added++;
        }

        if (Object.FindAnyObjectByType<PickpocketTimingUI>() == null)
        {
            var go = new GameObject("PickpocketTimingUI");
            if (parent != null) go.transform.SetParent(parent);
            go.AddComponent<PickpocketTimingUI>();
            Undo.RegisterCreatedObjectUndo(go, "Add PickpocketTimingUI");
            added++;
        }

        EditorUtility.DisplayDialog("PickpoketVR",
            added > 0 ? $"Added {added} UI component(s) to scene!" : "All UI components already exist.",
            "OK");
    }
}

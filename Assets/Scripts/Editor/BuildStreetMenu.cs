using UnityEditor;
using UnityEngine;

public static class BuildStreetMenu
{
    [MenuItem("PickpoketVR/Build Street")]
    static void BuildStreet()
    {
        var sb = Object.FindFirstObjectByType<StreetBuilder>();
        if (sb == null)
        {
            Debug.LogError("No StreetBuilder in scene!");
            return;
        }
        Undo.RegisterFullObjectHierarchyUndo(sb.gameObject, "Build Street");
        sb.Build();
        EditorUtility.SetDirty(sb.gameObject);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sb.gameObject.scene);
        Debug.Log("[StreetBuilder] Street built! Save the scene to keep it.");
    }
}

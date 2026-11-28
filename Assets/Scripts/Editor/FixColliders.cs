using UnityEngine;
using UnityEditor;

public static class FixColliders
{
    [MenuItem("PickpoketVR/Fix Hand + Pocket Collider Sizes")]
    public static void Fix()
    {
        int fixed_count = 0;

        // Fix hand colliders on XR Origin
        var xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin != null)
        {
            var leftHand = xrOrigin.transform.Find("Camera Offset/Left Hand Controller");
            var rightHand = xrOrigin.transform.Find("Camera Offset/Right Hand Controller");

            if (leftHand != null)
            {
                var col = leftHand.GetComponent<SphereCollider>();
                if (col != null) { col.radius = 0.15f; fixed_count++; }
            }
            if (rightHand != null)
            {
                var col = rightHand.GetComponent<SphereCollider>();
                if (col != null) { col.radius = 0.15f; fixed_count++; }
            }
        }

        // Fix all pocket zones in prefabs
        var pocketZones = GameObject.FindGameObjectsWithTag("PocketZone");
        foreach (var pz in pocketZones)
        {
            var col = pz.GetComponent<SphereCollider>();
            if (col != null && col.radius < 0.5f)
            {
                col.radius = 0.6f;
                pz.transform.localPosition = new Vector3(0, 0.85f, -0.35f);
                fixed_count++;
            }
        }

        // Also fix pocket zones in prefab assets
        for (int i = 0; i < 8; i++)
        {
            string path = $"Assets/Prefabs/Pedestrian_{i}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            var pz = prefab.transform.Find("PocketZone");
            if (pz != null)
            {
                var col = pz.GetComponent<SphereCollider>();
                if (col != null && col.radius < 0.5f)
                {
                    col.radius = 0.6f;
                    pz.localPosition = new Vector3(0, 0.85f, -0.35f);
                    EditorUtility.SetDirty(prefab);
                    fixed_count++;
                }
            }
        }

        // Main Pedestrian.prefab
        var mainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pedestrian.prefab");
        if (mainPrefab != null)
        {
            var pz = mainPrefab.transform.Find("PocketZone");
            if (pz != null)
            {
                var col = pz.GetComponent<SphereCollider>();
                if (col != null && col.radius < 0.5f)
                {
                    col.radius = 0.6f;
                    pz.localPosition = new Vector3(0, 0.85f, -0.35f);
                    EditorUtility.SetDirty(mainPrefab);
                    fixed_count++;
                }
            }
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("PickpoketVR",
            $"Fixed {fixed_count} colliders!\n\nHand radius: 0.15\nPocket zone radius: 0.6\n\nRestart Play mode to test.", "OK");
    }
}

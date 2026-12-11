
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class PizzeriaColliderSetup
{
    [MenuItem("Tools/Pizzeria/Setup Colliders")]
    public static void SetupColliders()
    {
        GameObject root = Selection.activeGameObject;

        if (root == null || !root.scene.IsValid())
        {
            Debug.LogError("Select an imported Pizzeria assembly in the Hierarchy.");
            return;
        }

        int collidersAdded = 0;
        int renderersHidden = 0;
        int groupsEnabled = 0;
        int skipped = 0;

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            GameObject obj = child.gameObject;

            // Find disabled collision reference groups.
            if (obj.name.Contains("CollisionReferences") && !obj.activeSelf)
            {
                Undo.RecordObject(obj, "Enable Collision References");
                obj.SetActive(true);
                groupsEnabled++;
            }

            if (!obj.name.StartsWith("UCX_"))
                continue;

            // Enable collision objects.
            if (!obj.activeSelf)
            {
                Undo.RecordObject(obj, "Enable Collider Object");
                obj.SetActive(true);
            }

            // Hide collision reference geometry.
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();

            if (renderer != null && renderer.enabled)
            {
                Undo.RecordObject(renderer, "Hide Collider Mesh");
                renderer.enabled = false;
                renderersHidden++;
            }

            MeshFilter filter = obj.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null)
            {
                skipped++;
                continue;
            }

            // Avoid duplicate colliders.
            if (obj.GetComponent<Collider>() != null)
                continue;

            MeshCollider collider = Undo.AddComponent<MeshCollider>(obj);

            collider.sharedMesh = filter.sharedMesh;
            collider.convex = false;
            collider.isTrigger = false;

            collidersAdded++;
        }

        EditorSceneManager.MarkSceneDirty(root.scene);

        Debug.Log(
            "Pizzeria collision setup complete! " +
            "Colliders added: " + collidersAdded +
            ", Renderers hidden: " + renderersHidden +
            ", Groups enabled: " + groupsEnabled +
            ", Skipped: " + skipped
        );
    }
}
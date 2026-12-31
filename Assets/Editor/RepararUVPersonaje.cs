using UnityEditor;
using UnityEngine;

// Repara el UV del personaje base: el FBX trae UV degenerado en brazos
// y piernas. Proyecta de frente (x = horizontal, altura = vertical),
// estilo FIFA clasico, y guarda una copia de la malla como asset.
public static class RepararUVPersonaje
{
    [MenuItem("ZonaMuerta/Reparar UV Personaje Seleccionado")]
    public static void Reparar()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) { Debug.LogWarning("Selecciona RobertSmith en Hierarchy."); return; }
        SkinnedMeshRenderer smr = root.GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr == null || smr.sharedMesh == null) { Debug.LogWarning("Sin SkinnedMeshRenderer."); return; }

        Mesh mesh = Object.Instantiate(smr.sharedMesh);
        mesh.name = "RobertSmithMesh";
        Vector3[] verts = mesh.vertices;
        Bounds b = mesh.bounds;
        Vector2[] uv = new Vector2[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            float u = Mathf.InverseLerp(b.min.x, b.max.x, verts[i].x);
            float v = Mathf.InverseLerp(b.min.y, b.max.y, verts[i].y);
            // Si el modelo viene con Z como altura, usa Z.
            if (b.size.z > b.size.y)
                v = Mathf.InverseLerp(b.min.z, b.max.z, verts[i].z);
            uv[i] = new Vector2(u, v);
        }
        mesh.uv = uv;
        mesh.RecalculateBounds();

        string path = "Assets/Models/Personajes/RobertSmithMesh.asset";
        AssetDatabase.CreateAsset(mesh, path);
        smr.sharedMesh = mesh;
        EditorUtility.SetDirty(smr);
        AssetDatabase.SaveAssets();
        Debug.Log("UV reparado y malla guardada en " + path);
    }
}

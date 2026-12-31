using UnityEditor;
using UnityEngine;

// Baja las texturas pesadas de casas y edificios a 1024 y compresion
// normal, para que el juego pese menos en navegador y corra mejor.
public static class OptimizarTexturas
{
    [MenuItem("ZonaMuerta/Optimizar Texturas Casas y Edificios")]
    public static void Optimizar()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D",
            new[] { "Assets/Models/Casas", "Assets/Models/Edificios" });
        int changed = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer =
                AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (importer.maxTextureSize <= 1024 &&
                importer.textureCompression == TextureImporterCompression.Compressed)
                continue;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            changed++;
        }
        Debug.Log("Texturas optimizadas: " + changed + " de " + guids.Length);
    }
}

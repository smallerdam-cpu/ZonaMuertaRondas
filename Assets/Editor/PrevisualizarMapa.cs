using System.IO;
using UnityEditor;
using UnityEngine;

// Herramienta de editor: ver el mapa sin Play y capturar su imagen
// para la tarjeta Pueblo del menu. No entra al juego compilado.
public static class PrevisualizarMapa
{
    [MenuItem("ZonaMuerta/Previsualizar Mapa")]
    private static void Preview()
    {
        MapBootstrap map = Object.FindObjectOfType<MapBootstrap>();
        if (map == null)
        {
            Debug.LogError("Abre la escena Juego primero.");
            return;
        }
        map.BuildPreview();
        SceneView.lastActiveSceneView.FrameSelected();
    }

    [MenuItem("ZonaMuerta/Borrar Vista Previa del Mapa")]
    private static void Clear()
    {
        MapBootstrap map = Object.FindObjectOfType<MapBootstrap>();
        if (map != null) map.ClearPreview();
    }

    [MenuItem("ZonaMuerta/Capturar Mapa Pueblo")]
    private static void Capture()
    {
        MapBootstrap map = Object.FindObjectOfType<MapBootstrap>();
        if (map == null)
        {
            Debug.LogError("Abre la escena Juego primero.");
            return;
        }
        map.BuildPreview();

        GameObject camObject = new GameObject("CamaraCaptura");
        Camera cam = camObject.AddComponent<Camera>();
        camObject.transform.position = new Vector3(52f, 58f, -52f);
        camObject.transform.LookAt(new Vector3(0f, 0f, 0f));
        cam.farClipPlane = 300f;

        // Sin niebla y con mas luz solo para la captura.
        bool fogWasOn = RenderSettings.fog;
        Color ambientWas = RenderSettings.ambientLight;
        RenderSettings.fog = false;
        RenderSettings.ambientLight = new Color(0.45f, 0.48f, 0.55f);

        RenderTexture rt = new RenderTexture(1024, 576, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        Texture2D image = new Texture2D(1024, 576, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1024, 576), 0, 0);
        image.Apply();
        RenderTexture.active = null;

        string folder = "Assets/Resources/Mapas";
        Directory.CreateDirectory(folder);
        // Borrar la captura anterior para poder reemplazarla.
        if (File.Exists(folder + "/pueblo.png"))
            AssetDatabase.DeleteAsset(folder + "/pueblo.png");
        File.WriteAllBytes(folder + "/pueblo.png", image.EncodeToPNG());
        AssetDatabase.Refresh();

        RenderSettings.fog = fogWasOn;
        RenderSettings.ambientLight = ambientWas;
        Object.DestroyImmediate(camObject);
        map.ClearPreview();
        Debug.Log("Mapa capturado en Assets/Resources/Mapas/pueblo.png");
    }
}

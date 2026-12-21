using UnityEngine;

// Escala toda la interfaz OnGUI segun la altura de pantalla.
// Disenada para 720p: en Full HD todo crece 1.5 veces y las
// letras dejan de verse chiquitas. Cada OnGUI llama Apply primero
// y usa UiScale.Width/Height en vez de Screen.width/height.
public static class UiScale
{
    // Factor de escala actual segun la resolucion.
    public static float Scale
    {
        get { return Mathf.Max(0.5f, Screen.height / 720f); }
    }

    // Ancho util en coordenadas de interfaz ya escaladas.
    public static float Width
    {
        get { return Screen.width / Scale; }
    }

    // Alto util en coordenadas de interfaz ya escaladas.
    public static float Height
    {
        get { return Screen.height / Scale; }
    }

    // Aplica la escala a lo que se dibuje despues en este OnGUI.
    public static void Apply()
    {
        float scale = Scale;
        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
    }
}

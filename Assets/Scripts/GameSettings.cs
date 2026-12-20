using UnityEngine;

// Ajustes guardados entre sesiones: volumen y sensibilidad.
// Los usan el menu principal y la pausa dentro del juego.
public static class GameSettings
{
    private const string VolumeKey = "ZonaMuerta_Volumen";
    private const string SensitivityKey = "ZonaMuerta_Sensibilidad";

    // Volumen general de 0 a 1.
    public static float Volume
    {
        get { return PlayerPrefs.GetFloat(VolumeKey, 0.8f); }
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyVolume();
        }
    }

    // Sensibilidad del mouse.
    public static float Sensitivity
    {
        get { return PlayerPrefs.GetFloat(SensitivityKey, 2f); }
        set
        {
            PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.5f, 5f));
            PlayerPrefs.Save();
        }
    }

    // Aplica el volumen guardado al audio general.
    public static void ApplyVolume()
    {
        AudioListener.volume = Volume;
    }
}

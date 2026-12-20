using UnityEngine;
using UnityEngine.SceneManagement;

// Menu principal del juego en la escena Menu.
// Jugar, ajustes de volumen y sensibilidad, controles y salir.
// Va en un GameObject vacio llamado "MenuPrincipal".
public class MainMenuController : MonoBehaviour
{
    private bool showSettings; // True si se ven los ajustes.
    private bool showControls; // True si se ven los controles.

    // Prepara fondo oscuro, cursor libre y volumen guardado.
    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettings.ApplyVolume();

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.05f, 0.07f, 0.06f);
        }
    }

    // Dibuja titulo, botones y paneles del menu.
    private void OnGUI()
    {
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 54;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(0.55f, 0.95f, 0.45f);

        GUI.Label(
            new Rect(0f, Screen.height * 0.12f, Screen.width, 70f),
            "ZONA MUERTA: RONDAS",
            titleStyle);

        GUIStyle subtitleStyle = new GUIStyle(GUI.skin.label);
        subtitleStyle.fontSize = 19;
        subtitleStyle.alignment = TextAnchor.MiddleCenter;
        subtitleStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(0f, Screen.height * 0.12f + 72f, Screen.width, 30f),
            "Sobrevive a la horda. Compra en la maquina. Aguanta al Jefe.",
            subtitleStyle);

        float buttonWidth = 320f;
        float buttonHeight = 52f;
        float x = (Screen.width - buttonWidth) * 0.5f;
        float y = Screen.height * 0.36f;
        float gap = 14f;

        if (showSettings)
        {
            DrawSettings(x, y, buttonWidth);
            return;
        }

        if (showControls)
        {
            DrawControls(x, y, buttonWidth);
            return;
        }

        if (GUI.Button(new Rect(x, y, buttonWidth, buttonHeight), "JUGAR"))
        {
            SceneManager.LoadScene("Juego");
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(x, y, buttonWidth, buttonHeight), "AJUSTES"))
        {
            showSettings = true;
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(x, y, buttonWidth, buttonHeight), "CONTROLES"))
        {
            showControls = true;
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(x, y, buttonWidth, buttonHeight), "SALIR"))
        {
            Application.Quit();
        }
    }

    // Panel de volumen y sensibilidad con sliders.
    private void DrawSettings(float x, float y, float width)
    {
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 20;
        labelStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(x, y, width, 28f),
            "Volumen: " + Mathf.RoundToInt(GameSettings.Volume * 100f) + "%",
            labelStyle);
        y += 34f;

        float newVolume = GUI.HorizontalSlider(
            new Rect(x, y, width, 24f), GameSettings.Volume, 0f, 1f);
        if (!Mathf.Approximately(newVolume, GameSettings.Volume))
        {
            GameSettings.Volume = newVolume;
        }
        y += 48f;

        GUI.Label(new Rect(x, y, width, 28f),
            "Sensibilidad: " + GameSettings.Sensitivity.ToString("0.0"),
            labelStyle);
        y += 34f;

        float newSensitivity = GUI.HorizontalSlider(
            new Rect(x, y, width, 24f), GameSettings.Sensitivity, 0.5f, 5f);
        if (!Mathf.Approximately(newSensitivity, GameSettings.Sensitivity))
        {
            GameSettings.Sensitivity = newSensitivity;
        }
        y += 64f;

        if (GUI.Button(new Rect(x, y, width, 52f), "VOLVER"))
        {
            showSettings = false;
        }
    }

    // Panel con la lista de controles.
    private void DrawControls(float x, float y, float width)
    {
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 19;
        labelStyle.normal.textColor = Color.white;

        string controls =
            "WASD / Flechas - Moverse\n" +
            "Mouse - Mirar\n" +
            "Shift - Correr\n" +
            "Ctrl o C - Agacharse\n" +
            "Espacio - Saltar\n" +
            "Clic izquierdo - Disparar\n" +
            "Clic derecho - Apuntar\n" +
            "R - Recargar\n" +
            "1 / 2 - Cambiar de arma\n" +
            "E o B - Maquina expendedora\n" +
            "Esc o P - Pausa";

        GUI.Label(new Rect(x - 40f, y, width + 80f, 300f), controls, labelStyle);
        y += 310f;

        if (GUI.Button(new Rect(x, y, width, 52f), "VOLVER"))
        {
            showControls = false;
        }
    }
}

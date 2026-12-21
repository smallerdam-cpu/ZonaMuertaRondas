using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu principal del juego en la escena Menu.
// Jugar, ajustes de volumen y sensibilidad, controles y salir.
// Va en un GameObject vacio llamado "MenuPrincipal".
public class MainMenuController : MonoBehaviour
{
    private bool showSettings; // True si se ven los ajustes.
    private bool showControls; // True si se ven los controles.
    private bool showCharacters; // True si se elige personaje.
    private bool isLoading; // True mientras carga la partida.
    private float loadProgress; // Progreso real de carga 0 a 1.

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
        UiScale.Apply();
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 54;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(0.55f, 0.95f, 0.45f);

        GUI.Label(
            new Rect(0f, UiScale.Height * 0.12f, UiScale.Width, 70f),
            "ZONA MUERTA: RONDAS",
            titleStyle);

        GUIStyle subtitleStyle = new GUIStyle(GUI.skin.label);
        subtitleStyle.fontSize = 19;
        subtitleStyle.alignment = TextAnchor.MiddleCenter;
        subtitleStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(0f, UiScale.Height * 0.12f + 72f, UiScale.Width, 30f),
            "Sobrevive a la horda. Compra en la maquina. Aguanta al Jefe.",
            subtitleStyle);

        float buttonWidth = 320f;
        float buttonHeight = 52f;
        float x = (UiScale.Width - buttonWidth) * 0.5f;
        float y = UiScale.Height * 0.36f;
        float gap = 14f;

        if (isLoading)
        {
            DrawLoading();
            return;
        }

        if (showCharacters)
        {
            DrawCharacters();
            return;
        }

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
            showCharacters = true;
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

    // Pantalla de elegir personaje con los 3 base y puntos del perfil.
    private void DrawCharacters()
    {
        GUIStyle headingStyle = new GUIStyle(GUI.skin.label);
        headingStyle.fontSize = 34;
        headingStyle.fontStyle = FontStyle.Bold;
        headingStyle.alignment = TextAnchor.MiddleCenter;
        headingStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(0f, UiScale.Height * 0.30f, UiScale.Width, 44f),
            "ELIGE TU PERSONAJE", headingStyle);

        GUIStyle pointsStyle = new GUIStyle(GUI.skin.label);
        pointsStyle.fontSize = 19;
        pointsStyle.alignment = TextAnchor.MiddleCenter;
        pointsStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

        GUI.Label(new Rect(0f, UiScale.Height * 0.30f + 48f, UiScale.Width, 28f),
            "Puntos de tu perfil: " + PlayerProfile.ProfilePoints +
            "   (pronto: mas personajes comprables aqui)",
            pointsStyle);

        float cardWidth = 260f;
        float cardHeight = 190f;
        float gap = 24f;
        float totalWidth = cardWidth * 3f + gap * 2f;
        float x = (UiScale.Width - totalWidth) * 0.5f;
        float y = UiScale.Height * 0.30f + 96f;

        DrawCharacterCard(CharacterType.Soldado, x, y, cardWidth, cardHeight);
        DrawCharacterCard(CharacterType.Explorador, x + cardWidth + gap, y, cardWidth, cardHeight);
        DrawCharacterCard(CharacterType.Tanque, x + (cardWidth + gap) * 2f, y, cardWidth, cardHeight);

        float buttonWidth = 320f;
        float buttonX = (UiScale.Width - buttonWidth) * 0.5f;
        float buttonY = y + cardHeight + 28f;

        CharacterStats selected = PlayerProfile.GetStats(PlayerProfile.SelectedCharacter);
        if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, 54f),
            "CREAR PARTIDA CON " + selected.DisplayName))
        {
            StartCoroutine(LoadGameRoutine());
        }
        buttonY += 68f;

        if (GUI.Button(new Rect(buttonX, buttonY, buttonWidth, 46f), "VOLVER"))
        {
            showCharacters = false;
        }
    }

    // Tarjeta de un personaje: nombre, descripcion y seleccion.
    private void DrawCharacterCard(
        CharacterType type, float x, float y, float width, float height)
    {
        CharacterStats stats = PlayerProfile.GetStats(type);
        bool isSelected = PlayerProfile.SelectedCharacter == type;

        GUI.Box(new Rect(x, y, width, height), "");

        GUIStyle nameStyle = new GUIStyle(GUI.skin.label);
        nameStyle.fontSize = 26;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.alignment = TextAnchor.MiddleCenter;
        nameStyle.normal.textColor = stats.Color;

        GUI.Label(new Rect(x, y + 14f, width, 36f), stats.DisplayName, nameStyle);

        GUIStyle descriptionStyle = new GUIStyle(GUI.skin.label);
        descriptionStyle.fontSize = 17;
        descriptionStyle.alignment = TextAnchor.MiddleCenter;
        descriptionStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(x + 12f, y + 58f, width - 24f, 76f),
            stats.Description, descriptionStyle);

        string buttonText = isSelected ? "SELECCIONADO" : "ELEGIR";
        if (GUI.Button(new Rect(x + 30f, y + height - 52f, width - 60f, 40f), buttonText))
        {
            PlayerProfile.SelectedCharacter = type;
        }
    }

    // Carga la escena Juego de verdad con barra de progreso real.
    // Entre mas materiales y assets tenga el juego, mas tardara aqui.
    private IEnumerator LoadGameRoutine()
    {
        isLoading = true;
        loadProgress = 0f;

        AsyncOperation operation = SceneManager.LoadSceneAsync("Juego");
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            loadProgress = operation.progress / 0.9f;
            yield return null;
        }

        loadProgress = 1f;
        yield return new WaitForSeconds(0.4f);
        operation.allowSceneActivation = true;
    }

    // Pantalla de cargando con barra y porcentaje.
    private void DrawLoading()
    {
        GUIStyle headingStyle = new GUIStyle(GUI.skin.label);
        headingStyle.fontSize = 40;
        headingStyle.fontStyle = FontStyle.Bold;
        headingStyle.alignment = TextAnchor.MiddleCenter;
        headingStyle.normal.textColor = new Color(0.55f, 0.95f, 0.45f);

        GUI.Label(new Rect(0f, UiScale.Height * 0.38f, UiScale.Width, 54f),
            "CARGANDO PARTIDA", headingStyle);

        CharacterStats selected = PlayerProfile.GetStats(PlayerProfile.SelectedCharacter);
        GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
        infoStyle.fontSize = 20;
        infoStyle.alignment = TextAnchor.MiddleCenter;
        infoStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(0f, UiScale.Height * 0.38f + 62f, UiScale.Width, 30f),
            "Personaje: " + selected.DisplayName + "   Preparando mapa y horda...",
            infoStyle);

        float barWidth = 520f;
        float barHeight = 28f;
        float x = (UiScale.Width - barWidth) * 0.5f;
        float y = UiScale.Height * 0.38f + 112f;

        GUI.Box(new Rect(x, y, barWidth, barHeight), "");
        GUI.Box(new Rect(x + 3f, y + 3f, (barWidth - 6f) * loadProgress, barHeight - 6f), "");

        GUI.Label(new Rect(0f, y + barHeight + 12f, UiScale.Width, 30f),
            Mathf.RoundToInt(loadProgress * 100f) + "%", infoStyle);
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

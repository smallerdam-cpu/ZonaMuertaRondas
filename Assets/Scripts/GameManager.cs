using UnityEngine;
using UnityEngine.SceneManagement;

// Controla pausa, ajustes en partida y pantalla de fin de juego.
// Esc o P pausa. Al morir muestra ronda, bajas y puntos.
// Va en un GameObject vacio llamado "GameManager" en la escena Juego.
public class GameManager : MonoBehaviour
{
    private PlayerController playerController; // Sensibilidad del jugador.
    private PlayerHealth playerHealth; // Muerte del jugador.
    private ShopController shopController; // Para no pausar sobre la tienda.
    private bool isPaused; // True si la pausa esta abierta.
    private bool isGameOver; // True si el jugador murio.
    private string bannerText = ""; // Aviso grande de ronda.
    private Color bannerColor = Color.red; // Color del aviso.
    private float bannerEndTime; // Momento en que se oculta el aviso.

    // Busca al jugador y escucha su muerte.
    private void Start()
    {
        Time.timeScale = 1f;
        GameSettings.ApplyVolume();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerController = player.GetComponent<PlayerController>();
            playerHealth = player.GetComponent<PlayerHealth>();
            shopController = player.GetComponent<ShopController>();

            if (playerController != null)
            {
                playerController.MouseSensitivity = GameSettings.Sensitivity;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDied += HandlePlayerDied;
            }

            ApplySelectedCharacter(player);
        }

        if (RoundDirector.Instance != null)
        {
            RoundDirector.Instance.OnRoundStarted += HandleRoundStarted;
            RoundDirector.Instance.OnRoundCompleted += HandleRoundCompleted;
        }
    }

    // Aplica vida, armadura, velocidad y municion del personaje elegido.
    private void ApplySelectedCharacter(GameObject player)
    {
        CharacterStats stats = PlayerProfile.GetStats(PlayerProfile.SelectedCharacter);

        if (playerHealth != null)
        {
            playerHealth.ConfigureCharacter(stats.MaxHealth, stats.StartArmor);
        }

        if (playerController != null)
        {
            playerController.SpeedMultiplier = stats.SpeedMultiplier;
        }

        WeaponController weaponController = player.GetComponent<WeaponController>();
        if (weaponController != null && stats.BonusReserveAmmo > 0)
        {
            weaponController.AddReserveAmmo(stats.BonusReserveAmmo);
        }
    }

    // Aviso rojo grande al empezar cada ronda.
    private void HandleRoundStarted(int round, bool isBossRound)
    {
        bannerText = isBossRound ? "RONDA " + round + " - JEFE" : "RONDA " + round;
        bannerColor = new Color(0.95f, 0.15f, 0.12f);
        bannerEndTime = Time.time + 3f;
    }

    // Aviso de logrado al completar la ronda.
    private void HandleRoundCompleted(int round)
    {
        bannerText = "RONDA " + round + " LOGRADA";
        bannerColor = new Color(0.35f, 0.95f, 0.4f);
        bannerEndTime = Time.time + 3f;
    }

    // Deja de escuchar la muerte al salir de la escena.
    private void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDied -= HandlePlayerDied;
        }

        if (RoundDirector.Instance != null)
        {
            RoundDirector.Instance.OnRoundStarted -= HandleRoundStarted;
            RoundDirector.Instance.OnRoundCompleted -= HandleRoundCompleted;
        }
    }

    // Esc o P abre y cierra la pausa, salvo con la tienda abierta.
    private void Update()
    {
        if (isGameOver)
        {
            return;
        }

        if (shopController != null && shopController.IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    // Pausa el juego y libera el cursor.
    private void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Reanuda el juego y bloquea el cursor.
    private void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Al morir: congela la partida y muestra el resumen.
    private void HandlePlayerDied()
    {
        isGameOver = true;
        if (AudioManager.Instance != null) AudioManager.Instance.GameOver();
        isPaused = false;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Reinicia la partida desde la ronda 1.
    private void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Juego");
    }

    // Vuelve al menu principal.
    private void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    // Ventanas de pausa y fin de juego.
    private void OnGUI()
    {
        UiScale.Apply();
        DrawBanner();

        if (isGameOver)
        {
            DrawGameOver();
        }
        else if (isPaused)
        {
            DrawPause();
        }
    }

    // Aviso grande de ronda en el centro de la pantalla.
    private void DrawBanner()
    {
        if (string.IsNullOrEmpty(bannerText) || Time.time > bannerEndTime)
        {
            return;
        }

        GUIStyle bannerStyle = new GUIStyle(GUI.skin.label);
        bannerStyle.fontSize = 64;
        bannerStyle.fontStyle = FontStyle.Bold;
        bannerStyle.alignment = TextAnchor.MiddleCenter;
        bannerStyle.normal.textColor = bannerColor;

        GUI.Label(
            new Rect(0f, UiScale.Height * 0.30f, UiScale.Width, 84f),
            bannerText,
            bannerStyle);
    }

    // Ventana de pausa con ajustes y salidas.
    private void DrawPause()
    {
        float width = 420f;
        float height = 500f;
        Rect window = CenteredWindow(width, height);
        GUI.Box(window, "");

        DrawTitle(window, "PAUSA");

        float x = window.x + 50f;
        float buttonWidth = width - 100f;
        float y = window.y + 84f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 46f), "CONTINUAR"))
        {
            ResumeGame();
            return;
        }
        y += 60f;

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 18;
        labelStyle.normal.textColor = Color.white;

        GUI.Label(new Rect(x, y, buttonWidth, 26f),
            "Volumen: " + Mathf.RoundToInt(GameSettings.Volume * 100f) + "%",
            labelStyle);
        y += 30f;

        float newVolume = GUI.HorizontalSlider(
            new Rect(x, y, buttonWidth, 22f), GameSettings.Volume, 0f, 1f);
        if (!Mathf.Approximately(newVolume, GameSettings.Volume))
        {
            GameSettings.Volume = newVolume;
        }
        y += 42f;

        GUI.Label(new Rect(x, y, buttonWidth, 26f),
            "Sensibilidad: " + GameSettings.Sensitivity.ToString("0.0"),
            labelStyle);
        y += 30f;

        float newSensitivity = GUI.HorizontalSlider(
            new Rect(x, y, buttonWidth, 22f), GameSettings.Sensitivity, 0.5f, 5f);
        if (!Mathf.Approximately(newSensitivity, GameSettings.Sensitivity))
        {
            GameSettings.Sensitivity = newSensitivity;
            if (playerController != null)
            {
                playerController.MouseSensitivity = newSensitivity;
            }
        }
        y += 56f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 46f), "REINICIAR PARTIDA"))
        {
            RestartGame();
            return;
        }
        y += 60f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 46f), "MENU PRINCIPAL"))
        {
            GoToMenu();
        }
    }

    // Ventana de fin de juego con el resumen de la partida.
    private void DrawGameOver()
    {
        float width = 460f;
        float height = 420f;
        Rect window = CenteredWindow(width, height);
        GUI.Box(window, "");

        DrawTitle(window, "FIN DEL JUEGO");

        int round = RoundDirector.Instance != null
            ? RoundDirector.Instance.CurrentRound
            : 0;
        int kills = EconomyManager.Instance != null
            ? EconomyManager.Instance.TotalKills
            : 0;
        int points = EconomyManager.Instance != null
            ? EconomyManager.Instance.Points
            : 0;

        GUIStyle statsStyle = new GUIStyle(GUI.skin.label);
        statsStyle.fontSize = 24;
        statsStyle.alignment = TextAnchor.MiddleCenter;
        statsStyle.normal.textColor = Color.white;

        string stats =
            "Llegaste a la ronda " + round + "\n" +
            "Bajas: " + kills + "\n" +
            "Puntos: " + points;

        GUI.Label(new Rect(window.x, window.y + 96f, width, 120f), stats, statsStyle);

        float x = window.x + 50f;
        float buttonWidth = width - 100f;
        float y = window.y + 238f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 50f), "JUGAR OTRA VEZ"))
        {
            RestartGame();
            return;
        }
        y += 66f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 50f), "MENU PRINCIPAL"))
        {
            GoToMenu();
        }
    }

    // Rectangulo centrado en pantalla.
    private Rect CenteredWindow(float width, float height)
    {
        return new Rect(
            (UiScale.Width - width) * 0.5f,
            (UiScale.Height - height) * 0.5f,
            width,
            height);
    }

    // Titulo centrado de la ventana.
    private void DrawTitle(Rect window, string title)
    {
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 34;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(0.55f, 0.95f, 0.45f);

        GUI.Label(new Rect(window.x, window.y + 18f, window.width, 46f), title, titleStyle);
    }
}

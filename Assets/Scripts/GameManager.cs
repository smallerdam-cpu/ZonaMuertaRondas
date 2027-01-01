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
    private float introStartTime; // Inicio de la intro del helicoptero.
    private bool introDone; // True cuando el ojo ya abrio.
    private string pendingBanner;
    private Texture2D vignetteTexture; // Vineta oscura de bordes.
    private Texture2D cardTexture; // Tarjeta oscura estilo menu.
    private Texture2D accentTexture; // Acento rojo estilo menu.
    private Texture2D buttonTexture; // Fondo de boton reutilizable.
    private GUIStyle menuButtonStyle;
    private GUIStyle windowBoxStyle;
    private GUIStyle stripBoxStyle;
    private GUIStyle bannerLabelStyle;
    private GUIStyle pauseHeadingStyle;
    private GUIStyle pauseCardStyle;
    private GUIStyle pauseTagStyle;
    private GUIStyle pauseTitleStyle;
    private GUIStyle pauseSubStyle;
    private GUIStyle pauseLabelStyle;
    private GUIStyle gameOverStatsStyle;
    private GUIStyle gameOverTitleStyle;

    // Busca al jugador y escucha su muerte.
    private void Start()
    {
        Time.timeScale = 1f;
        GameSettings.ApplyVolume();
        introStartTime = Time.time;

        // Choque del helicoptero al despertar.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.Explosion();
            AudioManager.Instance.BarricadeBreak();
        }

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

            // Bloqueado mientras despierta: no moverse ni disparar.
            if (playerController != null) playerController.enabled = false;
            WeaponController introWeapon = player.GetComponent<WeaponController>();
            if (introWeapon != null) introWeapon.enabled = false;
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
        string text = isBossRound ? "RONDA " + round + " - JEFE" : "RONDA " + round;
        if (!introDone && round == 1)
        {
            pendingBanner = text;
            return;
        }
        bannerText = text;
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
        PlayerProfile.Flush();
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
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Vuelve al menu principal.
    private void GoToMenu()
    {
        // Ya estaba jugando: al menu principal sin pasar por login.
        PlayerPrefs.SetInt("ZonaMuerta_SesionActiva", 1);
        PlayerPrefs.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    // Ventanas de pausa y fin de juego.
    private void OnGUI()
    {
        UiScale.Apply();
        DrawVignette();
        DrawIntro();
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

        if (bannerLabelStyle == null)
        {
            bannerLabelStyle = new GUIStyle(GUI.skin.label);
            bannerLabelStyle.fontSize = 64;
            bannerLabelStyle.fontStyle = FontStyle.Bold;
            bannerLabelStyle.alignment = TextAnchor.MiddleCenter;
        }
        bannerLabelStyle.normal.textColor = bannerColor;

        GUI.Label(
            new Rect(0f, UiScale.Height * 0.30f, UiScale.Width, 84f),
            bannerText,
            bannerLabelStyle);
    }

    private Texture2D SolidTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void EnsureStyles()
    {
        if (cardTexture == null)
        {
            cardTexture = SolidTexture(new Color(0.07f, 0.07f, 0.09f, 0.97f));
            accentTexture = SolidTexture(new Color(0.5f, 0.09f, 0.11f));
            buttonTexture = SolidTexture(new Color(0.13f, 0.13f, 0.16f));
        }

        if (windowBoxStyle != null) return;

        windowBoxStyle = new GUIStyle(GUI.skin.box);
        windowBoxStyle.normal.background = cardTexture;

        stripBoxStyle = new GUIStyle(GUI.skin.box);
        stripBoxStyle.normal.background = accentTexture;

        menuButtonStyle = new GUIStyle(GUI.skin.button);
        menuButtonStyle.fontSize = 19;
        menuButtonStyle.fontStyle = FontStyle.Bold;
        menuButtonStyle.normal.background = buttonTexture;
        menuButtonStyle.hover.background = accentTexture;
        menuButtonStyle.active.background = accentTexture;
        menuButtonStyle.normal.textColor = Color.white;
        menuButtonStyle.hover.textColor = Color.white;

        pauseCardStyle = new GUIStyle(GUI.skin.button);
        pauseCardStyle.hover.background = accentTexture;
        pauseCardStyle.active.background = accentTexture;

        pauseHeadingStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
        pauseHeadingStyle.normal.textColor = Color.white;

        pauseTagStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
        pauseTagStyle.normal.textColor = new Color(1f, 0.75f, 0.75f);

        pauseTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        pauseTitleStyle.normal.textColor = Color.white;

        pauseSubStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        pauseSubStyle.normal.textColor = new Color(0.75f, 0.75f, 0.8f);

        pauseLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        pauseLabelStyle.normal.textColor = Color.white;

        gameOverStatsStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
        gameOverStatsStyle.normal.textColor = Color.white;

        gameOverTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        gameOverTitleStyle.normal.textColor = new Color(0.55f, 0.95f, 0.45f);
    }

    // Fondo atenuado y ventana oscura con franja roja, como el menu.
    private Rect DrawMenuWindow(float width, float height)
    {
        EnsureStyles();
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, UiScale.Height),
            Texture2D.whiteTexture);
        GUI.color = old;

        Rect window = CenteredWindow(width, height);
        GUI.Box(window, "", windowBoxStyle);
        GUI.Box(new Rect(window.x, window.y, width, 6f), "", stripBoxStyle);
        return window;
    }

    // Tarjeta clicable estilo menu principal.
    private bool DrawPauseCard(Rect rect, string tag, string title, string subtitle, bool accent)
    {
        EnsureStyles();
        pauseCardStyle.normal.background = accent ? accentTexture : cardTexture;
        bool clicked = GUI.Button(rect, "", pauseCardStyle);

        GUI.Label(new Rect(rect.x + 18f, rect.y + 12f, rect.width - 36f, 22f), tag, pauseTagStyle);
        GUI.Label(new Rect(rect.x + 18f, rect.y + rect.height - 72f, rect.width - 36f, 36f),
            title, pauseTitleStyle);
        GUI.Label(new Rect(rect.x + 18f, rect.y + rect.height - 36f, rect.width - 36f, 24f),
            subtitle, pauseSubStyle);
        return clicked;
    }

    // Pausa igual que el menu principal: tarjetas oscuras con acento rojo.
    private void DrawPause()
    {
        EnsureStyles();
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, UiScale.Height),
            Texture2D.whiteTexture);
        GUI.color = old;

        float margin = UiScale.Width * 0.06f;
        float width = UiScale.Width - margin * 2f;
        float gap = 18f;
        float cardWidth = (width - gap) * 0.5f;
        float topY = UiScale.Height * 0.12f;
        float bigHeight = UiScale.Height * 0.42f;

        GUI.Label(new Rect(margin, topY - 54f, width, 42f), "PAUSA", pauseHeadingStyle);

        if (DrawPauseCard(new Rect(margin, topY, cardWidth, bigHeight),
            "SEGUIR JUGANDO", "Continuar", "Volver a la horda", true))
        {
            ResumeGame();
            return;
        }

        // Tarjeta de configuracion con sliders dentro.
        Rect settingsRect = new Rect(margin + cardWidth + gap, topY, cardWidth, bigHeight);
        // Caja, no boton: el boton se comia el clic de los sliders.
        GUI.Box(settingsRect, "", windowBoxStyle);
        GUI.Label(new Rect(settingsRect.x + 18f, settingsRect.y + 12f,
            settingsRect.width - 36f, 30f), "Configuracion", pauseTitleStyle);
        GUI.Label(new Rect(settingsRect.x + 18f, settingsRect.y + settingsRect.height - 36f,
            settingsRect.width - 36f, 24f), "Volumen y sensibilidad", pauseSubStyle);

        float sliderX = settingsRect.x + 24f;
        float sliderWidth = settingsRect.width - 48f;
        float sliderY = settingsRect.y + 46f;

        GUI.Label(new Rect(sliderX, sliderY, sliderWidth, 26f),
            "Volumen: " + Mathf.RoundToInt(GameSettings.Volume * 100f) + "%", pauseLabelStyle);
        sliderY += 32f;
        float newVolume = GUI.HorizontalSlider(
            new Rect(sliderX, sliderY, sliderWidth, 22f), GameSettings.Volume, 0f, 1f);
        if (!Mathf.Approximately(newVolume, GameSettings.Volume))
            GameSettings.Volume = newVolume;
        sliderY += 46f;

        GUI.Label(new Rect(sliderX, sliderY, sliderWidth, 26f),
            "Sensibilidad: " + GameSettings.Sensitivity.ToString("0.0"), pauseLabelStyle);
        sliderY += 32f;
        float newSensitivity = GUI.HorizontalSlider(
            new Rect(sliderX, sliderY, sliderWidth, 22f), GameSettings.Sensitivity, 0.5f, 5f);
        if (!Mathf.Approximately(newSensitivity, GameSettings.Sensitivity))
        {
            GameSettings.Sensitivity = newSensitivity;
            if (playerController != null)
                playerController.MouseSensitivity = newSensitivity;
        }
        sliderY += 46f;
        bool fullscreen = GUI.Toggle(new Rect(sliderX, sliderY, 28f, 28f),
            UnityEngine.Screen.fullScreen, "");
        GUI.Label(new Rect(sliderX + 38f, sliderY, sliderWidth - 38f, 28f),
            "Pantalla completa", pauseLabelStyle);
        if (fullscreen != UnityEngine.Screen.fullScreen) UnityEngine.Screen.fullScreen = fullscreen;

        float smallY = topY + bigHeight + gap;
        float smallHeight = UiScale.Height * 0.22f;

        if (DrawPauseCard(new Rect(margin, smallY, cardWidth, smallHeight),
            "", "Reiniciar partida", "Empezar desde la ronda 1", false))
        {
            RestartGame();
            return;
        }

        if (DrawPauseCard(new Rect(margin + cardWidth + gap, smallY, cardWidth, smallHeight),
            "", "Menu principal", "Salir de la partida", false))
        {
            GoToMenu();
        }
    }

    // Ventana de fin de juego con el resumen de la partida.
    private void DrawGameOver()
    {
        float width = 460f;
        float height = 420f;
        Rect window = DrawMenuWindow(width, height);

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

        string stats =
            "Llegaste a la ronda " + round + "\n" +
            "Bajas: " + kills + "\n" +
            "Puntos: " + points;

        GUI.Label(new Rect(window.x, window.y + 96f, width, 120f), stats, gameOverStatsStyle);

        float x = window.x + 50f;
        float buttonWidth = width - 100f;
        float y = window.y + 238f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 50f), "JUGAR OTRA VEZ", menuButtonStyle))
        {
            RestartGame();
            return;
        }
        y += 66f;

        if (GUI.Button(new Rect(x, y, buttonWidth, 50f), "MENU PRINCIPAL", menuButtonStyle))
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
        EnsureStyles();
        GUI.Label(new Rect(window.x, window.y + 18f, window.width, 46f), title, gameOverTitleStyle);
    }
    // Intro: mirada desvaneciendose tras el choque y luego RONDA 1.
    private void DrawIntro()
    {
        if (introDone) return;

        float t = Time.time - introStartTime;
        float duration = 3.6f;

        if (t >= duration)
        {
            introDone = true;

            // Ya puede moverse y disparar.
            if (playerController != null) playerController.enabled = true;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                WeaponController weapon = player.GetComponent<WeaponController>();
                if (weapon != null) weapon.enabled = true;
            }

            if (!string.IsNullOrEmpty(pendingBanner))
            {
                bannerText = pendingBanner;
                bannerColor = new Color(0.95f, 0.15f, 0.12f);
                bannerEndTime = Time.time + 3f;
                pendingBanner = null;
            }
            return;
        }

        // Apertura suave del ojo, sin parpadeos secos.
        float progress = Mathf.Clamp01(t / duration);
        float open = progress * progress * (3f - 2f * progress);
        float lidHeight = UiScale.Height * 0.5f * (1f - open);

        // Velo negro que se desvanece con pulsos, como vista borrosa.
        float veil = (1f - progress) * (0.55f + 0.3f * Mathf.Sin(t * 5f));
        veil = Mathf.Clamp01(veil);

        Color oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, veil);
        GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, UiScale.Height),
            Texture2D.whiteTexture);
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, lidHeight), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0f, UiScale.Height - lidHeight, UiScale.Width, lidHeight),
            Texture2D.whiteTexture);
        GUI.color = oldColor;
    }
    // Vineta cinematografica suave en los bordes de la pantalla.
    private void DrawVignette()
    {
        if (vignetteTexture == null)
        {
            int size = 256;
            vignetteTexture = new Texture2D(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (float)size - 0.5f) * 2f;
                    float dy = (y / (float)size - 0.5f) * 2f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((distance - 0.55f) * 0.85f);
                    vignetteTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha * 0.55f));
                }
            }
            vignetteTexture.Apply();
        }

        GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, UiScale.Height), vignetteTexture);
    }
}

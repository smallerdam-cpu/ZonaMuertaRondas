using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu principal estilo tarjetas oscuras con acento rojo.
// Modo Historia (proximamente) y Oleadas con su propio menu:
// dificultad, mapa, personaje e iniciar. Va en "MenuPrincipal".
public class MainMenuController : MonoBehaviour
{
    private enum Screen { Intro, Login, Main, Waves, Character, Settings, Controls, ProfileShop, Credits }

    private Screen screen = Screen.Intro;
    private float introStart = -1f; // Pantalla actual del menu.
    private bool isLoading; // True mientras carga la partida.
    private float loadProgress; // Progreso real de carga 0 a 1.
    private Texture2D cardTexture; // Fondo solido de tarjeta.
    private Texture2D accentTexture;
    private string loginUser = ""; // Usuario escrito en el login.
    private string loginPassword = ""; // Contrasena escrita en el login.
    private string loginMessage = ""; // Aviso del login.
    private bool sessionLoading; // Cargando tras iniciar sesion.
    private float sessionProgress;
    private bool loginCreateMode; // True: crear usuario, False: ingresar.
    private bool loginModeSet;
    private static bool sessionActive; // Sesion viva en esta ejecucion del juego.

    // Dificultad guardada: 0 Facil, 1 Normal, 2 Pesadilla.
    private int Difficulty
    {
        get { return PlayerPrefs.GetInt("ZonaMuerta_Dificultad", 1); }
        set
        {
            PlayerPrefs.SetInt("ZonaMuerta_Dificultad", value);
            PlayerPrefs.Save();
        }
    }

    // Prepara fondo oscuro, cursor libre y volumen guardado.
    private void Awake()
    {
        Time.timeScale = 1f;
        menuCharacter = GameObject.Find("RobertSmith");
        if (menuCharacter != null) menuCharacter.SetActive(false);
        menuSkeleton = GameObject.Find("Esqueleto");
        if (menuSkeleton != null) menuSkeleton.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettings.ApplyVolume();

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
        }


        // Si ya inicio sesion y vuelve del juego (pausa o muerte),
        // directo al menu principal, sin pedir login otra vez.
        if (sessionActive || PlayerPrefs.GetInt("ZonaMuerta_SesionActiva", 0) == 1)
        {
            sessionActive = true;
            screen = Screen.Main;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.RefreshSceneAudio();
        cardTexture = SolidTexture(new Color(0.09f, 0.09f, 0.11f));
        accentTexture = SolidTexture(new Color(0.45f, 0.08f, 0.1f));
    }

    // Textura de un solo color para fondos de tarjeta y boton.
    private Texture2D SolidTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    // Al abrir el juego desde cero la sesion nace cerrada: pide login.
    // Volver del juego al menu no pasa por aqui, la sesion sigue activa.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetSessionOnAppStart()
    {
        sessionActive = false;
        PlayerPrefs.SetInt("ZonaMuerta_SesionActiva", 0);
        PlayerPrefs.Save();
    }

    // Dibuja la pantalla actual del menu.
    private GameObject menuCharacter;
    private GameObject menuSkeleton;
    private Texture2D yellowTexture;

    private void OnGUI()
    {
        UiScale.Apply();

        // El personaje solo se ve en menu principal y cambio de personaje.
        if (menuCharacter == null) menuCharacter = GameObject.Find("RobertSmith");
        if (menuSkeleton == null) menuSkeleton = GameObject.Find("Esqueleto");
        bool show = !isLoading && !sessionLoading &&
            (screen == Screen.Main || screen == Screen.Character);
        bool skeleton = CharacterCatalog.Selected == 1;
        if (menuCharacter != null && menuCharacter.activeSelf != (show && !skeleton))
            menuCharacter.SetActive(show && !skeleton);
        if (menuSkeleton != null && menuSkeleton.activeSelf != (show && skeleton))
            menuSkeleton.SetActive(show && skeleton);

        if (isLoading) { DrawLoading(); return; }
        if (sessionLoading) { DrawSessionLoading(); return; }

        switch (screen)
        {
            case Screen.Intro: DrawIntro(); break;
            case Screen.Login: DrawLogin(); break;
            case Screen.Credits: DrawCredits(); break;
            case Screen.Waves: DrawWaves(); break;
            case Screen.Character: DrawCharacter(); break;
            case Screen.Settings: DrawSettings(); break;
            case Screen.Controls: DrawControls(); break;
            case Screen.ProfileShop: DrawProfileShop(); break;
            default: DrawMain(); break;
        }
    }

    // Estilo de texto reutilizable del menu.
    private GUIStyle TextStyle(int size, Color color, bool bold)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        style.normal.textColor = color;
        return style;
    }

    // Tarjeta clicable estilo imagen: etiqueta arriba, titulo y subtitulo abajo.
    private bool DrawCard(Rect rect, string tag, string title, string subtitle, bool accent)
    {
        GUIStyle cardStyle = new GUIStyle(GUI.skin.button);
        cardStyle.normal.background = accent ? accentTexture : cardTexture;
        cardStyle.hover.background = accentTexture;
        cardStyle.active.background = accentTexture;

        bool clicked = GUI.Button(rect, "", cardStyle);

        // En tarjetas bajas el titulo va bajo la etiqueta; en altas, abajo.
        bool compact = rect.height < 140f;
        float titleY = compact ? rect.y + 24f : rect.y + rect.height - 74f;
        GUI.Label(new Rect(rect.x + 18f, rect.y + 6f, rect.width - 36f, 20f),
            tag, TextStyle(13, new Color(1f, 0.75f, 0.75f), true));
        GUI.Label(new Rect(rect.x + 18f, titleY, rect.width - 36f, 30f),
            title, TextStyle(compact ? 23 : 30, Color.white, true));
        GUI.Label(new Rect(rect.x + 18f, titleY + 30f, rect.width - 36f, 22f),
            subtitle, TextStyle(14, new Color(0.75f, 0.75f, 0.8f), false));

        return clicked;
    }

    // Menu principal nuevo: personaje al centro, botones a la izquierda,
    // fichas/puntos arriba en el panel y JUGAR grande abajo.
    private void DrawMain()
    {
        float margin = UiScale.Width * 0.04f;
        float width = UiScale.Width - margin * 2f;

        DrawUserPanel(margin);
        GUI.Label(new Rect(margin + 270f, 22f, width * 0.4f, 40f),
            "ZONA MUERTA", TextStyle(34, Color.white, true));
        int storyMoney = PlayerPrefs.GetInt("ZonaMuerta_DineroHistoria", 0);
        GUIStyle userStyle = TextStyle(19, Color.white, true);
        userStyle.alignment = TextAnchor.MiddleRight;


        float btnW = UiScale.Width * 0.24f;
        float btnH = 78f;
        float gap = 12f;
        float y = UiScale.Height * 0.24f;

        if (DrawCard(new Rect(margin, y, btnW, btnH),
            "SUPERVIVENCIA", "Oleadas", "Jefe cada 5 rondas", true))
            screen = Screen.Waves;
        y += btnH + gap;
        DrawCard(new Rect(margin, y, btnW, btnH),
            "PROXIMAMENTE", "Modo Historia", "Mundo abierto", false);
        y += btnH + gap;
        if (DrawCard(new Rect(margin, y, btnW, btnH),
            "NUEVO", "Tienda", "Personajes del perfil", false))
            screen = Screen.ProfileShop;
        y += btnH + gap;
        if (DrawCard(new Rect(margin, y, btnW, btnH),
            "", "Creditos", "Quien hizo el juego", false))
            screen = Screen.Credits;
        y += btnH + gap;
        if (DrawCard(new Rect(margin, y, btnW, btnH),
            "", "Personaje", "Cambiar personaje", false))
            screen = Screen.Character;
        y += btnH + gap;
        if (DrawCard(new Rect(margin, y, btnW, btnH),
            "", "Salir", "Cerrar el juego", false))
            Application.Quit();


        if (DrawCard(new Rect(UiScale.Width * 0.70f, UiScale.Height * 0.88f,
            UiScale.Width * 0.24f, 78f),
            "", "JUGAR", "Oleadas", true))
            screen = Screen.Waves;
    }

    // Panel de usuario arriba a la izquierda: rango, XP y fichas.
    private void DrawUserPanel(float margin)
    {
        string user = PlayerPrefs.GetInt("ZonaMuerta_Invitado", 0) == 1 ? "Invitado" : PlayerPrefs.GetString("ZonaMuerta_Usuario", "Invitado");
        int rank = RankSystem.CurrentIndex;
        Texture2D icon = Resources.Load<Texture2D>("rangos/rango-" + rank.ToString("00"));
        Rect panel = new Rect(margin, 14f, 250f, 56f);
        if (cardTexture != null) GUI.DrawTexture(panel, cardTexture);
        if (icon != null) GUI.DrawTexture(new Rect(margin + 8f, 20f, 44f, 44f), icon);
        GUI.Label(new Rect(margin + 60f, 18f, 180f, 22f), user,
            TextStyle(17, Color.white, true));
        int xp = PlayerProfile.ProfilePoints;
        int req = RankSystem.RequiredAt(rank);
        int next = rank + 1 < RankSystem.Count ? RankSystem.RequiredAt(rank + 1) : req;
        float progress = next > req ? Mathf.Clamp01((float)(xp - req) / (next - req)) : 1f;
        if (yellowTexture == null)
            yellowTexture = SolidTexture(new Color(0.95f, 0.8f, 0.15f));
        GUI.DrawTexture(new Rect(margin + 60f, 46f, 130f, 10f), cardTexture);
        GUI.DrawTexture(new Rect(margin + 60f, 46f, 130f * progress, 10f), yellowTexture);
        GUI.Label(new Rect(margin + 196f, 40f, 52f, 20f), "Nv " + (rank + 1),
            TextStyle(14, Color.white, true));
        float right = UiScale.Width - margin;
        GUIStyle topStyle = TextStyle(19, Color.white, true);
        topStyle.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(right - 480f, 20f, 360f, 32f),
            "XP " + xp.ToString("N0") + "    Fichas " + CharacterCatalog.Tokens,
            topStyle);
        if (GUI.Button(new Rect(right - 110f, 16f, 110f, 44f), "AJUSTES"))
            screen = Screen.Settings;
    }

    // Intro: logo Infrared y logo del juego con fundido, clic para saltar.
    private void DrawIntro()
    {
        if (introStart < 0f) introStart = Time.time;
        float t = Time.time - introStart;
        if (t > 5f || Input.GetMouseButtonDown(0) || Input.anyKeyDown)
        {
            screen = sessionActive ? Screen.Main : Screen.Login;
            return;
        }
        Texture2D logo = Resources.Load<Texture2D>(
            t < 2.5f ? "Logos/logo-infrared" : "Logos/logo-zona-muerta");
        float local = t < 2.5f ? t : t - 2.5f;
        float alpha = Mathf.Clamp01(local / 0.6f) * Mathf.Clamp01((2.5f - local) / 0.6f);
        if (logo != null)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float w = UiScale.Width * 0.55f;
            GUI.DrawTexture(new Rect((UiScale.Width - w) / 2f,
                (UiScale.Height - w * 0.5f) / 2f, w, w * 0.5f), logo, ScaleMode.ScaleToFit);
            GUI.color = old;
        }
    }

    // Creditos del juego.
    private void DrawCredits()
    {
        float margin = UiScale.Width * 0.06f;
        float width = UiScale.Width - margin * 2f;
        float y = UiScale.Height * 0.10f;
        GUI.Label(new Rect(margin, y, width, 42f), "CREDITOS",
            TextStyle(36, Color.white, true));
        y += 70f;
        string[] lines =
        {
            "ZONA MUERTA: RONDAS",
            "",
            "Desarrollo y diseno: Robert (Roberto Smith)",
            "Estudio: Infrared Games",
            "Motor: Unity 2022.3",
            "Musica del menu: Suno",
            "Zombies: Toon Zombies Extended Pack y Polyy.AI (CC0)",
            "Armas: Low Poly Stylized Gun Pack de Cenji",
            "Sonidos: Zombie Apocalypse SFX de SdavGha",
            "Fuego: Free Fire VFX de Vefects",
            "",
            "Gracias por jugar."
        };
        foreach (string line in lines)
        {
            GUI.Label(new Rect(margin, y, width, 30f), line,
                TextStyle(20, Color.white, false));
            y += 34f;
        }
        if (GUI.Button(new Rect(margin, y + 16f, width, 56f), "VOLVER"))
            screen = Screen.Main;
    }

    // Menu de Oleadas: dificultad, mapa, personaje e iniciar.
    // Oleadas: mapa grande a la izquierda, dificultad a la derecha.
    private void DrawWaves()
    {
        float margin = UiScale.Width * 0.06f;
        float width = UiScale.Width - margin * 2f;
        float y = UiScale.Height * 0.07f;

        GUI.Label(new Rect(margin, y, width, 42f),
            "OLEADAS", TextStyle(36, Color.white, true));
        y += 56f;

        float mapWidth = width * 0.52f;
        float sideX = margin + mapWidth + 18f;
        float sideWidth = width - mapWidth - 18f;
        float mapHeight = UiScale.Height * 0.46f;

        // Carrusel de mapas con flechas a los lados.
        Rect mapRect = new Rect(margin, y, mapWidth, mapHeight);
        int map = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0);
        string[] mapNames = { "Pueblo", "Patio de Contenedores", "Mapa 3" };
        string[] mapDescs = { "Avenida, callejones y edificios", "Corto y cerrado", "Proximamente" };
        GUI.DrawTexture(mapRect, accentTexture);
        GUI.Label(new Rect(mapRect.x + 18f, mapRect.y + 12f, mapWidth - 36f, 22f),
            map == 2 ? "PROXIMAMENTE" : "ELEGIDO", TextStyle(14, new Color(1f, 0.75f, 0.75f), true));
        GUI.Label(new Rect(mapRect.x + 18f, mapRect.y + mapHeight - 74f, mapWidth - 36f, 36f),
            mapNames[map], TextStyle(30, Color.white, true));
        GUI.Label(new Rect(mapRect.x + 18f, mapRect.y + mapHeight - 38f, mapWidth - 90f, 26f),
            mapDescs[map], TextStyle(15, new Color(0.85f, 0.85f, 0.9f), false));
        Texture2D mapImage = map >= 2 ? null : Resources.Load<Texture2D>(map == 0 ? "Mapas/pueblo" : "Mapas/contenedores");
        if (mapImage != null)
            GUI.DrawTexture(new Rect(mapRect.x + 8f, mapRect.y + 38f,
                mapRect.width - 16f, mapRect.height - 118f), mapImage, ScaleMode.ScaleAndCrop);
        GUIStyle arrowStyle = new GUIStyle(GUI.skin.button)
        { fontSize = 34, fontStyle = FontStyle.Bold };
        arrowStyle.normal.background = cardTexture;
        arrowStyle.hover.background = accentTexture;
        arrowStyle.normal.textColor = Color.white;
        if (GUI.Button(new Rect(mapRect.x + 10f, mapRect.y + mapHeight / 2f - 30f, 52f, 60f), "<", arrowStyle))
        { PlayerPrefs.SetInt("ZonaMuerta_Mapa", (map + 2) % 3); PlayerPrefs.Save(); }
        if (GUI.Button(new Rect(mapRect.x + mapWidth - 62f, mapRect.y + mapHeight / 2f - 30f, 52f, 60f), ">", arrowStyle))
        { PlayerPrefs.SetInt("ZonaMuerta_Mapa", (map + 1) % 3); PlayerPrefs.Save(); }
        GUI.Label(new Rect(mapRect.x + mapWidth - 58f, mapRect.y + mapHeight - 36f, 46f, 22f),
            (map + 1) + " / 3", TextStyle(14, Color.white, true));

        // Dificultad en tarjetas apiladas a la derecha.
        GUI.Label(new Rect(sideX, y, sideWidth, 28f),
            "Dificultad", TextStyle(20, new Color(1f, 0.75f, 0.75f), true));
        string[] difficulties = { "Facil", "Normal", "Pesadilla" };
        float cardHeight = (mapHeight - 34f - 36f) / 3f;
        for (int i = 0; i < difficulties.Length; i++)
        {
            Rect rect = new Rect(sideX, y + 34f + i * (cardHeight + 18f),
                sideWidth, cardHeight);
            if (DrawCard(rect, Difficulty == i ? "ELEGIDA" : "", difficulties[i],
                i == 0 ? "Menos zombies y vida" : i == 2 ? "Mas zombies, vida y especiales" : "La experiencia base",
                Difficulty == i))
            {
                Difficulty = i;
            }
        }
        y += mapHeight + 18f;

        // Personaje en fila propia, sin encimar botones.
        if (DrawCard(new Rect(margin, y, width, 78f),
            "PERSONAJE", SelectedCharacterName(), "Toca para cambiar", false))
        {
            screen = Screen.Character;
        }
        y += 94f;

        float buttonWidth = (width - 18f) * 0.66f;
        GUIStyle startStyle = new GUIStyle(GUI.skin.button);
        startStyle.fontSize = 26;
        startStyle.fontStyle = FontStyle.Bold;
        startStyle.normal.background = accentTexture;
        startStyle.hover.background = accentTexture;
        startStyle.normal.textColor = Color.white;

        if (PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) < 2 &&
            GUI.Button(new Rect(margin, y, buttonWidth, 60f), "INICIAR OLEADAS", startStyle))
        {
            StartCoroutine(LoadGameRoutine());
        }
        if (GUI.Button(new Rect(margin + buttonWidth + 18f, y, width - buttonWidth - 18f, 60f), "VOLVER"))
        {
            screen = Screen.Main;
        }
    }

    private string SelectedCharacterName()
    {
        return CharacterCatalog.Skins[CharacterCatalog.Selected].Name;
    }


    // Tarjeta de personaje: nombre arriba, imagen al centro y
    // franja amarilla con precio o estado abajo.
    private bool DrawCharacterCard(Rect rect, string name, string imageName,
        string bottomText, bool accent)
    {
        GUIStyle cardStyle = new GUIStyle(GUI.skin.button);
        cardStyle.normal.background = accent ? accentTexture : cardTexture;
        cardStyle.hover.background = accentTexture;
        cardStyle.active.background = accentTexture;
        bool clicked = GUI.Button(rect, "", cardStyle);

        GUI.Label(new Rect(rect.x + 14f, rect.y + 10f, rect.width - 28f, 26f),
            name, TextStyle(20, Color.white, true));

        Texture2D image = Resources.Load<Texture2D>("Personajes/" + imageName);
        if (image != null)
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 42f,
                rect.width - 20f, rect.height - 96f), image,
                ScaleMode.ScaleToFit);

        if (yellowTexture == null)
            yellowTexture = SolidTexture(new Color(0.95f, 0.8f, 0.15f));
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 44f,
            rect.width, 44f), yellowTexture);
        GUIStyle priceStyle = TextStyle(22, Color.black, true);
        priceStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(rect.x, rect.y + rect.height - 44f,
            rect.width, 44f), bottomText, priceStyle);
        return clicked;
    }

    // Pantalla de personaje: inventario de personajes que ya tienes a la
    // izquierda, modelo al centro e historia a la derecha. Sin habilidades.
    private void DrawCharacter()
    {
        float margin = UiScale.Width * 0.04f;
        DrawUserPanel(margin);
        GUI.Label(new Rect(margin, UiScale.Height * 0.11f, 400f, 42f),
            "PERSONAJE", TextStyle(32, Color.white, true));

        // Inventario: solo personajes propios. Los comprados con fichas
        // se agregan aqui conforme se desbloquean.
        float btnW = UiScale.Width * 0.15f;
        float y = UiScale.Height * 0.19f;
        if (DrawCharacterCard(new Rect(margin, y, btnW, 190f),
            "Robert Smith", "robert-smith",
            CharacterCatalog.Selected == 0 ? "ELEGIDO" : "EQUIPAR",
            CharacterCatalog.Selected == 0))
        {
            CharacterCatalog.Selected = 0;
        }
        for (int i = 1; i < CharacterCatalog.Skins.Length; i++)
        {
            if (!CharacterCatalog.IsOwned(i)) continue;
            y += 202f;
            bool selected = CharacterCatalog.Selected == i;
            if (DrawCharacterCard(new Rect(margin, y, btnW, 190f),
                CharacterCatalog.Skins[i].Name, "esqueleto",
                selected ? "ELEGIDO" : "EQUIPAR", selected))
            {
                CharacterCatalog.Selected = i;
            }
        }

        float infoX = UiScale.Width * 0.68f;
        float infoW = UiScale.Width * 0.28f;
        float iy = UiScale.Height * 0.20f;
        if (cardTexture != null)
            GUI.DrawTexture(new Rect(infoX, iy, infoW, 300f), cardTexture);
        bool isSkeleton = CharacterCatalog.Selected == 1;
        GUI.Label(new Rect(infoX + 18f, iy + 14f, infoW - 36f, 34f),
            isSkeleton ? "Esqueleto" : "Robert Smith",
            TextStyle(26, Color.white, true));
        GUI.Label(new Rect(infoX + 18f, iy + 52f, infoW - 36f, 24f),
            isSkeleton ? "El que volvio" : "Ciudadano de Cancun",
            TextStyle(17, new Color(1f, 0.75f, 0.75f), true));
        GUI.Label(new Rect(infoX + 18f, iy + 88f, infoW - 36f, 90f),
            isSkeleton
                ? "Nadie sabe de quien fueron estos huesos. " +
                  "Solo se sabe que camina, apunta y no piensa " +
                  "volver a la tumba."
                : "Programador de dia, sobreviviente de noche. " +
                  "Cuando el pueblo cayo, tomo su mochila y salio a " +
                  "defender su calle ronda tras ronda.",
            TextStyle(15, new Color(0.85f, 0.85f, 0.85f), false));
        GUI.Label(new Rect(infoX + 18f, iy + 190f, infoW - 36f, 24f),
            "Rango: " + RankSystem.CurrentName, TextStyle(16, Color.white, false));
        GUI.Label(new Rect(infoX + 18f, iy + 220f, infoW - 36f, 24f),
            "XP: " + PlayerProfile.ProfilePoints.ToString("N0") +
            "    Fichas: " + CharacterCatalog.Tokens,
            TextStyle(16, Color.white, false));

        if (GUI.Button(new Rect(margin, UiScale.Height * 0.88f, 240f, 54f), "VOLVER"))
            screen = Screen.Main;
        if (GUI.Button(new Rect(UiScale.Width * 0.68f, UiScale.Height * 0.88f,
            UiScale.Width * 0.28f, 54f), "TIENDA DE PERSONAJES"))
            screen = Screen.ProfileShop;
    }

    // Tarjeta de personaje dentro del menu de Oleadas.
    private void DrawCharacterCard(CharacterType type, float x, float y, float width, float height)
    {
        CharacterStats stats = PlayerProfile.GetStats(type);
        bool isSelected = PlayerProfile.SelectedCharacter == type;

        if (DrawCard(new Rect(x, y, width, height),
            isSelected ? "ELEGIDO" : "", stats.DisplayName, stats.Description, isSelected))
        {
            PlayerProfile.SelectedCharacter = type;
        }
    }

    // Tienda del perfil: personajes comprables con fichas.
    private void DrawProfileShop()
    {
        float margin = UiScale.Width * 0.06f;
        float width = UiScale.Width - margin * 2f;
        float y = UiScale.Height * 0.08f;

        DrawUserPanel(margin);
        y += 64f;
        GUI.Label(new Rect(margin, y, width, 42f),
            "TIENDA DE PERSONAJES", TextStyle(36, Color.white, true));
        y += 56f;
        GUI.Label(new Rect(margin, y, width, 30f),
            "Fichas: " + CharacterCatalog.Tokens + "   (10 por ronda, 25 por Jefe)",
            TextStyle(22, new Color(1f, 0.85f, 0.4f), true));
        y += 48f;

        float cardW = (width - 36f) / 4f;
        bool any = false;
        for (int i = 1; i < 2; i++)
        {
            if (CharacterCatalog.IsOwned(i)) continue;
            any = true;
            if (DrawCharacterCard(new Rect(margin, y, cardW, 300f),
                CharacterCatalog.Skins[i].Name, "esqueleto",
                CharacterCatalog.Skins[i].Price + " FICHAS", false))
            {
                CharacterCatalog.TryBuy(i);
            }
        }
        if (!any)
            GUI.Label(new Rect(margin, y, width, 30f),
                "Ya tienes todos los personajes. Equipalos en Personaje.",
                TextStyle(20, Color.white, false));
        y += 330f;

        if (GUI.Button(new Rect(margin, y, 260f, 52f), "VOLVER"))
        {
            screen = Screen.Main;
        }
    }

    // Configuracion: volumen, sensibilidad y controles.
    private void DrawSettings()
    {
        float margin = UiScale.Width * 0.06f;
        float width = UiScale.Width * 0.5f;
        float y = UiScale.Height * 0.14f;

        GUI.Label(new Rect(margin, y, width, 42f),
            "CONFIGURACION", TextStyle(36, Color.white, true));
        y += 70f;

        GUI.Label(new Rect(margin, y, width, 28f),
            "Volumen: " + Mathf.RoundToInt(GameSettings.Volume * 100f) + "%",
            TextStyle(20, Color.white, false));
        y += 36f;

        float newVolume = GUI.HorizontalSlider(
            new Rect(margin, y, width, 24f), GameSettings.Volume, 0f, 1f);
        if (!Mathf.Approximately(newVolume, GameSettings.Volume))
        {
            GameSettings.Volume = newVolume;
        }
        y += 54f;

        GUI.Label(new Rect(margin, y, width, 28f),
            "Sensibilidad: " + GameSettings.Sensitivity.ToString("0.0"),
            TextStyle(20, Color.white, false));
        y += 36f;

        float newSensitivity = GUI.HorizontalSlider(
            new Rect(margin, y, width, 24f), GameSettings.Sensitivity, 0.5f, 5f);
        if (!Mathf.Approximately(newSensitivity, GameSettings.Sensitivity))
        {
            GameSettings.Sensitivity = newSensitivity;
        }
        y += 70f;

        bool fullscreen = GUI.Toggle(new Rect(margin, y, 28f, 28f),
            UnityEngine.Screen.fullScreen, "");
        GUI.Label(new Rect(margin + 38f, y, width - 38f, 28f),
            "Pantalla completa", TextStyle(20, Color.white, false));
        if (fullscreen != UnityEngine.Screen.fullScreen) UnityEngine.Screen.fullScreen = fullscreen;
        y += 56f;

        if (GUI.Button(new Rect(margin, y, 260f, 52f), "CONTROLES"))
        {
            screen = Screen.Controls;
        }
        y += 68f;

        if (GUI.Button(new Rect(margin, y, 260f, 52f), "VOLVER"))
        {
            screen = Screen.Main;
        }
    }

    // Lista de controles.
    private void DrawControls()
    {
        float margin = UiScale.Width * 0.06f;
        float y = UiScale.Height * 0.14f;

        GUI.Label(new Rect(margin, y, 600f, 42f),
            "CONTROLES", TextStyle(36, Color.white, true));
        y += 64f;

        string controls =
            "WASD / Flechas - Moverse\n" +
            "Mouse - Mirar\n" +
            "Shift - Correr\n" +
            "Ctrl o C - Agacharse\n" +
            "Espacio - Saltar\n" +
            "Clic izquierdo - Disparar / usar consumible\n" +
            "Clic derecho - Apuntar\n" +
            "R - Recargar\n" +
            "1-5 o ruedita - Barra de espacios\n" +
            "E o B - Maquina expendedora\n" +
            "Q - Empujar zombie\n" +
            "V - Primera / tercera persona\n" +
            "T - Linterna\n" +
            "F - Admirar arma\n" +
            "Esc o P - Pausa";

        GUI.Label(new Rect(margin, y, 700f, 330f), controls, TextStyle(20, Color.white, false));
        y += 350f;

        if (GUI.Button(new Rect(margin, y, 260f, 52f), "VOLVER"))
        {
            screen = Screen.Settings;
        }
    }

    // Carga la escena Juego con progreso real y minimo de pantalla.
    private IEnumerator LoadGameRoutine()
    {
        isLoading = true;
        loadProgress = 0f;
        float startTime = Time.time;
        float minimumTime = 2.8f; // Que se vea cargar, no de golpe.

        string sceneName = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 0 ? "Pueblo" : "Contenedores";
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f || Time.time - startTime < minimumTime)
        {
            float realProgress = Mathf.Clamp01(operation.progress / 0.9f);
            float timeProgress = Mathf.Clamp01((Time.time - startTime) / minimumTime);
            // Avance suave: el menor entre carga real y tiempo minimo.
            float target = Mathf.Min(realProgress, timeProgress);
            loadProgress = Mathf.MoveTowards(loadProgress, target, Time.deltaTime * 0.45f);
            yield return null;
        }

        while (loadProgress < 1f)
        {
            loadProgress = Mathf.MoveTowards(loadProgress, 1f, Time.deltaTime * 0.8f);
            yield return null;
        }

        yield return new WaitForSeconds(0.35f);
        operation.allowSceneActivation = true;
    }

    // Pantalla de cargando centrada con barra, porcentaje y consejo.
    private void DrawLoading()
    {
        float centerY = UiScale.Height * 0.5f;

        GUIStyle headingStyle = TextStyle(42, Color.white, true);
        headingStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0f, centerY - 130f, UiScale.Width, 56f),
            "CARGANDO PARTIDA", headingStyle);

        CharacterStats selected = PlayerProfile.GetStats(PlayerProfile.SelectedCharacter);
        string[] difficulties = { "Facil", "Normal", "Pesadilla" };
        GUIStyle infoStyle = TextStyle(20, new Color(0.85f, 0.85f, 0.9f), false);
        infoStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0f, centerY - 68f, UiScale.Width, 30f),
            "Oleadas - " + (PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1 ? "Contenedores" : "Pueblo") + " - " + difficulties[Difficulty] + " - " + selected.DisplayName,
            infoStyle);

        float barWidth = Mathf.Min(560f, UiScale.Width * 0.7f);
        float barHeight = 26f;
        float x = (UiScale.Width - barWidth) * 0.5f;
        float y = centerY - 20f;

        GUIStyle barBack = new GUIStyle(GUI.skin.box);
        barBack.normal.background = cardTexture;
        GUI.Box(new Rect(x, y, barWidth, barHeight), "", barBack);

        GUIStyle barFill = new GUIStyle(GUI.skin.box);
        barFill.normal.background = accentTexture;
        GUI.Box(new Rect(x + 3f, y + 3f, (barWidth - 6f) * loadProgress, barHeight - 6f),
            "", barFill);

        GUI.Label(new Rect(0f, y + barHeight + 14f, UiScale.Width, 30f),
            Mathf.RoundToInt(loadProgress * 100f) + "%", infoStyle);

        string[] tips =
        {
            "Consejo: la tienda aparece lejos cada ronda, sigue la flecha verde.",
            "Consejo: los tambores rojos explotan en cadena, usalos con la horda cerca.",
            "Consejo: el Jefe llega cada 5 rondas e invoca corredores.",
            "Consejo: repara las barricadas desde la maquina expendedora."
        };
        int tipIndex = Mathf.FloorToInt(loadProgress * tips.Length) % tips.Length;
        GUI.Label(new Rect(0f, y + barHeight + 58f, UiScale.Width, 30f),
            tips[tipIndex], infoStyle);
    }
    // Pantalla de acceso: crear cuenta la primera vez, luego iniciar sesion.
    // Se guarda local con PlayerPrefs: sirve en Windows y en navegador.
    private void DrawLogin()
    {
        float width = Mathf.Min(440f, UiScale.Width * 0.8f);
        float x = (UiScale.Width - width) * 0.5f;
        float y = UiScale.Height * 0.22f;
        bool hasAccount = PlayerPrefs.HasKey("ZonaMuerta_Usuario");
        if (!loginModeSet)
        {
            // Con cuenta creada abre en Ingresar; sin cuenta, en Crear.
            loginCreateMode = !hasAccount;
            loginModeSet = true;
        }

        GUIStyle titleStyle = TextStyle(40, Color.white, true);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x, y, width, 52f), "ZONA MUERTA", titleStyle);
        y += 66f;

        GUIStyle subStyle = TextStyle(19, new Color(0.8f, 0.8f, 0.85f), false);
        subStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x, y, width, 28f),
            loginCreateMode ? "Crea tu usuario para empezar" : "Ingresa con tu cuenta",
            subStyle);
        y += 52f;

        GUI.Label(new Rect(x, y, width, 26f), "Usuario", TextStyle(18, Color.white, true));
        y += 30f;
        loginUser = GUI.TextField(new Rect(x, y, width, 42f), loginUser, 24);
        y += 58f;

        GUI.Label(new Rect(x, y, width, 26f), "Contrasena", TextStyle(18, Color.white, true));
        y += 30f;
        loginPassword = GUI.PasswordField(new Rect(x, y, width, 42f), loginPassword, '*', 32);
        y += 62f;

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 22;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.normal.background = accentTexture;
        buttonStyle.hover.background = accentTexture;
        buttonStyle.normal.textColor = Color.white;

        string buttonText = loginCreateMode ? "CREAR USUARIO" : "INGRESAR";
        if (GUI.Button(new Rect(x, y, width, 54f), buttonText, buttonStyle))
        {
            TryLogin(!loginCreateMode);
        }
        y += 66f;

        // Abajo: cambiar entre crear usuario e ingresar.
        GUIStyle tabStyle = new GUIStyle(GUI.skin.button);
        tabStyle.fontSize = 17;
        tabStyle.fontStyle = FontStyle.Bold;
        tabStyle.normal.textColor = Color.white;
        tabStyle.hover.textColor = Color.white;

        float tabWidth = (width - 14f) * 0.5f;
        tabStyle.normal.background = loginCreateMode ? accentTexture : cardTexture;
        tabStyle.hover.background = accentTexture;
        if (GUI.Button(new Rect(x, y, tabWidth, 44f), "Crear usuario", tabStyle))
        {
            loginCreateMode = true;
            loginMessage = "";
        }

        tabStyle.normal.background = !loginCreateMode ? accentTexture : cardTexture;
        if (GUI.Button(new Rect(x + tabWidth + 14f, y, tabWidth, 44f), "Ingresar", tabStyle))
        {
            loginCreateMode = false;
            loginMessage = "";
        }
        y += 58f;

        // Invitado sin cuenta y borrado de cuenta local si olvido la clave.
        if (GUI.Button(new Rect(x, y, tabWidth, 44f), "Entrar como invitado", tabStyle))
        {
            PlayerPrefs.SetInt("ZonaMuerta_Invitado", 1);
            PlayerPrefs.Save();
            StartCoroutine(SessionLoadingRoutine());
        }
        if (hasAccount && GUI.Button(new Rect(x + tabWidth + 14f, y, tabWidth, 44f),
            "Borrar cuenta local", tabStyle))
        {
            PlayerPrefs.DeleteKey("ZonaMuerta_Usuario");
            PlayerPrefs.DeleteKey("ZonaMuerta_ClaveHash");
            PlayerPrefs.Save();
            loginCreateMode = true;
            loginMessage = "Cuenta borrada. Crea una nueva.";
        }
        y += 58f;

        if (!string.IsNullOrEmpty(loginMessage))
        {
            GUIStyle messageStyle = TextStyle(17, new Color(1f, 0.6f, 0.55f), true);
            messageStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x, y, width, 28f), loginMessage, messageStyle);
        }
    }

    // Valida o crea la cuenta local y pasa a la carga de sesion.
    private void TryLogin(bool hasAccount)
    {
        string user = loginUser.Trim();
        if (user.Length < 3 || loginPassword.Length < 4)
        {
            loginMessage = "Usuario minimo 3 letras, contrasena minimo 4.";
            return;
        }

        string hash = HashPassword(loginPassword);
        if (!hasAccount && PlayerPrefs.HasKey("ZonaMuerta_Usuario"))
        {
            loginMessage = "Ya tienes una cuenta en este equipo, usa Ingresar.";
            return;
        }
        if (hasAccount && !PlayerPrefs.HasKey("ZonaMuerta_Usuario"))
        {
            loginMessage = "Todavia no tienes cuenta, usa Crear usuario.";
            return;
        }
        if (hasAccount)
        {
            string savedUser = PlayerPrefs.GetString("ZonaMuerta_Usuario", "");
            string savedHash = PlayerPrefs.GetString("ZonaMuerta_ClaveHash", "");
            if (user != savedUser || hash != savedHash)
            {
                loginMessage = "Usuario o contrasena incorrectos.";
                return;
            }
        }
        else
        {
            PlayerPrefs.SetString("ZonaMuerta_Usuario", user);
            PlayerPrefs.SetString("ZonaMuerta_ClaveHash", hash);
            PlayerPrefs.SetInt("ZonaMuerta_DineroHistoria", 0);
            PlayerPrefs.Save();
        }

        PlayerPrefs.SetInt("ZonaMuerta_Invitado", 0);
        PlayerPrefs.Save();
        loginPassword = "";
        loginMessage = "";
        StartCoroutine(SessionLoadingRoutine());
    }

    // Hash SHA256: la contrasena nunca se guarda en texto plano.
    private string HashPassword(string password)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            StringBuilder builder = new StringBuilder();
            foreach (byte b in bytes) builder.Append(b.ToString("x2"));
            return builder.ToString();
        }
    }

    // Carga breve tras iniciar sesion antes del menu principal.
    private IEnumerator SessionLoadingRoutine()
    {
        sessionLoading = true;
        sessionProgress = 0f;
        while (sessionProgress < 1f)
        {
            sessionProgress = Mathf.MoveTowards(
                sessionProgress, 1f, Time.deltaTime * 0.55f);
            yield return null;
        }
        sessionLoading = false;
        sessionActive = true;
        PlayerPrefs.SetInt("ZonaMuerta_SesionActiva", 1);
        PlayerPrefs.Save();
        screen = Screen.Main;
    }

    // Pantalla de carga de sesion centrada.
    private void DrawSessionLoading()
    {
        float centerY = UiScale.Height * 0.5f;
        string user = PlayerPrefs.GetInt("ZonaMuerta_Invitado", 0) == 1 ? "Invitado" : PlayerPrefs.GetString("ZonaMuerta_Usuario", "");

        GUIStyle headingStyle = TextStyle(36, Color.white, true);
        headingStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0f, centerY - 110f, UiScale.Width, 48f),
            "Bienvenido, " + user, headingStyle);

        float barWidth = Mathf.Min(520f, UiScale.Width * 0.7f);
        float x = (UiScale.Width - barWidth) * 0.5f;
        float y = centerY - 30f;

        GUIStyle barBack = new GUIStyle(GUI.skin.box);
        barBack.normal.background = cardTexture;
        GUI.Box(new Rect(x, y, barWidth, 24f), "", barBack);

        GUIStyle barFill = new GUIStyle(GUI.skin.box);
        barFill.normal.background = accentTexture;
        GUI.Box(new Rect(x + 3f, y + 3f, (barWidth - 6f) * sessionProgress, 18f),
            "", barFill);

        GUIStyle infoStyle = TextStyle(19, new Color(0.85f, 0.85f, 0.9f), false);
        infoStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0f, y + 40f, UiScale.Width, 28f),
            "Cargando tu perfil... " + Mathf.RoundToInt(sessionProgress * 100f) + "%",
            infoStyle);
    }
}

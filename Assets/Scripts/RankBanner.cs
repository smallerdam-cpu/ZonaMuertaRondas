using UnityEngine;

// Aviso en pantalla al subir de rango, estilo clasico: icono, texto y
// nombre del rango nuevo. Clase propia, se crea sola en partida.
public class RankBanner : MonoBehaviour
{
    private string rankName;
    private Texture2D icon;
    private float hideAt;
    private GUIStyle titleStyle;
    private GUIStyle rankStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject obj = new GameObject("RankBanner");
        DontDestroyOnLoad(obj);
        obj.AddComponent<RankBanner>();
    }

    // Revisa cada segundo si el rango subio.
    private float nextCheck;
    private void Update()
    {
#if UNITY_EDITOR
        // Solo en el editor: F8 suma 100 fichas para pruebas.
        if (Input.GetKeyDown(KeyCode.F8))
        {
            CharacterCatalog.AddTokens(100);
            Debug.Log("Fichas de prueba: " + CharacterCatalog.Tokens);
        }
        // Solo en el editor: F9 resetea rango y nivel a cero.
        if (Input.GetKeyDown(KeyCode.F9))
        {
            PlayerPrefs.DeleteKey("ZonaMuerta_PuntosPerfil");
            PlayerPrefs.SetInt("ZonaMuerta_UltimoRango", 0);
            PlayerPrefs.DeleteKey("ZonaMuerta_Fichas");
            PlayerPrefs.DeleteKey("ZonaMuerta_PersonajesComprados");
            PlayerPrefs.DeleteKey("ZonaMuerta_PersonajeAspecto");
            PlayerPrefs.DeleteKey("ZonaMuerta_DineroHistoria");
            PlayerPrefs.Save();
            Debug.Log("Perfil reseteado: XP, fichas y personajes a cero.");
        }
        // F10 prueba el aviso en el centro sin subir de rango.
        if (Input.GetKeyDown(KeyCode.F10))
        {
            rankName = RankSystem.CurrentName;
            icon = Resources.Load<Texture2D>("rangos/rango-" +
                RankSystem.CurrentIndex.ToString("00"));
            hideAt = Time.unscaledTime + 4f;
        }
#endif
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1f;
        string newRank;
        if (!RankSystem.ConsumeRankUp(out newRank)) return;
        rankName = newRank;
        icon = Resources.Load<Texture2D>("rangos/rango-" +
            RankSystem.CurrentIndex.ToString("00"));
        hideAt = Time.unscaledTime + 4f;
    }

    // Dibuja el aviso centrado arriba.
    private void OnGUI()
    {
        UiScale.Apply();
        if (rankName == null || Time.unscaledTime > hideAt) return;
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = Color.white;
            rankStyle = new GUIStyle(titleStyle) { fontSize = 20 };
            rankStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        }
        // Centro de pantalla: solo icono del rango y su nombre abajo.
        float w = 220f, x = (UiScale.Width - w) / 2f;
        float y = UiScale.Height * 0.16f;
        if (icon != null) GUI.DrawTexture(new Rect(x + w / 2f - 29f, y, 58f, 58f), icon);
        GUI.Label(new Rect(x, y + 62f, w, 30f), rankName, rankStyle);
    }
}

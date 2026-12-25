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
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1f;
        string newRank;
        if (!RankSystem.ConsumeRankUp(out newRank)) return;
        rankName = newRank;
        icon = Resources.Load<Texture2D>("Rangos/rango-" +
            RankSystem.CurrentIndex.ToString("00"));
        hideAt = Time.unscaledTime + 4f;
    }

    // Dibuja el aviso centrado arriba.
    private void OnGUI()
    {
        if (rankName == null || Time.unscaledTime > hideAt) return;
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = Color.white;
            rankStyle = new GUIStyle(titleStyle) { fontSize = 30 };
            rankStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        }
        float w = 420f, x = (Screen.width - w) / 2f;
        GUI.Box(new Rect(x, 60f, w, 150f), "");
        if (icon != null) GUI.DrawTexture(new Rect(x + w / 2f - 32f, 68f, 64f, 64f), icon);
        GUI.Label(new Rect(x, 132f, w, 30f), "HAS SUBIDO DE RANGO", titleStyle);
        GUI.Label(new Rect(x, 160f, w, 40f), rankName, rankStyle);
    }
}

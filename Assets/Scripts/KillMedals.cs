using UnityEngine;

// Medallas de baja (Kill Medals): multibajas x2-x5, Masacre, Headshot,
// Explosiva, Ultima bala, Tiro lejano y Cazador de Jefes.
// Clase propia, se crea sola. Iconos en Assets/Resources/medallas.
public class KillMedals : MonoBehaviour
{
    // Contexto del ultimo disparo, lo escriben WeaponController y ExplosionDamage.
    public static float LastShotDistance;
    public static int LastShotAmmoLeft = -1;
    public static float LastExplosionTime = -99f;

    private static KillMedals instance;
    private string[] current;
    private Texture2D icon;
    private float hideAt;
    private GUIStyle style;
    private int chain;
    private float lastKillTime = -99f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject obj = new GameObject("KillMedals");
        DontDestroyOnLoad(obj);
        instance = obj.AddComponent<KillMedals>();
    }

    // EconomyManager avisa cada baja con tipo y headshot.
    public static void NotifyKill(ZombieType type, bool headshot)
    {
        if (instance == null) Create();
        instance.Register(type, headshot);
    }

    // Decide que medallas gano esta baja y las encola.
    private void Register(ZombieType type, bool headshot)
    {
        chain = Time.time - lastKillTime <= 3f ? chain + 1 : 1;
        lastKillTime = Time.time;

        if (headshot) Enqueue("medalla-headshot", "HEADSHOT");
        if (Time.time - LastExplosionTime < 0.5f) Enqueue("medalla-explosiva", "EXPLOSIVA");
        if (LastShotAmmoLeft == 0 && Time.time - LastExplosionTime >= 0.5f)
            Enqueue("medalla-ultima-bala", "ULTIMA BALA");
        if (LastShotDistance >= 30f) Enqueue("medalla-tiro-lejano", "TIRO LEJANO");
        if (type == ZombieType.Jefe) Enqueue("medalla-jefe", "CAZADOR DE JEFES");

        // La multibaja va al final: corta a la anterior y se queda.
        if (chain == 2) Enqueue("medalla-x2", "x2 DOBLE");
        else if (chain == 3) Enqueue("medalla-x3", "x3 TRIPLE");
        else if (chain == 4) Enqueue("medalla-x4", "x4 CUADRUPLE");
        else if (chain == 5) Enqueue("medalla-x5", "x5 QUINTUPLE");
        else if (chain == 10) Enqueue("medalla-masacre", "MASACRE");
    }

    private void Enqueue(string file, string label)
    {
        // Corte inmediato: la medalla nueva reemplaza a la anterior,
        // sin cola y sin continuidad. Cada icono hace su corte.
        current = new[] { file, label };
        icon = Resources.Load<Texture2D>("medallas/" + file);
        hideAt = Time.unscaledTime + 1.5f;
    }

    // La medalla se apaga sola al terminar su tiempo.
    private void Update()
    {
        if (current != null && Time.unscaledTime >= hideAt) current = null;
    }

    // Dibuja a la izquierda, a media altura de la camara.
    private void OnGUI()
    {
        UiScale.Apply();
        if (current == null) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            { fontSize = 20, fontStyle = FontStyle.Bold };
            style.normal.textColor = new Color(1f, 0.85f, 0.3f);
        }
        float x = 24f, y = Screen.height * 0.42f;
        if (icon != null) GUI.DrawTexture(new Rect(x, y, 84f, 84f), icon);
        GUI.Label(new Rect(x, y + 86f, 260f, 28f), current[1], style);
    }
}

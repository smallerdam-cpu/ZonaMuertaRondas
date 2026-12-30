using System;
using UnityEngine;

// Vida y armadura del jugador.
// Va en el GameObject "Jugador" junto con PlayerController y WeaponController.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f; // Vida maxima.
    [SerializeField] private float maxArmor = 100f; // Armadura maxima comprable.

    private float currentHealth; // Vida actual.
    private float currentArmor; // Armadura actual.
    private float damageFlash; // Rojo fuerte justo al recibir dano, baja solo.

    // Se avisa cuando el jugador muere.
    public event Action OnDied;

    // Vida actual.
    public float CurrentHealth
    {
        get { return currentHealth; }
    }

    // Vida maxima.
    public float MaxHealth
    {
        get { return maxHealth; }
    }

    // Armadura actual.
    public float CurrentArmor
    {
        get { return currentArmor; }
    }

    // True si el jugador murio.
    public bool IsDead
    {
        get { return currentHealth <= 0f; }
    }

    // Inicia con vida completa y sin armadura.
    private void Awake()
    {
        currentHealth = maxHealth;
        currentArmor = 0f;
    }

    // Aplica vida y armadura del personaje elegido al iniciar.
    public void ConfigureCharacter(float newMaxHealth, float startArmor)
    {
        maxHealth = Mathf.Max(1f, newMaxHealth);
        currentHealth = maxHealth;
        currentArmor = Mathf.Clamp(startArmor, 0f, maxArmor);
    }

    // Recibe dano: la armadura absorbe la mitad hasta acabarse.
    public void TakeDamage(float amount, Vector3 hitPoint, bool isHeadshot)
    {
        if (IsDead || amount <= 0f)
        {
            return;
        }

        float remainingDamage = amount;

        if (currentArmor > 0f)
        {
            float absorbed = Mathf.Min(currentArmor, amount * 0.5f);
            currentArmor -= absorbed;
            remainingDamage -= absorbed;
        }

        currentHealth = Mathf.Max(0f, currentHealth - remainingDamage);
        damageFlash = Mathf.Clamp01(damageFlash + amount / 35f);
        if (AudioManager.Instance != null)
        {
            if (IsDead) AudioManager.Instance.PlayerDeath();
            else AudioManager.Instance.PlayerHurt();
        }

        if (IsDead)
        {
            Debug.Log("Jugador muerto. La pantalla de fin de partida llega en el paso de HUD y menu.");
            OnDied?.Invoke();
        }
    }

    // Cura al jugador sin pasar su vida maxima. Lo usara el botiquin.
    public void Heal(float amount)
    {
        if (!IsDead && amount > 0f)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        }
    }

    // Agrega armadura sin pasar el maximo. Lo usara la tienda.
    public void AddArmor(float amount)
    {
        if (!IsDead && amount > 0f)
        {
            currentArmor = Mathf.Min(maxArmor, currentArmor + amount);
        }
    }

    // Baja el destello rojo con el tiempo.
    private void Update()
    {
        damageFlash = Mathf.Max(0f, damageFlash - Time.deltaTime * 1.4f);
    }

    // Pantalla roja segun dano y vida restante, mas vida y armadura.
    private void OnGUI()
    {
        UiScale.Apply();

        float healthRatio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        float lowHealthRed = healthRatio < 0.55f
            ? (0.55f - healthRatio) / 0.55f * 0.45f
            : 0f;
        float pulse = healthRatio < 0.3f && !IsDead
            ? (Mathf.Sin(Time.time * 6f) * 0.5f + 0.5f) * 0.12f
            : 0f;
        float redAlpha = IsDead ? 0.75f : Mathf.Clamp01(damageFlash * 0.55f + lowHealthRed + pulse);
        if (redAlpha > 0.01f)
        {
            GUI.color = new Color(0.75f, 0f, 0f, redAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, UiScale.Height), Texture2D.whiteTexture);
        }

        DrawHudPanel(healthRatio);
    }

    private GUIStyle hudStyle;
    private Texture2D rankIcon;
    private int rankIconIndex = -1;

    // Barra de color sobre fondo oscuro.
    private void DrawBar(Rect rect, float ratio, Color color)
    {
        GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.9f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(ratio), rect.height),
            Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // Panel abajo a la izquierda: rango, vida, escudo, usuario y XP.
    private void DrawHudPanel(float healthRatio)
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label)
            { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            hudStyle.normal.textColor = Color.white;
        }
        int rank = RankSystem.CurrentIndex;
        if (rankIconIndex != rank)
        {
            rankIconIndex = rank;
            rankIcon = Resources.Load<Texture2D>("rangos/rango-" + rank.ToString("00"));
        }
        float x = 14f, y = UiScale.Height - 128f;
        GUI.color = new Color(0.05f, 0.05f, 0.07f, 0.85f);
        GUI.DrawTexture(new Rect(x, y, 292f, 114f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (rankIcon != null) GUI.DrawTexture(new Rect(x + 6f, y + 6f, 52f, 52f), rankIcon);
        GUI.Label(new Rect(x + 64f, y + 2f, 220f, 18f),
            "+" + Mathf.CeilToInt(currentHealth), hudStyle);
        DrawBar(new Rect(x + 64f, y + 21f, 220f, 13f), healthRatio, new Color(0.85f, 0.15f, 0.15f));
        DrawBar(new Rect(x + 64f, y + 37f, 220f, 10f),
            maxArmor > 0f ? currentArmor / maxArmor : 0f, new Color(0.2f, 0.5f, 0.95f));
        string user = PlayerPrefs.GetString("ZonaMuerta_Usuario", "Invitado");
        GUI.Label(new Rect(x + 64f, y + 50f, 220f, 18f),
            (IsDead ? "MUERTO  " : "") + user + "  -  " + RankSystem.CurrentName, hudStyle);
        int xp = PlayerProfile.ProfilePoints;
        int req = RankSystem.RequiredAt(rank);
        int next = rank + 1 < RankSystem.Count ? RankSystem.RequiredAt(rank + 1) : req;
        float progress = next > req ? Mathf.Clamp01((float)(xp - req) / (next - req)) : 1f;
        DrawBar(new Rect(x + 8f, y + 74f, 276f, 10f), progress, new Color(0.95f, 0.8f, 0.2f));
        GUI.Label(new Rect(x + 8f, y + 88f, 276f, 20f),
            rank + 1 < RankSystem.Count
                ? "Sig. " + RankSystem.NameAt(rank + 1) + "  " +
                  xp.ToString("N0") + " / " + next.ToString("N0") + " XP"
                : "Rango maximo", hudStyle);
    }
}

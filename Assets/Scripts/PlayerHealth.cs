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

        GUI.color = IsDead ? Color.red : Color.white;
        string healthText = IsDead
            ? "MUERTO"
            : "Vida " + Mathf.CeilToInt(currentHealth) + "   Armadura " + Mathf.CeilToInt(currentArmor);
        if (healthLabelStyle == null)
        {
            healthLabelStyle = new GUIStyle(GUI.skin.label);
            healthLabelStyle.fontSize = 18;
            healthLabelStyle.fontStyle = FontStyle.Bold;
        }
        GUI.Label(new Rect(20f, UiScale.Height - 50f, 360f, 30f), healthText, healthLabelStyle);
    }

    private GUIStyle healthLabelStyle;
}

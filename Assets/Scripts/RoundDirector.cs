using System;
using UnityEngine;

// Director de rondas con dinamica Presion y Botin.
// Tu racha de bajas sube el multiplicador de botin, pero tambien la presion:
// los zombies aparecen mas rapido y salen mas especiales.
public class RoundDirector : MonoBehaviour
{
    // Acceso global para economia y tienda.
    public static RoundDirector Instance { get; private set; }

    // Estados de la partida.
    private enum DirectorState
    {
        Preparacion,
        Ronda,
        Descanso
    }

    [Header("Tiempos")]
    [SerializeField] private float preparationTime = 5f; // Segundos antes de la ronda 1.
    [SerializeField] private float restTime = 15f; // Tiempo de compra entre rondas.

    [Header("Presion y Botin")]
    [SerializeField] private float streakWindow = 4f; // Segundos para mantener la racha.
    [SerializeField] private float pressurePerKill = 0.05f; // Presion extra por baja en racha.
    [SerializeField] private float maxPressure = 2f; // Multiplicador maximo.

    private DirectorState state; // Estado actual.
    private float stateTimer; // Tiempo restante del estado.
    private float nextSpawnTime; // Momento de la siguiente aparicion.
    private int currentRound; // Ronda actual.
    private int zombiesToSpawn; // Zombies que faltan por aparecer.
    private int zombiesKilledThisRound; // Bajas de la ronda.
    private int killStreak; // Racha actual de bajas.
    private float streakTimer; // Tiempo para perder la racha.
    private float pressureMultiplier = 1f; // Multiplicador de presion y botin.
    private bool bossPending; // True si esta ronda toca Jefe.
    private bool bossSpawned; // True si el Jefe ya aparecio.

    // Se avisa al completar una ronda para pagar el bono.
    public event Action<int> OnRoundCompleted;

    // Se avisa al empezar una ronda para el aviso en pantalla.
    public event Action<int, bool> OnRoundStarted;

    // Ronda actual.
    public int CurrentRound
    {
        get { return currentRound; }
    }

    // True durante el descanso de compra entre rondas.
    public bool IsRestTime
    {
        get { return state == DirectorState.Descanso; }
    }

    // Multiplicador de botin que la economia aplicara a cada baja.
    public float LootMultiplier
    {
        get { return pressureMultiplier; }
    }

    // Racha actual de bajas.
    public int KillStreak
    {
        get { return killStreak; }
    }

    // Zombies vivos mas los que faltan por aparecer.
    public int ZombiesRemaining
    {
        get
        {
            int active = ZombiePool.Instance != null ? ZombiePool.Instance.ActiveZombieCount : 0;
            return zombiesToSpawn + active;
        }
    }

    // Registra el acceso global antes de que otros sistemas lo busquen.
    private void Awake()
    {
        Instance = this;
    }

    // Prepara la partida y escucha las bajas del pool.
    private void Start()
    {
        state = DirectorState.Preparacion;
        stateTimer = preparationTime;
        currentRound = 0;

        if (ZombiePool.Instance != null)
        {
            ZombiePool.Instance.OnZombieKilled += HandleZombieKilled;
        }
    }

    // Deja de escuchar bajas al destruirse.
    private void OnDestroy()
    {
        if (ZombiePool.Instance != null)
        {
            ZombiePool.Instance.OnZombieKilled -= HandleZombieKilled;
        }
    }

    // Avanza estados, apariciones y racha cada frame.
    private void Update()
    {
        UpdateStreak();

        switch (state)
        {
            case DirectorState.Preparacion:
            case DirectorState.Descanso:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    StartNextRound();
                }
                break;

            case DirectorState.Ronda:
                UpdateSpawning();
                CheckRoundEnd();
                break;
        }
    }

    // Inicia la siguiente ronda con dificultad escalada.
    private void StartNextRound()
    {
        currentRound++;
        bossPending = currentRound % 5 == 0;
        bossSpawned = false;
        zombiesToSpawn = Mathf.RoundToInt((10 + currentRound * 6) * DifficultyCountMultiplier());

        // En ronda de Jefe hay menos escolta para que el duelo respire.
        if (bossPending)
        {
            zombiesToSpawn = Mathf.CeilToInt(zombiesToSpawn * 0.5f);
        }
        zombiesKilledThisRound = 0;
        state = DirectorState.Ronda;
        nextSpawnTime = Time.time + 1f;
        Debug.Log("Ronda " + currentRound + ": " + zombiesToSpawn + " zombies" + (bossPending ? " + JEFE" : "") + ".");
        OnRoundStarted?.Invoke(currentRound, bossPending);
        if (AudioManager.Instance != null)
        {
            if (bossPending) AudioManager.Instance.BossRoar();
            else AudioManager.Instance.WaveStart();
        }
    }

    // Aparece zombies respetando tope activo, intervalo y presion.
    private void UpdateSpawning()
    {
        if (zombiesToSpawn <= 0 || ZombiePool.Instance == null)
        {
            return;
        }

        int maxActive = Mathf.Min(8 + currentRound * 2, 24);

        if (ZombiePool.Instance.ActiveZombieCount >= maxActive)
        {
            return;
        }

        if (Time.time < nextSpawnTime)
        {
            return;
        }

        float baseInterval = Mathf.Max(0.6f, 2.2f - currentRound * 0.12f);
        nextSpawnTime = Time.time + baseInterval / pressureMultiplier;

        float health = (80f + currentRound * 20f) * DifficultyHealthMultiplier();
        float speed = Mathf.Min(2f + currentRound * 0.08f, 3.4f);

        // El Jefe entra primero; la escolta aparece despues.
        if (bossPending && !bossSpawned)
        {
            if (ZombiePool.Instance.SpawnZombie(ZombieType.Jefe, health, speed))
            {
                bossSpawned = true;
            }
            return;
        }

        ZombieType type = ChooseZombieType();

        if (ZombiePool.Instance.SpawnZombie(type, health, speed))
        {
            zombiesToSpawn--;
        }
    }

    // Elige tipo de zombie: especiales desde ronda 2 y mas con presion.
    private ZombieType ChooseZombieType()
    {
        if (currentRound < 2)
        {
            return ZombieType.Normal;
        }

        float specialChance = Mathf.Min(0.12f + currentRound * 0.02f, 0.4f) * pressureMultiplier * DifficultySpecialMultiplier();

        if (UnityEngine.Random.value > specialChance)
        {
            return ZombieType.Normal;
        }

        int specialIndex = UnityEngine.Random.Range(0, 5);
        switch (specialIndex)
        {
            case 0: return ZombieType.Corredor;
            case 1: return ZombieType.Bruto;
            case 2: return ZombieType.Saltador;
            case 3: return ZombieType.Escupidor;
            default: return ZombieType.Explosivo;
        }
    }

    // Termina la ronda cuando no quedan zombies por aparecer ni vivos.
    private void CheckRoundEnd()
    {
        if (zombiesToSpawn > 0)
        {
            return;
        }

        if (ZombiePool.Instance != null && ZombiePool.Instance.ActiveZombieCount > 0)
        {
            return;
        }

        Debug.Log("Ronda " + currentRound + " completada.");
        OnRoundCompleted?.Invoke(currentRound);
        if (AudioManager.Instance != null) AudioManager.Instance.WaveCleared();
        state = DirectorState.Descanso;
        stateTimer = restTime;
        killStreak = 0;
        pressureMultiplier = 1f;
    }

    // Cada baja alimenta la racha y sube presion y botin.
    private void HandleZombieKilled(ZombieType type, bool wasHeadshot)
    {
        zombiesKilledThisRound++;
        killStreak++;
        streakTimer = streakWindow;
        pressureMultiplier = Mathf.Min(1f + killStreak * pressurePerKill, maxPressure);
    }

    // La racha se pierde si pasa la ventana sin bajas.
    private void UpdateStreak()
    {
        if (killStreak <= 0)
        {
            return;
        }

        streakTimer -= Time.deltaTime;

        if (streakTimer <= 0f)
        {
            killStreak = 0;
            pressureMultiplier = 1f;
        }
    }

    // Nombre de la fase de intensidad para el HUD temporal.
    private string GetIntensityPhase()
    {
        if (state != DirectorState.Ronda)
        {
            return "Calma";
        }

        int active = ZombiePool.Instance != null ? ZombiePool.Instance.ActiveZombieCount : 0;

        if (pressureMultiplier >= 1.5f || active >= 14)
        {
            return "Pico de horda";
        }

        if (active >= 7)
        {
            return "Subida";
        }

        return "Calma";
    }

    private GUIStyle hudStyle;

    // Dibuja ronda, restantes, presion y fase hasta el HUD definitivo.
    private void OnGUI()
    {
        UiScale.Apply();
        GUI.color = Color.white;
        string text;

        if (state == DirectorState.Ronda)
        {
            text = "Ronda " + currentRound + (bossPending ? " JEFE" : "") +
                   "   Zombies: " + ZombiesRemaining +
                   "   " + GetIntensityPhase() +
                   "   Presion x" + pressureMultiplier.ToString("0.00") +
                   "   Racha " + killStreak;
        }
        else
        {
            text = "Ronda " + (currentRound + 1) + " en " + Mathf.CeilToInt(stateTimer) +
                   "s   Tiempo de compra";
        }

        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label);
            hudStyle.fontSize = 17;
            hudStyle.fontStyle = FontStyle.Bold;
        }
        GUI.Label(new Rect(20f, 14f, 760f, 30f), text, hudStyle);
    }
    // Dificultad elegida en el menu de Oleadas: 0 Facil, 1 Normal, 2 Pesadilla.
    private int Difficulty()
    {
        return PlayerPrefs.GetInt("ZonaMuerta_Dificultad", 1);
    }

    private float DifficultyHealthMultiplier()
    {
        return Difficulty() == 0 ? 0.75f : Difficulty() == 2 ? 1.4f : 1f;
    }

    private float DifficultyCountMultiplier()
    {
        return Difficulty() == 0 ? 0.8f : Difficulty() == 2 ? 1.25f : 1f;
    }

    private float DifficultySpecialMultiplier()
    {
        return Difficulty() == 0 ? 0.6f : Difficulty() == 2 ? 1.5f : 1f;
    }
}

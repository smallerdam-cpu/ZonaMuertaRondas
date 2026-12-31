using UnityEngine;

// Economia de la partida: dinero para gastar y puntos de marcador.
// Paga por cada baja, con bono por headshot, especial y Jefe,
// multiplicado por la Presion y Botin del director de rondas.
// Va en un GameObject vacio llamado "Economia".
public class EconomyManager : MonoBehaviour
{
    // Acceso global para la tienda.
    public static EconomyManager Instance { get; private set; }

    [Header("Dinero inicial")]
    [SerializeField] private int startingMoney = 800; // Dinero al empezar.

    [Header("Pago por baja")]
    [SerializeField] private int normalKillMoney = 60; // Zombie normal.
    [SerializeField] private int specialKillMoney = 250; // Zombie especial.
    [SerializeField] private int bossKillMoney = 1500; // Jefe.
    [SerializeField] private int headshotBonusMoney = 40; // Bono headshot.

    [Header("Puntos por baja")]
    [SerializeField] private int normalKillPoints = 100; // Zombie normal.
    [SerializeField] private int specialKillPoints = 300; // Zombie especial.
    [SerializeField] private int bossKillPoints = 2000; // Jefe.
    [SerializeField] private int headshotBonusPoints = 50; // Bono headshot.

    private int money; // Dinero actual.
    private int points; // Puntos totales.
    private int totalKills; // Bajas totales de la partida.

    // Dinero actual para HUD y tienda.
    public int Money
    {
        get { return money; }
    }

    // Puntos totales para HUD.
    public int Points
    {
        get { return points; }
    }

    // Bajas totales para HUD y fin de partida.
    public int TotalKills
    {
        get { return totalKills; }
    }

    // Prepara la economia antes de la partida.
    private void Awake()
    {
        Instance = this;
        money = startingMoney;
    }

    // Se suscribe a bajas y fin de ronda cuando todo ya existe.
    private void Start()
    {
        if (ZombiePool.Instance != null)
        {
            ZombiePool.Instance.OnZombieKilled += HandleZombieKilled;
        }

        if (RoundDirector.Instance != null)
        {
            RoundDirector.Instance.OnRoundCompleted += HandleRoundCompleted;
        }
    }

    // Se desuscribe al salir de la escena.
    private void OnDestroy()
    {
        if (ZombiePool.Instance != null)
        {
            ZombiePool.Instance.OnZombieKilled -= HandleZombieKilled;
        }

        if (RoundDirector.Instance != null)
        {
            RoundDirector.Instance.OnRoundCompleted -= HandleRoundCompleted;
        }

        PlayerProfile.Flush();
    }

    // Paga la baja segun tipo, headshot y multiplicador de presion.
    private void HandleZombieKilled(ZombieType type, bool wasHeadshot)
    {
        totalKills++;

        int moneyReward;
        int pointsReward;

        if (type == ZombieType.Jefe)
        {
            moneyReward = bossKillMoney;
            pointsReward = bossKillPoints;
        }
        else if (type == ZombieType.Normal)
        {
            moneyReward = normalKillMoney;
            pointsReward = normalKillPoints;
        }
        else
        {
            moneyReward = specialKillMoney;
            pointsReward = specialKillPoints;
        }

        if (wasHeadshot)
        {
            moneyReward += headshotBonusMoney;
            pointsReward += headshotBonusPoints;
        }

        float multiplier = RoundDirector.Instance != null
            ? RoundDirector.Instance.LootMultiplier
            : 1f;

        money += Mathf.RoundToInt(moneyReward * multiplier);
        int earnedPoints = Mathf.RoundToInt(pointsReward * multiplier);
        points += earnedPoints;
        PlayerProfile.AddProfilePoints(earnedPoints, false);
        DamagePopups.ShowPoints(earnedPoints);
        KillMedals.NotifyKill(type, wasHeadshot);
        if (type == ZombieType.Jefe) CharacterCatalog.AddTokens(25); // Fichas por Jefe.
    }

    // Bono por completar la ronda.
    private void HandleRoundCompleted(int round)
    {
        money += 500 + round * 50;
        int earnedPoints = 250 + round * 25;
        points += earnedPoints;
        PlayerProfile.AddProfilePoints(earnedPoints, true);
        CharacterCatalog.AddTokens(10); // Fichas por ronda completada.
    }

    // True si alcanza para pagar ese precio.
    public bool CanAfford(int price)
    {
        return money >= price;
    }

    // Cobra si alcanza; devuelve true si la compra se hizo.
    public bool SpendMoney(int price)
    {
        if (price < 0 || money < price)
        {
            return false;
        }

        money -= price;
        return true;
    }

    private GUIStyle hudStyle;

    // HUD temporal de dinero y puntos arriba a la izquierda.
    private void OnGUI()
    {
        UiScale.Apply();
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label);
            hudStyle.fontSize = 20;
            hudStyle.fontStyle = FontStyle.Bold;
            hudStyle.normal.textColor = Color.white;
        }

        string text = "$" + money + "    Puntos: " + points + "    Bajas: " + totalKills;
        GUI.Label(new Rect(16f, 44f, 560f, 30f), text, hudStyle);
    }
}

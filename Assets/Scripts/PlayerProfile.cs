using UnityEngine;

// Personajes jugables. Los tres base vienen desbloqueados;
// mas adelante se agregaran otros comprables con puntos del perfil.
public enum CharacterType
{
    Soldado,
    Explorador,
    Tanque
}

// Datos de un personaje para el menu y para aplicar en partida.
public struct CharacterStats
{
    public string DisplayName;
    public string Description;
    public float MaxHealth;
    public float StartArmor;
    public float SpeedMultiplier;
    public int BonusReserveAmmo;
    public Color Color;
}

// Perfil del usuario fuera de la partida: puntos acumulados entre
// partidas y personaje elegido. Se guarda en PlayerPrefs.
// La tienda de personajes vivira aqui, no en la maquina expendedora.
public static class PlayerProfile
{
    private const string ProfilePointsKey = "ZonaMuerta_PuntosPerfil";
    private const string SelectedCharacterKey = "ZonaMuerta_Personaje";

    // Puntos acumulados del perfil, para desbloquear personajes.
    public static int ProfilePoints
    {
        get { return PlayerPrefs.GetInt(ProfilePointsKey, 0); }
    }

    // Personaje elegido en el menu.
    public static CharacterType SelectedCharacter
    {
        get
        {
            int saved = PlayerPrefs.GetInt(SelectedCharacterKey, 0);
            return (CharacterType)Mathf.Clamp(saved, 0, 2);
        }
        set
        {
            PlayerPrefs.SetInt(SelectedCharacterKey, (int)value);
            PlayerPrefs.Save();
        }
    }

    // Suma puntos ganados en partida al perfil permanente.
    // En combate se puede pasar saveImmediately = false y llamar Flush() al final de ronda/muerte.
    public static void AddProfilePoints(int amount, bool saveImmediately = true)
    {
        if (amount <= 0)
        {
            return;
        }

        PlayerPrefs.SetInt(ProfilePointsKey, ProfilePoints + amount);
        if (saveImmediately)
        {
            PlayerPrefs.Save();
        }
    }

    // Guarda a disco los cambios pendientes del perfil.
    public static void Flush()
    {
        PlayerPrefs.Save();
    }

    // Gasta puntos del perfil si alcanzan; para la tienda de personajes.
    public static bool SpendProfilePoints(int amount)
    {
        if (amount < 0 || ProfilePoints < amount)
        {
            return false;
        }

        PlayerPrefs.SetInt(ProfilePointsKey, ProfilePoints - amount);
        PlayerPrefs.Save();
        return true;
    }

    // Estadisticas de cada personaje.
    public static CharacterStats GetStats(CharacterType type)
    {
        switch (type)
        {
            case CharacterType.Explorador:
                return new CharacterStats
                {
                    DisplayName = "EXPLORADOR",
                    Description = "Rapido y ligero.\nVida 80, velocidad +20%\nMunicion extra al iniciar.",
                    MaxHealth = 80f,
                    StartArmor = 0f,
                    SpeedMultiplier = 1.2f,
                    BonusReserveAmmo = 48,
                    Color = new Color(0.95f, 0.75f, 0.25f)
                };
            case CharacterType.Tanque:
                return new CharacterStats
                {
                    DisplayName = "TANQUE",
                    Description = "Lento pero duro.\nVida 150, armadura 50\nVelocidad -15%.",
                    MaxHealth = 150f,
                    StartArmor = 50f,
                    SpeedMultiplier = 0.85f,
                    BonusReserveAmmo = 0,
                    Color = new Color(0.35f, 0.55f, 0.95f)
                };
            default:
                return new CharacterStats
                {
                    DisplayName = "SOLDADO",
                    Description = "Equilibrado en todo.\nVida 100, velocidad normal\nSin ventajas ni desventajas.",
                    MaxHealth = 100f,
                    StartArmor = 0f,
                    SpeedMultiplier = 1f,
                    BonusReserveAmmo = 0,
                    Color = new Color(0.45f, 0.9f, 0.4f)
                };
        }
    }
}

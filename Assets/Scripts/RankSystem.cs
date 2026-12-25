using UnityEngine;

// Escalera de 21 rangos militares segun la XP del perfil. La curva es
// dura a proposito: llegar a General toma meses. La XP tambien contara
// en Historia. Clase propia, solo lee PlayerProfile.
public static class RankSystem
{
    private const string LastRankKey = "ZonaMuerta_UltimoRango";

    private static readonly string[] Names =
    {
        "Recluta", "Soldado", "Soldado Primero",
        "Cabo", "Cabo Primero", "Sargento",
        "Sargento Primero", "Subteniente", "Teniente",
        "Teniente Primero", "Capitan", "Capitan Mayor",
        "Mayor", "Mayor Primero", "Teniente Coronel",
        "Coronel", "Coronel Mayor", "General de Brigada",
        "General de Division", "General de Ejercito", "Comandante Supremo"
    };

    private static readonly int[] Required =
    {
        0, 3000, 8000, 18000, 35000, 60000,
        100000, 160000, 250000, 380000, 560000, 800000,
        1150000, 1600000, 2200000, 3000000, 4100000, 5600000,
        7600000, 10500000, 15000000
    };

    public static int Count { get { return Names.Length; } }
    public static string NameAt(int index) { return Names[index]; }
    public static int RequiredAt(int index) { return Required[index]; }

    // Indice del rango actual segun la XP del perfil.
    public static int CurrentIndex
    {
        get
        {
            int xp = PlayerProfile.ProfilePoints;
            int index = 0;
            for (int i = 0; i < Required.Length; i++)
                if (xp >= Required[i]) index = i;
            return index;
        }
    }

    public static string CurrentName { get { return Names[CurrentIndex]; } }

    // XP que falta para el siguiente rango, 0 en el maximo.
    public static int XpToNext
    {
        get
        {
            int index = CurrentIndex;
            if (index >= Required.Length - 1) return 0;
            return Required[index + 1] - PlayerProfile.ProfilePoints;
        }
    }

    // True una sola vez cuando el rango subio desde la ultima revision.
    public static bool ConsumeRankUp(out string newRank)
    {
        int current = CurrentIndex;
        int last = PlayerPrefs.GetInt(LastRankKey, current);
        newRank = Names[current];
        if (current <= last) return false;
        PlayerPrefs.SetInt(LastRankKey, current);
        PlayerPrefs.Save();
        return true;
    }
}

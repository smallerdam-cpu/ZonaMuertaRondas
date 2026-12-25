using UnityEngine;

// Catalogo de personajes comprables con fichas, moneda aparte del
// dinero de armas. Clase propia con su interfaz de compra y seleccion.
public static class CharacterCatalog
{
    public struct Skin
    {
        public string Name;
        public string PrefabName;
        public int Price;
    }

    private const string TokensKey = "ZonaMuerta_Fichas";
    private const string OwnedKey = "ZonaMuerta_PersonajesComprados";
    private const string SelectedKey = "ZonaMuerta_PersonajeAspecto";

    public static readonly Skin[] Skins =
    {
        new Skin { Name = "Recluta",    PrefabName = "npc_csl_00_character_01m_01", Price = 0 },
        new Skin { Name = "Vecino",     PrefabName = "npc_csl_00_character_01m_02", Price = 50 },
        new Skin { Name = "Repartidor", PrefabName = "npc_csl_00_character_01m_03", Price = 80 },
        new Skin { Name = "Enfermera",  PrefabName = "npc_csl_00_character_01f_01", Price = 100 },
        new Skin { Name = "Estudiante", PrefabName = "npc_csl_00_character_01f_02", Price = 130 },
        new Skin { Name = "Cajera",     PrefabName = "npc_csl_00_character_01f_03", Price = 160 },
        new Skin { Name = "Mecanico",   PrefabName = "npc_csl_00_character_02m_01", Price = 200 },
        new Skin { Name = "Guardia",    PrefabName = "npc_csl_00_character_02m_02", Price = 250 },
        new Skin { Name = "Bombero",    PrefabName = "npc_csl_00_character_02m_03", Price = 300 },
        new Skin { Name = "Doctora",    PrefabName = "npc_csl_00_character_02f_01", Price = 350 },
        new Skin { Name = "Ingeniera",  PrefabName = "npc_csl_00_character_02f_02", Price = 420 },
        new Skin { Name = "Comandante", PrefabName = "npc_csl_00_character_02f_03", Price = 500 },
    };

    // Fichas del perfil.
    public static int Tokens
    {
        get { return PlayerPrefs.GetInt(TokensKey, 0); }
    }

    // Suma fichas ganadas en partida.
    public static void AddTokens(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(TokensKey, Tokens + amount);
        PlayerPrefs.Save();
    }

    // Si el personaje ya es del jugador.
    public static bool IsOwned(int index)
    {
        if (index == 0) return true;
        return (PlayerPrefs.GetInt(OwnedKey, 0) & (1 << index)) != 0;
    }

    // Compra si alcanza; devuelve true si se compro.
    public static bool TryBuy(int index)
    {
        if (IsOwned(index) || Tokens < Skins[index].Price) return false;
        PlayerPrefs.SetInt(TokensKey, Tokens - Skins[index].Price);
        PlayerPrefs.SetInt(OwnedKey, PlayerPrefs.GetInt(OwnedKey, 0) | (1 << index));
        PlayerPrefs.Save();
        return true;
    }

    // Aspecto elegido para tercera persona.
    public static int Selected
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, Skins.Length - 1); }
        set { PlayerPrefs.SetInt(SelectedKey, value); PlayerPrefs.Save(); }
    }
}

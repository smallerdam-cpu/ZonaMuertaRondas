using UnityEngine;

// Ventana de compra de la maquina expendedora.
// Acercate a la maquina y pulsa E o B para abrirla en cualquier
// momento, tambien a media ronda si te quedas sin municion.
// Mientras esta abierta el juego se pausa. Va en el Jugador.
public class ShopController : MonoBehaviour
{
    [Header("Maquina expendedora")]
    [SerializeField] private float useDistance = 3.5f; // Distancia para poder comprar.

    [Header("Precios de armas")]
    [SerializeField] private int submachineGunPrice = 1200; // Subfusil.
    [SerializeField] private int shotgunPrice = 1800; // Escopeta.
    [SerializeField] private int riflePrice = 2700; // Rifle.
    [SerializeField] private int sniperPrice = 3500; // Francotirador.

    [Header("Precios de apoyo")]
    [SerializeField] private int ammoPrice = 300; // Municion del arma equipada.
    [SerializeField] private int grenadePrice = 250; // Una granada a la barra.
    [SerializeField] private int armorPrice = 350; // Una placa a la barra.
    [SerializeField] private int medkitPrice = 300; // Un botiquin a la barra.
    [SerializeField] private int repairPrice = 600; // Repara todas las barricadas.

    private WeaponController weaponController; // Armas del jugador.
    private PlayerHealth playerHealth; // Vida y armadura del jugador.
    private InventoryController inventory; // Barra de 5 espacios.
    private bool isOpen; // True si la ventana esta abierta.
    private string message = ""; // Aviso de la ultima compra.
    private bool wasRestTime;
    private GUIStyle arrowStyle; // Estilos cacheados: OnGUI corre cada frame.
    private GUIStyle shopTextStyle;
    private GUIStyle hintStyle;
    private Texture2D shopWindowTexture;
    private Texture2D shopButtonTexture;
    private Texture2D shopAccentTexture; // Para mover la tienda al empezar el descanso.

    // True si la tienda esta abierta, para otros sistemas.
    public bool IsOpen
    {
        get { return isOpen; }
    }

    // Busca las referencias del propio jugador.
    private void Awake()
    {
        weaponController = GetComponent<WeaponController>();
        playerHealth = GetComponent<PlayerHealth>();
        inventory = GetComponent<InventoryController>();
    }

    // Abre o cierra la tienda con E o B cerca de la maquina.
    private void Update()
    {
        // Al terminar una ronda, la tienda aparece lejos del jugador.
        bool restTime = RoundDirector.Instance != null && RoundDirector.Instance.IsRestTime;
        if (restTime && !wasRestTime && MapBootstrap.Instance != null)
        {
            MapBootstrap.Instance.MoveShopFarFrom(transform.position);
        }
        wasRestTime = restTime;

        if (isOpen)
        {
            if (Input.GetKeyDown(KeyCode.E) ||
                Input.GetKeyDown(KeyCode.B) ||
                Input.GetKeyDown(KeyCode.Escape))
            {
                CloseShop();
            }

            return;
        }

        if ((Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.B)) &&
            IsNearVendingMachine())
        {
            OpenShop();
        }
    }

    // True si el jugador esta junto a la maquina expendedora.
    private bool IsNearVendingMachine()
    {
        if (MapBootstrap.Instance == null)
        {
            return false;
        }

        float distance = Vector3.Distance(
            transform.position,
            MapBootstrap.Instance.VendingMachinePosition);

        return distance <= useDistance;
    }

    // Abre la ventana: pausa el juego y libera el cursor.
    private void OpenShop()
    {
        isOpen = true;
        message = "";
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Cierra la ventana: reanuda el juego y bloquea el cursor.
    private void CloseShop()
    {
        isOpen = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Compra un arma si alcanza el dinero.
    private void BuyWeapon(WeaponType type, int price, string displayName)
    {
        if (weaponController == null || EconomyManager.Instance == null)
        {
            return;
        }

        if (weaponController.HasWeapon(type))
        {
            if (weaponController.EquipWeaponByType(type) && inventory != null)
            {
                inventory.SelectMainSlot();
            }
            message = displayName + " equipado.";
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(price))
        {
            message = "Dinero insuficiente para " + displayName + ".";
            return;
        }

        weaponController.GiveWeapon(type);
        if (inventory != null) inventory.SelectMainSlot();
        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        message = displayName + " comprado y equipado.";
    }

    // Compra municion de reserva para el arma equipada.
    private void BuyAmmo()
    {
        if (weaponController == null || EconomyManager.Instance == null)
        {
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(ammoPrice))
        {
            message = "Dinero insuficiente para municion.";
            return;
        }

        int amount = AmmoAmountForCurrentWeapon();
        weaponController.AddReserveAmmo(amount);
        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        message = "+" + amount + " balas para " + weaponController.CurrentWeaponName + ".";
    }

    // Balas que entrega la maquina segun el arma equipada.
    private int AmmoAmountForCurrentWeapon()
    {
        switch (weaponController.CurrentWeaponType)
        {
            case WeaponType.Subfusil:
                return 96;
            case WeaponType.Escopeta:
                return 18;
            case WeaponType.Rifle:
                return 90;
            case WeaponType.Francotirador:
                return 15;
            default:
                return 48;
        }
    }

    // Compra armadura.
    private void BuyArmor()
    {
        if (playerHealth == null || EconomyManager.Instance == null)
        {
            return;
        }

        if (inventory != null && inventory.Plates >= 3)
        {
            message = "Placas al maximo (3).";
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(armorPrice))
        {
            message = "Dinero insuficiente para placa.";
            return;
        }

        if (inventory != null) inventory.AddPlate();
        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        message = "Placa guardada en el espacio 5.";
    }

    // Compra botiquin.
    private void BuyMedkit()
    {
        if (playerHealth == null || EconomyManager.Instance == null)
        {
            return;
        }

        if (inventory != null && inventory.Medkits >= 3)
        {
            message = "Botiquines al maximo (3).";
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(medkitPrice))
        {
            message = "Dinero insuficiente para botiquin.";
            return;
        }

        if (inventory != null) inventory.AddMedkit();
        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        message = "Botiquin guardado en el espacio 4.";
    }

    // Repara todas las barricadas del mapa.
    // Compra una granada para el espacio 3.
    private void BuyGrenade()
    {
        if (EconomyManager.Instance == null)
        {
            return;
        }

        if (inventory != null && inventory.Grenades >= 3)
        {
            message = "Granadas al maximo (3).";
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(grenadePrice))
        {
            message = "Dinero insuficiente para granada.";
            return;
        }

        if (inventory != null) inventory.AddGrenade();
        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        message = "Granada guardada en el espacio 3.";
    }

    private void BuyRepair()
    {
        if (MapBootstrap.Instance == null || EconomyManager.Instance == null)
        {
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(repairPrice))
        {
            message = "Dinero insuficiente para reparar.";
            return;
        }

        foreach (Barricade barricade in MapBootstrap.Instance.Barricades)
        {
            if (barricade != null)
            {
                barricade.RepairFull();
            }
        }

        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        message = "Barricadas reparadas.";
    }

    // Flecha que guia a la tienda durante el descanso entre rondas.
    private void DrawShopArrow()
    {
        if (RoundDirector.Instance == null || !RoundDirector.Instance.IsRestTime ||
            MapBootstrap.Instance == null || Camera.main == null)
        {
            return;
        }

        Vector3 toShop = MapBootstrap.Instance.VendingMachinePosition - transform.position;
        toShop.y = 0f;
        float distance = toShop.magnitude;
        if (distance < 4f) return;

        Vector3 forward = Camera.main.transform.forward;
        forward.y = 0f;
        float angle = Vector3.SignedAngle(forward, toShop, Vector3.up);

        if (arrowStyle == null) arrowStyle = new GUIStyle(GUI.skin.label);
        arrowStyle.fontSize = 44;
        arrowStyle.fontStyle = FontStyle.Bold;
        arrowStyle.alignment = TextAnchor.MiddleCenter;
        arrowStyle.normal.textColor = new Color(0.35f, 1f, 0.5f);

        Vector2 pivot = new Vector2(UiScale.Width * 0.5f, UiScale.Height * 0.16f);
        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, pivot);
        GUI.Label(new Rect(pivot.x - 40f, pivot.y - 30f, 80f, 60f), "^", arrowStyle);
        GUI.matrix = oldMatrix;

        if (shopTextStyle == null) shopTextStyle = new GUIStyle(GUI.skin.label);
        GUIStyle textStyle = shopTextStyle;
        textStyle.fontSize = 19;
        textStyle.fontStyle = FontStyle.Bold;
        textStyle.alignment = TextAnchor.MiddleCenter;
        textStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(0f, UiScale.Height * 0.16f + 28f, UiScale.Width, 28f),
            "TIENDA  " + Mathf.RoundToInt(distance) + " m", textStyle);
    }

    private Texture2D SolidTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private readonly System.Collections.Generic.Dictionary<string, Texture2D> iconCache =
        new System.Collections.Generic.Dictionary<string, Texture2D>();
    private GUIStyle rowStyleCache;
    private GUIStyle codeStyleCache;
    private GUIStyle nameStyleCache;
    private GUIStyle subStyleCache;
    private GUIStyle priceStyleCache;
    private GUIStyle windowStyleCache;
    private GUIStyle stripStyleCache;
    private GUIStyle titleStyleCache;
    private GUIStyle moneyStyleCache;
    private GUIStyle messageStyleCache;
    private GUIStyle closeStyleCache;

    private Texture2D GetIcon(string icon)
    {
        if (iconCache.TryGetValue(icon, out Texture2D cached)) return cached;
        Texture2D loaded = Resources.Load<Texture2D>("Iconos/" + icon);
        iconCache[icon] = loaded;
        return loaded;
    }

    private void EnsureShopStyles()
    {
        if (shopWindowTexture == null)
        {
            shopWindowTexture = SolidTexture(new Color(0.07f, 0.07f, 0.09f, 0.97f));
            shopButtonTexture = SolidTexture(new Color(0.13f, 0.13f, 0.16f));
            shopAccentTexture = SolidTexture(new Color(0.5f, 0.09f, 0.11f));
        }

        if (rowStyleCache != null) return;

        rowStyleCache = new GUIStyle(GUI.skin.button);
        rowStyleCache.hover.background = shopAccentTexture;
        rowStyleCache.active.background = shopAccentTexture;

        codeStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
        codeStyleCache.normal.textColor = new Color(1f, 0.75f, 0.75f);

        nameStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        nameStyleCache.normal.textColor = Color.white;

        subStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        subStyleCache.normal.textColor = new Color(0.75f, 0.75f, 0.8f);

        priceStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        priceStyleCache.normal.textColor = new Color(1f, 0.85f, 0.4f);

        windowStyleCache = new GUIStyle(GUI.skin.box);
        windowStyleCache.normal.background = shopWindowTexture;

        stripStyleCache = new GUIStyle(GUI.skin.box);
        stripStyleCache.normal.background = shopAccentTexture;

        titleStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 27, fontStyle = FontStyle.Bold };
        titleStyleCache.normal.textColor = Color.white;

        moneyStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        moneyStyleCache.normal.textColor = new Color(0.45f, 1f, 0.55f);

        messageStyleCache = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        messageStyleCache.normal.textColor = new Color(1f, 0.85f, 0.4f);

        closeStyleCache = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
        closeStyleCache.normal.background = shopButtonTexture;
        closeStyleCache.hover.background = shopAccentTexture;
        closeStyleCache.normal.textColor = Color.white;
    }

    // Fila de catalogo estilo menu: icono, codigo, nombre y precio.
    private bool DrawShopRow(Rect rect, string icon, string code, string name,
        string subtitle, string rightText, bool highlighted)
    {
        rowStyleCache.normal.background = highlighted ? shopAccentTexture : shopButtonTexture;
        bool clicked = GUI.Button(rect, "", rowStyleCache);

        Texture2D iconTexture = GetIcon(icon);
        if (iconTexture != null)
        {
            GUI.DrawTexture(new Rect(rect.x + 14f, rect.y + 6f, 84f, 42f),
                iconTexture, ScaleMode.ScaleToFit);
        }

        GUI.Label(new Rect(rect.x + 112f, rect.y + 7f, 52f, 22f), code, codeStyleCache);
        GUI.Label(new Rect(rect.x + 164f, rect.y + 5f, rect.width - 300f, 26f),
            name, nameStyleCache);
        GUI.Label(new Rect(rect.x + 164f, rect.y + 30f, rect.width - 300f, 22f),
            subtitle, subStyleCache);
        GUI.Label(new Rect(rect.x + rect.width - 150f, rect.y + 12f, 132f, 30f),
            rightText, priceStyleCache);
        return clicked;
    }

    // Aviso de uso y ventana de compra estilo catalogo del menu.
    private void OnGUI()
    {
        UiScale.Apply();
        if (!isOpen)
        {
            DrawShopArrow();
            if (IsNearVendingMachine())
            {
                if (hintStyle == null) hintStyle = new GUIStyle(GUI.skin.label);
                hintStyle.fontSize = 20;
                hintStyle.fontStyle = FontStyle.Bold;
                hintStyle.alignment = TextAnchor.MiddleCenter;
                hintStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(0f, UiScale.Height * 0.62f, UiScale.Width, 30f),
                    "[E] Maquina expendedora - Comprar", hintStyle);
            }
            return;
        }

        EnsureShopStyles();

        float width = Mathf.Min(680f, UiScale.Width * 0.92f);
        float height = Mathf.Min(672f, UiScale.Height * 0.96f);
        Rect window = new Rect((UiScale.Width - width) * 0.5f,
            (UiScale.Height - height) * 0.5f, width, height);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0f, 0f, UiScale.Width, UiScale.Height),
            Texture2D.whiteTexture);
        GUI.color = old;

        GUI.Box(window, "", windowStyleCache);
        GUI.Box(new Rect(window.x, window.y, width, 6f), "", stripStyleCache);

        GUI.Label(new Rect(window.x + 24f, window.y + 14f, width - 240f, 36f),
            "MAQUINA EXPENDEDORA", titleStyleCache);

        int money = EconomyManager.Instance != null ? EconomyManager.Instance.Money : 0;
        GUI.Label(new Rect(window.x + width - 224f, window.y + 16f, 200f, 32f),
            "$" + money, moneyStyleCache);

        float rowX = window.x + 20f;
        float rowWidth = width - 40f;
        float y = window.y + 60f;
        float rowHeight = 54f;
        float gap = 6f;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "subfusil", "A1",
            "Subfusil", "Automatica - corto alcance",
            weaponController.HasWeapon(WeaponType.Subfusil)
                ? (weaponController.CurrentWeaponType == WeaponType.Subfusil ? "Equipada" : "Equipar")
                : "$" + submachineGunPrice,
            weaponController.CurrentWeaponType == WeaponType.Subfusil))
            BuyWeapon(WeaponType.Subfusil, submachineGunPrice, "Subfusil");
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "escopeta", "B2",
            "Escopeta", "Corta distancia - 8 perdigones",
            weaponController.HasWeapon(WeaponType.Escopeta)
                ? (weaponController.CurrentWeaponType == WeaponType.Escopeta ? "Equipada" : "Equipar")
                : "$" + shotgunPrice,
            weaponController.CurrentWeaponType == WeaponType.Escopeta))
            BuyWeapon(WeaponType.Escopeta, shotgunPrice, "Escopeta");
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "rifle", "C3",
            "Rifle", "Automatico - dano alto",
            weaponController.HasWeapon(WeaponType.Rifle)
                ? (weaponController.CurrentWeaponType == WeaponType.Rifle ? "Equipada" : "Equipar")
                : "$" + riflePrice,
            weaponController.CurrentWeaponType == WeaponType.Rifle))
            BuyWeapon(WeaponType.Rifle, riflePrice, "Rifle");
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "francotirador", "D4",
            "Francotirador", "Larga distancia - dano masivo",
            weaponController.HasWeapon(WeaponType.Francotirador)
                ? (weaponController.CurrentWeaponType == WeaponType.Francotirador ? "Equipada" : "Equipar")
                : "$" + sniperPrice,
            weaponController.CurrentWeaponType == WeaponType.Francotirador))
            BuyWeapon(WeaponType.Francotirador, sniperPrice, "Francotirador");
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "municion", "E5",
            "Municion " + weaponController.CurrentWeaponName,
            "+" + AmmoAmountForCurrentWeapon() + " balas de reserva",
            "$" + ammoPrice, false))
            BuyAmmo();
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "granada", "F6",
            "Granada", "A la barra de espacios", "$" + grenadePrice, false))
            BuyGrenade();
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "placa", "G7",
            "Placa de armadura", "+50 de armadura al usarla", "$" + armorPrice, false))
            BuyArmor();
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "botiquin", "H8",
            "Botiquin", "Cura 50 al usarlo", "$" + medkitPrice, false))
            BuyMedkit();
        y += rowHeight + gap;

        if (DrawShopRow(new Rect(rowX, y, rowWidth, rowHeight), "barricada", "I9",
            "Reparar barricadas", "Todas las entradas", "$" + repairPrice, false))
            BuyRepair();
        y += rowHeight + gap + 2f;

        GUI.Label(new Rect(window.x, y, width, 24f), message, messageStyleCache);
        y += 28f;

        if (GUI.Button(new Rect(rowX, y, rowWidth, 40f), "Cerrar [E]", closeStyleCache))
            CloseShop();
    }
}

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
            message = "Ya tienes " + displayName + ". Compra municion.";
            return;
        }

        if (!EconomyManager.Instance.SpendMoney(price))
        {
            message = "Dinero insuficiente para " + displayName + ".";
            return;
        }

        weaponController.GiveWeapon(type);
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

    // Aviso de uso y ventana de compra.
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

                GUI.Label(
                    new Rect(0f, UiScale.Height * 0.62f, UiScale.Width, 30f),
                    "[E] Maquina expendedora - Comprar",
                    hintStyle);
            }

            return;
        }

        float width = 460f;
        float height = 570f;
        Rect window = new Rect(
            (UiScale.Width - width) * 0.5f,
            (UiScale.Height - height) * 0.5f,
            width,
            height);

        if (shopWindowTexture == null)
        {
            shopWindowTexture = SolidTexture(new Color(0.07f, 0.07f, 0.09f, 0.97f));
            shopButtonTexture = SolidTexture(new Color(0.13f, 0.13f, 0.16f));
            shopAccentTexture = SolidTexture(new Color(0.5f, 0.09f, 0.11f));
        }
        GUIStyle windowStyle = new GUIStyle(GUI.skin.box);
        windowStyle.normal.background = shopWindowTexture;
        GUI.Box(window, "", windowStyle);
        GUI.Box(new Rect(window.x, window.y, width, 6f), "",
            new GUIStyle(GUI.skin.box) { normal = { background = shopAccentTexture } });

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 26;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(window.x, window.y + 14f, width, 36f),
            "MAQUINA EXPENDEDORA",
            titleStyle);

        GUIStyle moneyStyle = new GUIStyle(GUI.skin.label);
        moneyStyle.fontSize = 20;
        moneyStyle.alignment = TextAnchor.MiddleCenter;
        moneyStyle.normal.textColor = new Color(0.45f, 1f, 0.55f);

        int money = EconomyManager.Instance != null ? EconomyManager.Instance.Money : 0;
        GUI.Label(
            new Rect(window.x, window.y + 54f, width, 28f),
            "Dinero: $" + money,
            moneyStyle);

        GUIStyle shopButton = new GUIStyle(GUI.skin.button);
        shopButton.fontSize = 18;
        shopButton.fontStyle = FontStyle.Bold;
        shopButton.normal.background = shopButtonTexture;
        shopButton.hover.background = shopAccentTexture;
        shopButton.active.background = shopAccentTexture;
        shopButton.normal.textColor = Color.white;
        shopButton.hover.textColor = Color.white;
        GUI.skin.button = shopButton;

        float buttonX = window.x + 40f;
        float buttonWidth = width - 80f;
        float y = window.y + 96f;
        float buttonHeight = 38f;
        float gap = 8f;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            WeaponButtonText(WeaponType.Subfusil, "Subfusil", submachineGunPrice)))
        {
            BuyWeapon(WeaponType.Subfusil, submachineGunPrice, "Subfusil");
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            WeaponButtonText(WeaponType.Escopeta, "Escopeta", shotgunPrice)))
        {
            BuyWeapon(WeaponType.Escopeta, shotgunPrice, "Escopeta");
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            WeaponButtonText(WeaponType.Rifle, "Rifle", riflePrice)))
        {
            BuyWeapon(WeaponType.Rifle, riflePrice, "Rifle");
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            WeaponButtonText(WeaponType.Francotirador, "Francotirador", sniperPrice)))
        {
            BuyWeapon(WeaponType.Francotirador, sniperPrice, "Francotirador");
        }
        y += buttonHeight + gap;

        string ammoText = "Municion " + weaponController.CurrentWeaponName +
            " (+" + AmmoAmountForCurrentWeapon() + ")  $" + ammoPrice;
        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight), ammoText))
        {
            BuyAmmo();
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            "Granada  $" + grenadePrice))
        {
            BuyGrenade();
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            "Placa de armadura  $" + armorPrice))
        {
            BuyArmor();
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            "Botiquin  $" + medkitPrice))
        {
            BuyMedkit();
        }
        y += buttonHeight + gap;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight),
            "Reparar barricadas  $" + repairPrice))
        {
            BuyRepair();
        }
        y += buttonHeight + gap + 4f;

        GUIStyle messageStyle = new GUIStyle(GUI.skin.label);
        messageStyle.fontSize = 17;
        messageStyle.alignment = TextAnchor.MiddleCenter;
        messageStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

        GUI.Label(new Rect(window.x, y, width, 26f), message, messageStyle);
        y += 32f;

        if (GUI.Button(new Rect(buttonX, y, buttonWidth, buttonHeight), "Cerrar [E]"))
        {
            CloseShop();
        }
    }

    // Texto del boton de arma segun si ya la posees.
    private string WeaponButtonText(WeaponType type, string displayName, int price)
    {
        if (weaponController != null && weaponController.HasWeapon(type))
        {
            return displayName + "  -  Ya lo tienes";
        }

        return displayName + "  $" + price;
    }
}

using System.Collections;
using UnityEngine;

// Barra de 5 espacios: 1 pistola, 2 arma principal, 3 granadas,
// 4 botiquines, 5 placas de armadura. Teclas 1 a 5 eligen espacio,
// clic izquierdo usa el consumible elegido.
// Va en el GameObject "Jugador".
public class InventoryController : MonoBehaviour
{
    [SerializeField] private int startGrenades = 2; // Granadas al empezar.
    [SerializeField] private int startMedkits = 1; // Botiquines al empezar.
    [SerializeField] private int startPlates = 1; // Placas al empezar.
    [SerializeField] private int maxPerItem = 3; // Maximo por consumible.
    [SerializeField] private float grenadeDamage = 160f; // Dano en el centro.
    [SerializeField] private float grenadeRadius = 4f; // Radio de explosion.
    [SerializeField] private float healAmount = 50f; // Vida por botiquin.
    [SerializeField] private float armorAmount = 50f; // Armadura por placa.

    private WeaponController weapons; // Armas del jugador.
    private PlayerHealth health; // Vida del jugador.
    private int selectedSlot = 1; // Espacio elegido, de 1 a 5.
    private int grenades;
    private WeaponController weaponController; // Granadas guardadas.
    private int medkits; // Botiquines guardados.
    private int plates; // Placas guardadas.

    public int Grenades { get { return grenades; } }
    public int Medkits { get { return medkits; } }
    public int Plates { get { return plates; } }

    // Prepara referencias e inventario inicial.
    private void Awake()
    {
        weapons = GetComponent<WeaponController>();
        health = GetComponent<PlayerHealth>();
        grenades = startGrenades;
        medkits = startMedkits;
        plates = startPlates;
    }

    // Lee teclas 1 a 5 y el clic para usar consumibles.
    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(1);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(2);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectSlot(3);
        else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectSlot(4);
        else if (Input.GetKeyDown(KeyCode.Alpha5)) SelectSlot(5);

        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (wheel > 0.01f) CycleSlot(1);
        else if (wheel < -0.01f) CycleSlot(-1);

        if (selectedSlot >= 3 && Input.GetMouseButtonDown(0))
        {
            UseSelected();
        }
    }

    // Cambia de espacio con la ruedita, saltando el 2 si no hay arma.
    private void CycleSlot(int direction)
    {
        int slot = selectedSlot;
        for (int i = 0; i < 5; i++)
        {
            slot += direction;
            if (slot > 5) slot = 1;
            if (slot < 1) slot = 5;
            if (slot == 2 && weapons != null && weapons.MainWeaponName() == "")
            {
                continue;
            }

            SelectSlot(slot);
            return;
        }
    }

    // Elige un espacio y equipa el arma si es el 1 o el 2.
    private void SelectSlot(int slot)
    {
        if (slot == 2 && weapons != null && weapons.MainWeaponName() == "")
        {
            return; // Todavia no compra arma principal.
        }

        selectedSlot = slot;
        if (weapons == null)
        {
            return;
        }

        weapons.WeaponsEnabled = slot <= 2;
        if (slot == 1) weapons.EquipPistol();
        else if (slot == 2) weapons.EquipMainWeapon();
    }

    // Usa el consumible elegido y vuelve al arma principal o pistola.
    private void UseSelected()
    {
        bool used = false;
        if (selectedSlot == 3) used = ThrowGrenade();
        else if (selectedSlot == 4) used = UseMedkit();
        else if (selectedSlot == 5) used = UsePlate();

        if (used)
        {
            SelectSlot(weapons != null && weapons.MainWeaponName() != "" ? 2 : 1);
        }
    }

    // Lanza una granada con fisica que explota al 1.5 segundos.
    private bool ThrowGrenade()
    {
        if (grenades <= 0 || Camera.main == null)
        {
            return false;
        }

        grenades--;
        if (weaponController == null) weaponController = GetComponent<WeaponController>();
        if (weaponController != null) weaponController.PlayViewAnimation("grenade", 0.7f);
        if (AudioManager.Instance != null) AudioManager.Instance.Reload();

        // Granada de verdad: cuerpo ovalado, tapa, palanca y anilla.
        GameObject grenade = new GameObject("Granada");
        grenade.transform.position = Camera.main.transform.position
            + Camera.main.transform.forward * 0.6f;
        SphereCollider grenadeCollider = grenade.AddComponent<SphereCollider>();
        grenadeCollider.radius = 0.09f;

        Material bodyMaterial = new Material(Shader.Find("Standard"));
        bodyMaterial.color = new Color(0.16f, 0.28f, 0.13f);
        bodyMaterial.SetFloat("_Glossiness", 0.15f);
        Material metalMaterial = new Material(Shader.Find("Standard"));
        metalMaterial.color = new Color(0.35f, 0.36f, 0.38f);
        metalMaterial.SetFloat("_Metallic", 0.7f);
        metalMaterial.SetFloat("_Glossiness", 0.35f);

        GameObject bodyPart = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bodyPart.name = "CuerpoGranada";
        bodyPart.transform.SetParent(grenade.transform);
        bodyPart.transform.localScale = new Vector3(0.15f, 0.19f, 0.15f);
        Destroy(bodyPart.GetComponent<Collider>());
        bodyPart.GetComponent<Renderer>().sharedMaterial = bodyMaterial;

        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cap.name = "TapaGranada";
        cap.transform.SetParent(grenade.transform);
        cap.transform.localPosition = new Vector3(0f, 0.11f, 0f);
        cap.transform.localScale = new Vector3(0.07f, 0.045f, 0.07f);
        Destroy(cap.GetComponent<Collider>());
        cap.GetComponent<Renderer>().sharedMaterial = metalMaterial;

        GameObject lever = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lever.name = "PalancaGranada";
        lever.transform.SetParent(grenade.transform);
        lever.transform.localPosition = new Vector3(0.055f, 0.06f, 0f);
        lever.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        lever.transform.localScale = new Vector3(0.025f, 0.17f, 0.05f);
        Destroy(lever.GetComponent<Collider>());
        lever.GetComponent<Renderer>().sharedMaterial = metalMaterial;

        Rigidbody body = grenade.AddComponent<Rigidbody>();
        body.velocity = Camera.main.transform.forward * 13f + Vector3.up * 3.5f;
        StartCoroutine(ExplodeRoutine(grenade));
        return true;
    }

    // Espera el fusible, explota en area y borra la granada.
    private IEnumerator ExplodeRoutine(GameObject grenade)
    {
        yield return new WaitForSeconds(1.5f);
        if (grenade == null)
        {
            yield break;
        }

        Vector3 center = grenade.transform.position;
        if (AudioManager.Instance != null) AudioManager.Instance.Explosion();
        EffectsManager.Instance.BigExplosion(center, 1f);
        ExplosionDamage.Apply(center, grenadeRadius, grenadeDamage);
        Destroy(grenade);
    }

    // Cura con un botiquin si falta vida.
    private bool UseMedkit()
    {
        if (medkits <= 0 || health == null || health.CurrentHealth >= health.MaxHealth)
        {
            return false;
        }

        medkits--;
        health.Heal(healAmount);
        if (AudioManager.Instance != null) AudioManager.Instance.Heal();
        if (weaponController == null) weaponController = GetComponent<WeaponController>();
        if (weaponController != null) weaponController.PlayViewAnimation("heal", 1.1f);
        return true;
    }

    // Aplica una placa de armadura.
    private bool UsePlate()
    {
        if (plates <= 0 || health == null)
        {
            return false;
        }

        plates--;
        health.AddArmor(armorAmount);
        if (weaponController == null) weaponController = GetComponent<WeaponController>();
        if (weaponController != null) weaponController.PlayViewAnimation("plate", 1.1f);
        if (AudioManager.Instance != null) AudioManager.Instance.Buy();
        return true;
    }

    // Suma consumibles comprados en la maquina, con tope.
    public bool AddGrenade() { return AddItem(ref grenades); }
    public bool AddMedkit() { return AddItem(ref medkits); }
    public bool AddPlate() { return AddItem(ref plates); }

    // Suma uno si no llego al maximo.
    private bool AddItem(ref int count)
    {
        if (count >= maxPerItem)
        {
            return false;
        }

        count++;
        return true;
    }

    // Fuerza el espacio 2 (arma principal) tras comprar o equipar desde la tienda.
    public void SelectMainSlot()
    {
        SelectSlot(2);
    }

    private GUIStyle slotStyle;

    // Dibuja la barra de 5 espacios abajo al centro.
    private void OnGUI()
    {
        UiScale.Apply();
        float boxWidth = 86f;
        float boxHeight = 52f;
        float gap = 6f;
        float totalWidth = boxWidth * 5f + gap * 4f;
        float startX = (UiScale.Width - totalWidth) / 2f;
        float y = UiScale.Height - boxHeight - 14f;

        string mainName = weapons != null ? weapons.MainWeaponName() : "";
        string[] labels =
        {
            "1\nPistola",
            "2\n" + (mainName == "" ? "Sin arma" : mainName),
            "3\nGranada x" + grenades,
            "4\nBotiquin x" + medkits,
            "5\nPlaca x" + plates
        };

        if (slotStyle == null)
        {
            slotStyle = new GUIStyle(GUI.skin.box);
            slotStyle.fontSize = 14;
            slotStyle.fontStyle = FontStyle.Bold;
            slotStyle.alignment = TextAnchor.MiddleCenter;
        }

        for (int i = 0; i < 5; i++)
        {
            Rect rect = new Rect(startX + i * (boxWidth + gap), y, boxWidth, boxHeight);
            GUI.color = selectedSlot == i + 1
                ? new Color(1f, 0.8f, 0.2f)
                : new Color(1f, 1f, 1f, 0.75f);
            GUI.Box(rect, labels[i], slotStyle);
        }

        GUI.color = Color.white;
    }
}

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
    private int grenades; // Granadas guardadas.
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
        if (AudioManager.Instance != null) AudioManager.Instance.Reload();

        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "Granada";
        grenade.transform.localScale = Vector3.one * 0.16f;
        grenade.transform.position = Camera.main.transform.position
            + Camera.main.transform.forward * 0.6f;
        Renderer grenadeRenderer = grenade.GetComponent<Renderer>();
        if (grenadeRenderer != null)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.color = new Color(0.15f, 0.3f, 0.12f);
            grenadeRenderer.sharedMaterial = material;
        }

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

        Collider[] hits = Physics.OverlapSphere(center, grenadeRadius);
        foreach (Collider hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null || hit.CompareTag("Player"))
            {
                continue;
            }

            float distance = Vector3.Distance(center, hit.transform.position);
            float damage = grenadeDamage * Mathf.Clamp01(1f - distance / grenadeRadius);
            if (damage > 0f)
            {
                damageable.TakeDamage(damage, hit.transform.position, false);
            }
        }

        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Explosion";
        flash.transform.position = center;
        flash.transform.localScale = Vector3.one * grenadeRadius * 1.4f;
        flash.layer = LayerMask.NameToLayer("Ignore Raycast");
        Collider flashCollider = flash.GetComponent<Collider>();
        if (flashCollider != null) Destroy(flashCollider);
        Renderer flashRenderer = flash.GetComponent<Renderer>();
        if (flashRenderer != null)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.color = new Color(1f, 0.5f, 0.1f);
            flashRenderer.sharedMaterial = material;
        }

        Destroy(grenade);
        Destroy(flash, 0.18f);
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

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 14;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < 5; i++)
        {
            Rect rect = new Rect(startX + i * (boxWidth + gap), y, boxWidth, boxHeight);
            GUI.color = selectedSlot == i + 1
                ? new Color(1f, 0.8f, 0.2f)
                : new Color(1f, 1f, 1f, 0.75f);
            GUI.Box(rect, labels[i], style);
        }

        GUI.color = Color.white;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Tipos de arma que la tienda podra vender.
public enum WeaponType
{
    Pistola,
    Subfusil,
    Escopeta,
    Rifle,
    Francotirador
}

// Controla armas hitscan del jugador: disparo, dano, municion y recarga.
// Va en el GameObject "Jugador". Crea un modelo simple de arma en la camara.
public class WeaponController : MonoBehaviour
{
    // Datos fijos de cada arma.
    private class WeaponStats
    {
        public string DisplayName;
        public float Damage;
        public int MagazineSize;
        public int StartReserveAmmo;
        public float FireRate;
        public float ReloadTime;
        public bool Automatic;
        public int Pellets;
        public float Spread;
        public float Range;
    }

    // Estado de un arma que el jugador posee.
    private class OwnedWeapon
    {
        public WeaponType Type;
        public WeaponStats Stats;
        public int AmmoInMagazine;
        public int ReserveAmmo;
    }

    [Header("Referencias")]
    [SerializeField] private Transform cameraTransform; // Main Camera hija del jugador.
    [SerializeField] private PlayerController playerController; // Para saber si corre o se agacha.

    [Header("Apuntado")]
    [SerializeField] private float normalFieldOfView = 75f; // FOV normal.
    [SerializeField] private float aimFieldOfView = 55f; // FOV al apuntar con clic derecho.
    [SerializeField] private float aimSmooth = 12f; // Suavidad del zoom al apuntar.

    private readonly Dictionary<WeaponType, WeaponStats> weaponCatalog =
        new Dictionary<WeaponType, WeaponStats>(); // Catalogo de armas.
    private readonly List<OwnedWeapon> ownedWeapons = new List<OwnedWeapon>(); // Armas poseidas.
    private readonly RaycastHit[] hitBuffer = new RaycastHit[16]; // Buffer sin asignar memoria por disparo.
    private readonly List<GameObject> impactPool = new List<GameObject>(); // Marcas de impacto reutilizables.

    private Camera playerCamera; // Camara principal.
    private Transform viewModel; // Modelo simple del arma frente a la camara.
    private GameObject muzzleFlash; // Destello simple al disparar.
    private OwnedWeapon currentWeapon; // Arma equipada.
    private int currentWeaponIndex; // Indice del arma equipada.
    private float nextFireTime; // Momento en que puede disparar otra vez.
    private bool isReloading; // True mientras recarga.
    private bool isAiming; // True mientras apunta con clic derecho.
    private int impactPoolIndex; // Siguiente marca de impacto a reutilizar.
    private Vector3 viewModelBasePosition; // Posicion normal del arma en pantalla.

    // Nombre del arma equipada para HUD y tienda.
    public string CurrentWeaponName
    {
        get { return currentWeapon != null ? currentWeapon.Stats.DisplayName : "Sin arma"; }
    }

    // Balas en el cargador actual.
    public int AmmoInMagazine
    {
        get { return currentWeapon != null ? currentWeapon.AmmoInMagazine : 0; }
    }

    // Balas de reserva del arma actual.
    public int ReserveAmmo
    {
        get { return currentWeapon != null ? currentWeapon.ReserveAmmo : 0; }
    }

    // Tipo del arma equipada para la tienda.
    public WeaponType CurrentWeaponType
    {
        get { return currentWeapon != null ? currentWeapon.Type : WeaponType.Pistola; }
    }

    // True si el jugador ya posee esa arma.
    public bool HasWeapon(WeaponType type)
    {
        return ownedWeapons.Exists(weapon => weapon.Type == type);
    }

    // True mientras recarga.
    public bool IsReloading
    {
        get { return isReloading; }
    }

    // Prepara catalogo, arma inicial, modelo visual y pool de impactos.
    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (cameraTransform != null)
        {
            playerCamera = cameraTransform.GetComponent<Camera>();
        }

        BuildCatalog();
        GiveWeapon(WeaponType.Pistola);
        CreateViewModel();
        CreateImpactPool(12);
    }

    // Lee disparo, recarga, cambio de arma y apuntado cada frame.
    private void Update()
    {
        HandleWeaponSwitch();
        HandleAim();
        HandleReloadInput();
        HandleFireInput();
        UpdateViewModelKick();
    }

    // Entrega un arma nueva o municion si ya la posee. Lo usara la tienda.
    public void GiveWeapon(WeaponType type)
    {
        OwnedWeapon existing = ownedWeapons.Find(weapon => weapon.Type == type);

        if (existing != null)
        {
            existing.ReserveAmmo += existing.Stats.StartReserveAmmo;
            EquipWeapon(ownedWeapons.IndexOf(existing));
            return;
        }

        WeaponStats stats = weaponCatalog[type];
        OwnedWeapon owned = new OwnedWeapon
        {
            Type = type,
            Stats = stats,
            AmmoInMagazine = stats.MagazineSize,
            ReserveAmmo = stats.StartReserveAmmo
        };

        ownedWeapons.Add(owned);
        EquipWeapon(ownedWeapons.Count - 1);
    }

    // Agrega municion de reserva al arma equipada. Lo usara la tienda.
    public void AddReserveAmmo(int amount)
    {
        if (currentWeapon != null && amount > 0)
        {
            currentWeapon.ReserveAmmo += amount;
        }
    }

    // Cambia de arma con teclas 1 y 2 si el jugador posee esa arma.
    private void HandleWeaponSwitch()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            EquipWeapon(0);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            EquipWeapon(1);
        }
    }

    // Equipa un arma por indice y cancela cualquier recarga en curso.
    private void EquipWeapon(int index)
    {
        if (index < 0 || index >= ownedWeapons.Count)
        {
            return;
        }

        StopAllCoroutines();
        isReloading = false;
        currentWeaponIndex = index;
        currentWeapon = ownedWeapons[index];
        nextFireTime = Time.time + 0.25f;
    }

    // Apunta con clic derecho acercando el FOV de la camara.
    private void HandleAim()
    {
        isAiming = Input.GetMouseButton(1) && !isReloading;

        if (playerCamera != null)
        {
            float targetFov = isAiming ? aimFieldOfView : normalFieldOfView;
            playerCamera.fieldOfView = Mathf.Lerp(
                playerCamera.fieldOfView,
                targetFov,
                aimSmooth * Time.deltaTime);
        }
    }

    // Recarga con R si falta municion en el cargador y hay reserva.
    private void HandleReloadInput()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            StartReload();
        }
    }

    // Dispara con clic izquierdo segun si el arma es automatica o no.
    private void HandleFireInput()
    {
        if (currentWeapon == null || isReloading || Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        bool firePressed = currentWeapon.Stats.Automatic
            ? Input.GetMouseButton(0)
            : Input.GetMouseButtonDown(0);

        if (!firePressed || Time.time < nextFireTime)
        {
            return;
        }

        if (currentWeapon.AmmoInMagazine <= 0)
        {
            StartReload();
            nextFireTime = Time.time + 0.3f;
            return;
        }

        Shoot();
    }

    // Ejecuta un disparo hitscan con raycast desde el centro de la camara.
    private void Shoot()
    {
        currentWeapon.AmmoInMagazine--;
        nextFireTime = Time.time + currentWeapon.Stats.FireRate;
        ShowMuzzleFlash();
        KickViewModel();

        for (int pellet = 0; pellet < currentWeapon.Stats.Pellets; pellet++)
        {
            Vector3 direction = GetShotDirection();
            Ray ray = new Ray(cameraTransform.position, direction);
            int hitCount = Physics.RaycastNonAlloc(
                ray,
                hitBuffer,
                currentWeapon.Stats.Range,
                Physics.AllLayers,
                QueryTriggerInteraction.Ignore);

            RaycastHit? closestHit = FindClosestValidHit(hitCount);

            if (closestHit.HasValue)
            {
                ApplyHitDamage(closestHit.Value);
                ShowImpact(closestHit.Value.point);
            }
        }
    }

    // Calcula direccion del disparo con dispersion segun apuntado y movimiento.
    private Vector3 GetShotDirection()
    {
        float spread = currentWeapon.Stats.Spread;

        if (isAiming)
        {
            spread *= 0.35f;
        }

        if (playerController != null && playerController.IsRunning)
        {
            spread *= 1.8f;
        }
        else if (playerController != null && playerController.IsCrouching)
        {
            spread *= 0.6f;
        }

        Vector3 direction = cameraTransform.forward;
        direction += cameraTransform.right * Random.Range(-spread, spread);
        direction += cameraTransform.up * Random.Range(-spread, spread);
        return direction.normalized;
    }

    // Busca el impacto valido mas cercano ignorando al propio jugador.
    private RaycastHit? FindClosestValidHit(int hitCount)
    {
        RaycastHit? closest = null;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hitBuffer[i];

            if (hit.collider == null || hit.collider.CompareTag("Player"))
            {
                continue;
            }

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closest = hit;
            }
        }

        return closest;
    }

    // Aplica dano si lo impactado implementa IDamageable.
    private void ApplyHitDamage(RaycastHit hit)
    {
        IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            return;
        }

        bool isHeadshot = hit.collider.name.Contains("Cabeza") ||
                          hit.collider.name.Contains("Head");
        float damage = currentWeapon.Stats.Damage * (isHeadshot ? 2f : 1f);
        damageable.TakeDamage(damage, hit.point, isHeadshot);
    }

    // Inicia recarga si hace falta y hay municion de reserva.
    private void StartReload()
    {
        if (currentWeapon == null || isReloading)
        {
            return;
        }

        if (currentWeapon.AmmoInMagazine >= currentWeapon.Stats.MagazineSize)
        {
            return;
        }

        if (currentWeapon.ReserveAmmo <= 0)
        {
            return;
        }

        StartCoroutine(ReloadRoutine());
    }

    // Espera el tiempo de recarga y mueve balas de reserva al cargador.
    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        yield return new WaitForSeconds(currentWeapon.Stats.ReloadTime);

        int needed = currentWeapon.Stats.MagazineSize - currentWeapon.AmmoInMagazine;
        int loaded = Mathf.Min(needed, currentWeapon.ReserveAmmo);
        currentWeapon.AmmoInMagazine += loaded;
        currentWeapon.ReserveAmmo -= loaded;
        isReloading = false;
    }

    // Crea el modelo simple del arma frente a la camara.
    private void CreateViewModel()
    {
        if (cameraTransform == null)
        {
            return;
        }

        GameObject viewModelObject = new GameObject("ArmaVista");
        viewModel = viewModelObject.transform;
        viewModel.SetParent(cameraTransform);
        viewModelBasePosition = new Vector3(0.32f, -0.28f, 0.55f);
        viewModel.localPosition = viewModelBasePosition;
        viewModel.localRotation = Quaternion.identity;

        CreateViewPart("CuerpoArma", new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.11f, 0.42f), new Color(0.08f, 0.08f, 0.09f));
        CreateViewPart("Canon", new Vector3(0f, 0.03f, 0.28f), new Vector3(0.04f, 0.04f, 0.22f), new Color(0.15f, 0.15f, 0.16f));
        CreateViewPart("Empunadura", new Vector3(0f, -0.11f, -0.08f), new Vector3(0.06f, 0.16f, 0.08f), new Color(0.2f, 0.13f, 0.08f));

        muzzleFlash = CreateViewPart(
            "Destello",
            new Vector3(0f, 0.03f, 0.42f),
            new Vector3(0.12f, 0.12f, 0.12f),
            new Color(1f, 0.75f, 0.2f));
        muzzleFlash.SetActive(false);
    }

    // Crea una pieza del modelo de arma sin collider.
    private GameObject CreateViewPart(string partName, Vector3 localPosition, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(viewModel);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = scale;
        part.layer = LayerMask.NameToLayer("Ignore Raycast");

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
        {
            Destroy(partCollider);
        }

        Renderer partRenderer = part.GetComponent<Renderer>();
        if (partRenderer != null)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.color = color;
            partRenderer.sharedMaterial = material;
        }

        return part;
    }

    // Muestra el destello de disparo por un instante.
    private void ShowMuzzleFlash()
    {
        if (muzzleFlash != null)
        {
            StartCoroutine(MuzzleFlashRoutine());
        }
    }

    // Apaga el destello despues de 0.04 segundos.
    private IEnumerator MuzzleFlashRoutine()
    {
        muzzleFlash.SetActive(true);
        yield return new WaitForSeconds(0.04f);
        muzzleFlash.SetActive(false);
    }

    // Empuja el arma hacia atras al disparar.
    private void KickViewModel()
    {
        if (viewModel != null)
        {
            viewModel.localPosition = viewModelBasePosition + new Vector3(0f, 0.015f, -0.05f);
        }
    }

    // Regresa el arma a su posicion normal con suavidad.
    private void UpdateViewModelKick()
    {
        if (viewModel != null)
        {
            viewModel.localPosition = Vector3.Lerp(
                viewModel.localPosition,
                viewModelBasePosition,
                14f * Time.deltaTime);
        }
    }

    // Crea marcas de impacto reutilizables para no crear objetos por disparo.
    private void CreateImpactPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject impact = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            impact.name = "Impacto" + (i + 1);
            impact.transform.localScale = Vector3.one * 0.09f;
            impact.layer = LayerMask.NameToLayer("Ignore Raycast");

            Collider impactCollider = impact.GetComponent<Collider>();
            if (impactCollider != null)
            {
                Destroy(impactCollider);
            }

            Renderer impactRenderer = impact.GetComponent<Renderer>();
            if (impactRenderer != null)
            {
                Material material = new Material(Shader.Find("Standard"));
                material.color = new Color(1f, 0.55f, 0.1f);
                impactRenderer.sharedMaterial = material;
            }

            impact.SetActive(false);
            impactPool.Add(impact);
        }
    }

    // Muestra una marca de impacto reutilizada en el punto golpeado.
    private void ShowImpact(Vector3 point)
    {
        if (impactPool.Count == 0)
        {
            return;
        }

        GameObject impact = impactPool[impactPoolIndex];
        impactPoolIndex = (impactPoolIndex + 1) % impactPool.Count;
        impact.transform.position = point;
        impact.SetActive(true);
        StartCoroutine(HideImpactRoutine(impact));
    }

    // Oculta la marca de impacto despues de 0.12 segundos.
    private IEnumerator HideImpactRoutine(GameObject impact)
    {
        yield return new WaitForSeconds(0.12f);
        impact.SetActive(false);
    }

    // Dibuja mira y municion temporales hasta el HUD definitivo.
    private void OnGUI()
    {
        UiScale.Apply();
        float centerX = UiScale.Width * 0.5f;
        float centerY = UiScale.Height * 0.5f;

        GUI.color = Color.white;
        GUI.Label(new Rect(centerX - 10f, centerY - 10f, 20f, 20f), "+");

        string ammoText = CurrentWeaponName + "  " + AmmoInMagazine + " / " + ReserveAmmo;
        if (isReloading)
        {
            ammoText += "  RECARGANDO";
        }

        GUIStyle ammoStyle = new GUIStyle(GUI.skin.label);
        ammoStyle.fontSize = 18;
        ammoStyle.fontStyle = FontStyle.Bold;
        ammoStyle.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(UiScale.Width - 320f, UiScale.Height - 50f, 300f, 30f), ammoText, ammoStyle);
    }

    // Define dano, cargador, cadencia y dispersion de cada arma.
    private void BuildCatalog()
    {
        weaponCatalog[WeaponType.Pistola] = new WeaponStats
        {
            DisplayName = "Pistola",
            Damage = 25f,
            MagazineSize = 12,
            StartReserveAmmo = 72,
            FireRate = 0.25f,
            ReloadTime = 1.2f,
            Automatic = false,
            Pellets = 1,
            Spread = 0.012f,
            Range = 100f
        };

        weaponCatalog[WeaponType.Subfusil] = new WeaponStats
        {
            DisplayName = "Subfusil",
            Damage = 16f,
            MagazineSize = 32,
            StartReserveAmmo = 128,
            FireRate = 0.09f,
            ReloadTime = 1.6f,
            Automatic = true,
            Pellets = 1,
            Spread = 0.03f,
            Range = 80f
        };

        weaponCatalog[WeaponType.Escopeta] = new WeaponStats
        {
            DisplayName = "Escopeta",
            Damage = 12f,
            MagazineSize = 6,
            StartReserveAmmo = 30,
            FireRate = 0.85f,
            ReloadTime = 2.2f,
            Automatic = false,
            Pellets = 8,
            Spread = 0.07f,
            Range = 35f
        };

        weaponCatalog[WeaponType.Rifle] = new WeaponStats
        {
            DisplayName = "Rifle",
            Damage = 32f,
            MagazineSize = 30,
            StartReserveAmmo = 120,
            FireRate = 0.13f,
            ReloadTime = 1.9f,
            Automatic = true,
            Pellets = 1,
            Spread = 0.018f,
            Range = 120f
        };

        weaponCatalog[WeaponType.Francotirador] = new WeaponStats
        {
            DisplayName = "Francotirador",
            Damage = 120f,
            MagazineSize = 5,
            StartReserveAmmo = 25,
            FireRate = 1.4f,
            ReloadTime = 2.6f,
            Automatic = false,
            Pellets = 1,
            Spread = 0.002f,
            Range = 200f
        };
    }
}

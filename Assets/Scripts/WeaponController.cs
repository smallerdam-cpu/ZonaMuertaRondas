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
    private Transform viewModel; // Contenedor del arma frente a la camara.
    private readonly Dictionary<WeaponType, GameObject> viewModels =
        new Dictionary<WeaponType, GameObject>(); // Modelo 3D de cada arma.
    private GameObject muzzleFlash; // Destello simple al disparar.
    private OwnedWeapon currentWeapon; // Arma equipada.
    private int currentWeaponIndex; // Indice del arma equipada.
    private float nextFireTime; // Momento en que puede disparar otra vez.
    private bool isReloading;
    private float reloadStartTime; // Inicio de la recarga para la barra.
    private float reloadDuration = 1f; // Duracion de la recarga actual.
    private readonly List<LineRenderer> tracerPool = new List<LineRenderer>(); // Balas visibles.
    private int tracerIndex; // Siguiente trazadora a reutilizar. // True mientras recarga.
    public bool WeaponsEnabled = true; // La barra lo apaga al elegir consumible.
    private bool isAiming; // True mientras apunta con clic derecho.
    private int impactPoolIndex; // Siguiente marca de impacto a reutilizar.
    private Vector3 viewModelBasePosition;
    private string viewAnim = ""; // Animacion procedural actual.
    private float viewAnimStart; // Inicio de la animacion.
    private float viewAnimDuration;
    private readonly System.Collections.Generic.List<Transform> armParts =
        new System.Collections.Generic.List<Transform>();
    private readonly System.Collections.Generic.List<Vector3> armBasePositions =
        new System.Collections.Generic.List<Vector3>(); // Duracion de la animacion. // Posicion normal del arma en pantalla.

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
        CreateTracerPool(16);
    }

    // Lee disparo, recarga, cambio de arma y apuntado cada frame.
    private void Update()
    {
        HandleWeaponSwitch();
        HandleAim();
        HandleReloadInput();
        HandleFireInput();
        if (Input.GetKeyDown(KeyCode.F) && !isReloading)
            PlayViewAnimation("inspect", 2.2f); // Admirar el arma con F.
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

    // La barra de 5 espacios manda el cambio de arma.
    private void HandleWeaponSwitch()
    {
    }

    // Equipa la pistola (espacio 1 de la barra).
    public void EquipPistol()
    {
        EquipWeapon(0);
    }

    // Equipa el arma principal: la ultima comprada (espacio 2).
    public bool EquipMainWeapon()
    {
        if (ownedWeapons.Count < 2) return false;
        EquipWeapon(ownedWeapons.Count - 1);
        return true;
    }

    // Nombre del arma principal para la barra, o vacio si no hay.
    public string MainWeaponName()
    {
        return ownedWeapons.Count < 2 ? "" : ownedWeapons[ownedWeapons.Count - 1].Stats.DisplayName;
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
        ShowCurrentViewModel();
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
        if (!WeaponsEnabled) return;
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
            if (AudioManager.Instance != null) AudioManager.Instance.DryFire();
            StartReload();
            nextFireTime = Time.time + 0.3f;
            return;
        }

        Shoot();
    }

    // Ejecuta un disparo hitscan con raycast desde el centro de la camara.
    private void Shoot()
    {
        PlayShootSound();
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
                Physics.AllLayers & ~(1 << 31), // Sin la capa del arma en pantalla.
                QueryTriggerInteraction.Ignore);

            RaycastHit? closestHit = FindClosestValidHit(hitCount);

            Vector3 endPoint = closestHit.HasValue
                ? closestHit.Value.point
                : cameraTransform.position + direction * currentWeapon.Stats.Range;
            ShowTracer(MuzzleWorldPosition(), endPoint);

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
        DamagePopups.ShowDamage(hit.point, damage, isHeadshot);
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

        if (AudioManager.Instance != null) AudioManager.Instance.Reload();
        reloadStartTime = Time.time;
        reloadDuration = currentWeapon.Stats.ReloadTime;
        PlayViewAnimation("reload", reloadDuration);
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

    // Crea los modelos 3D de las armas frente a la camara.
    // Los FBX estan en Assets/Resources/Armas y se cargan por nombre.
    private void CreateViewModel()
    {
        if (cameraTransform == null)
        {
            return;
        }

        // Camara exclusiva del arma: se dibuja encima del mundo,
        // asi el arma nunca traspasa casas, helicoptero ni paredes.
        if (playerCamera != null)
        {
            playerCamera.cullingMask &= ~(1 << 31);
            GameObject weaponCameraObject = new GameObject("CamaraArma");
            weaponCameraObject.transform.SetParent(cameraTransform);
            weaponCameraObject.transform.localPosition = Vector3.zero;
            weaponCameraObject.transform.localRotation = Quaternion.identity;
            Camera weaponCamera = weaponCameraObject.AddComponent<Camera>();
            weaponCamera.cullingMask = 1 << 31;
            weaponCamera.clearFlags = CameraClearFlags.Depth;
            weaponCamera.depth = playerCamera.depth + 1;
            weaponCamera.fieldOfView = 60f;
            weaponCamera.nearClipPlane = 0.01f;
            weaponCamera.farClipPlane = 10f;
        }

        GameObject viewModelObject = new GameObject("ArmaVista");
        viewModel = viewModelObject.transform;
        viewModel.SetParent(cameraTransform);
        viewModelBasePosition = new Vector3(0.17f, -0.24f, 0.5f);
        viewModel.localPosition = viewModelBasePosition;
        viewModel.localRotation = Quaternion.identity;

        CreateWeaponModel(WeaponType.Pistola, "Armas/PROP_01_Pistol");
        CreateWeaponModel(WeaponType.Subfusil, "Armas/PROP_04_SMG");
        CreateWeaponModel(WeaponType.Rifle, "Armas/PROP_06_AssaultRifle");
        CreateWeaponModel(WeaponType.Escopeta, "Armas/PROP_08_Shotgun");
        CreateWeaponModel(WeaponType.Francotirador, "Armas/PROP_09_SniperRifle");

        CreateArms();
        muzzleFlash = CreateMuzzleFlash();
        muzzleFlash.SetActive(false);
        ShowCurrentViewModel();
    }

    // Instancia el modelo de un arma y lo deja oculto hasta equiparla.
    private void CreateWeaponModel(WeaponType type, string resourcePath)
    {
        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
        {
            Debug.LogWarning("WeaponController: no se encontro Resources/" + resourcePath);
            return;
        }

        GameObject model = Instantiate(prefab, viewModel);
        model.name = "Modelo" + type;
        model.transform.localPosition = Vector3.zero;
        // El FBX entra acostado: -90 en X lo pone de pie y -90 en Y
        // gira el canon hacia el frente de la camara.
        model.transform.localRotation = Quaternion.Euler(-90f, 90f, 0f);
        model.transform.localScale = Vector3.one * 140f;
        SetLayerRecursive(model, 31); // Capa exclusiva de la camara del arma.
        model.SetActive(false);
        viewModels[type] = model;
    }

    // Muestra solo el modelo del arma equipada.
    private void ShowCurrentViewModel()
    {
        foreach (KeyValuePair<WeaponType, GameObject> pair in viewModels)
        {
            pair.Value.SetActive(currentWeapon != null && pair.Key == currentWeapon.Type);
        }
    }

    // Pone el modelo y sus hijos en una capa para que no bloquee disparos.
    private void SetLayerRecursive(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }

    // Fogonazo real: dos planos cruzados amarillos en la punta del canon.
    private GameObject CreateMuzzleFlash()
    {
        GameObject flash = new GameObject("Destello");
        flash.transform.SetParent(viewModel);
        flash.transform.localPosition = new Vector3(0f, 0.05f, 0.5f);
        flash.layer = 31;

        Material material = new Material(Shader.Find("Unlit/Transparent"));
        Texture2D flashTexture = Resources.Load<Texture2D>("Efectos/fogonazo");
        if (flashTexture != null)
        {
            material.mainTexture = flashTexture;
        }
        material.color = new Color(1f, 0.85f, 0.45f);

        for (int i = 0; i < 2; i++)
        {
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = "Llama" + (i + 1);
            plane.transform.SetParent(flash.transform);
            plane.transform.localPosition = Vector3.zero;
            plane.transform.localRotation = Quaternion.Euler(0f, i * 90f, 45f);
            plane.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            plane.layer = 31;
            Collider planeCollider = plane.GetComponent<Collider>();
            if (planeCollider != null) Destroy(planeCollider);
            Renderer planeRenderer = plane.GetComponent<Renderer>();
            if (planeRenderer != null) planeRenderer.sharedMaterial = material;
        }

        return flash;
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
        part.layer = 31;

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
        muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        float flashScale = Random.Range(0.8f, 1.25f);
        muzzleFlash.transform.localScale = Vector3.one * flashScale;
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
    // Animacion procedural del arma: reload, grenade, heal, plate, inspect.
    public void PlayViewAnimation(string name, float duration)
    {
        viewAnim = name;
        viewAnimStart = Time.time;
        viewAnimDuration = Mathf.Max(0.1f, duration);
    }

    // Brazos en primera persona: antebrazos con manga y manos al arma.
    private void CreateArms()
    {
        Material sleeve = new Material(Shader.Find("Standard"));
        sleeve.color = new Color(0.22f, 0.26f, 0.2f);
        sleeve.SetFloat("_Glossiness", 0f);
        Material skin = new Material(Shader.Find("Standard"));
        skin.color = new Color(0.72f, 0.52f, 0.4f);
        skin.SetFloat("_Glossiness", 0f);

        CreateArm(new Vector3(0.3f, -0.62f, -0.34f), new Vector3(0.0f, -0.12f, 0.0f), sleeve, skin);
        CreateArm(new Vector3(-0.52f, -0.66f, -0.26f), new Vector3(-0.06f, -0.14f, 0.36f), sleeve, skin);
    }

    private void CreateArm(Vector3 from, Vector3 to, Material sleeve, Material skin)
    {
        GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        arm.name = "Brazo";
        arm.transform.SetParent(viewModel);
        arm.layer = 31;
        Destroy(arm.GetComponent<Collider>());
        Vector3 middle = (from + to) * 0.5f;
        arm.transform.localPosition = middle;
        arm.transform.localRotation = Quaternion.FromToRotation(
            Vector3.up, (to - from).normalized);
        arm.transform.localScale = new Vector3(0.14f, Vector3.Distance(from, to) * 0.5f, 0.14f);
        arm.GetComponent<Renderer>().sharedMaterial = sleeve;
        armParts.Add(arm.transform);
        armBasePositions.Add(arm.transform.localPosition);

        GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hand.name = "Mano";
        hand.transform.SetParent(viewModel);
        hand.layer = 31;
        Destroy(hand.GetComponent<Collider>());
        hand.transform.localPosition = to;
        hand.transform.localScale = new Vector3(0.13f, 0.1f, 0.16f);
        hand.GetComponent<Renderer>().sharedMaterial = skin;
        armParts.Add(hand.transform);
        armBasePositions.Add(hand.transform.localPosition);
    }

    // Retroceso y animaciones procedurales del arma en pantalla.
    private void UpdateViewModelKick()
    {
        if (viewModel == null) return;

        Vector3 targetPosition = viewModelBasePosition;
        Quaternion targetRotation = Quaternion.identity;

        if (!string.IsNullOrEmpty(viewAnim))
        {
            float t = (Time.time - viewAnimStart) / viewAnimDuration;
            if (t >= 1f)
            {
                viewAnim = "";
            }
            else
            {
                float wave = Mathf.Sin(t * Mathf.PI); // Sube y baja suave.
                if (viewAnim == "reload")
                {
                    targetPosition += new Vector3(-0.08f, -0.22f, 0f) * wave;
                    targetRotation = Quaternion.Euler(38f * wave, 0f, 24f * wave);
                }
                else if (viewAnim == "grenade")
                {
                    targetPosition += new Vector3(0.12f, 0.3f, 0.18f) * wave;
                    targetRotation = Quaternion.Euler(-55f * wave, 0f, 0f);
                }
                else if (viewAnim == "heal")
                {
                    targetPosition += new Vector3(-0.14f, -0.3f, 0f) * wave;
                    targetRotation = Quaternion.Euler(20f * wave, 30f * wave, 0f);
                }
                else if (viewAnim == "plate")
                {
                    targetPosition += new Vector3(0f, -0.34f, -0.1f) * wave;
                    targetRotation = Quaternion.Euler(48f * wave, 0f, 0f);
                }
                else if (viewAnim == "inspect")
                {
                    float turn = Mathf.Sin(t * Mathf.PI * 2f);
                    targetPosition += new Vector3(-0.16f, 0.06f, 0f) * wave;
                    targetRotation = Quaternion.Euler(12f * wave, 55f * turn, 18f * wave);
                }
            }
        }

        // En curacion y placa los dos brazos suben al centro, visibles.
        float armLift = 0f;
        if (viewAnim == "heal" || viewAnim == "plate")
        {
            float t = Mathf.Clamp01((Time.time - viewAnimStart) / viewAnimDuration);
            armLift = Mathf.Sin(t * Mathf.PI);
        }
        for (int i = 0; i < armParts.Count; i++)
        {
            Vector3 offset = new Vector3(
                (i < 2 ? -0.1f : 0.16f) * armLift,
                0.34f * armLift,
                0.05f * armLift);
            armParts[i].localPosition = armBasePositions[i] + offset;
        }

        viewModel.localPosition = Vector3.Lerp(
            viewModel.localPosition, targetPosition, 12f * Time.deltaTime);
        viewModel.localRotation = Quaternion.Slerp(
            viewModel.localRotation, targetRotation, 12f * Time.deltaTime);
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

    // Posicion mundial aproximada de la punta del canon.
    private Vector3 MuzzleWorldPosition()
    {
        return cameraTransform.position
            + cameraTransform.right * 0.28f
            + cameraTransform.up * -0.2f
            + cameraTransform.forward * 0.9f;
    }

    // Crea lineas trazadoras reutilizables para las balas visibles.
    private void CreateTracerPool(int count)
    {
        Material material = new Material(Shader.Find("Particles/Standard Unlit"));
        material.color = new Color(1f, 0.85f, 0.35f);
        for (int i = 0; i < count; i++)
        {
            GameObject tracerObject = new GameObject("Bala" + (i + 1));
            LineRenderer line = tracerObject.AddComponent<LineRenderer>();
            line.material = material;
            line.startWidth = 0.012f;
            line.endWidth = 0.008f;
            line.positionCount = 2;
            line.enabled = false;
            tracerPool.Add(line);
        }
    }

    // Muestra una bala visible del canon al punto de impacto.
    private void ShowTracer(Vector3 from, Vector3 to)
    {
        if (tracerPool.Count == 0) return;
        LineRenderer line = tracerPool[tracerIndex];
        tracerIndex = (tracerIndex + 1) % tracerPool.Count;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.enabled = true;
        StartCoroutine(HideTracerRoutine(line));
    }

    // Oculta la trazadora tras un instante.
    private IEnumerator HideTracerRoutine(LineRenderer line)
    {
        yield return new WaitForSeconds(0.04f);
        if (line != null) line.enabled = false;
    }

    // Muestra una marca de impacto reutilizada en el punto golpeado.
    private void ShowImpact(Vector3 point)
    {
        // Chispas de impacto, sin bola.
        EffectsManager.Instance.Burst(point, new Color(1f, 0.8f, 0.4f), 6, 2f);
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

        if (isReloading)
        {
            float progress = Mathf.Clamp01((Time.time - reloadStartTime) / reloadDuration);
            float barWidth = 220f;
            float barX = centerX - barWidth * 0.5f;
            float barY = centerY + 36f;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.Box(new Rect(barX, barY, barWidth, 16f), "");
            GUI.color = new Color(1f, 0.75f, 0.15f);
            GUI.Box(new Rect(barX + 2f, barY + 2f, (barWidth - 4f) * progress, 12f), "");
            GUI.color = Color.white;
            GUIStyle reloadStyle = new GUIStyle(GUI.skin.label);
            reloadStyle.fontSize = 15;
            reloadStyle.fontStyle = FontStyle.Bold;
            reloadStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(barX, barY - 24f, barWidth, 22f), "RECARGANDO", reloadStyle);
        }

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

    // Sonido de disparo segun el arma equipada.
    private void PlayShootSound()
    {
        if (AudioManager.Instance == null) return;

        switch (currentWeapon.Type)
        {
            case WeaponType.Subfusil: AudioManager.Instance.ShootSmg(); break;
            case WeaponType.Escopeta: AudioManager.Instance.ShootShotgun(); break;
            case WeaponType.Rifle: AudioManager.Instance.ShootRifle(); break;
            case WeaponType.Francotirador: AudioManager.Instance.ShootSniper(); break;
            default: AudioManager.Instance.ShootPistol(); break;
        }
    }
}

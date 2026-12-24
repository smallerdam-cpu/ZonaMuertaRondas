using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Pool de zombies: crea 24 al inicio y los reutiliza toda la partida.
// Incluye una oleada de prueba temporal; el director de rondas llega despues.
public class ZombiePool : MonoBehaviour
{
    // Acceso global al pool para el director de rondas.
    public static ZombiePool Instance { get; private set; }

    [Header("Pool")]
    [SerializeField] private int poolSize = 24; // Maximo de zombies activos a la vez.

    [Header("Modelos Polyy (CC0)")]
    [SerializeField] private GameObject[] normalPrefabs; // cop, overalls, ragged, chef, red_hoodie.
    [SerializeField] private Avatar[] normalAvatars; // Avatar de cada normal, mismo orden.
    [SerializeField] private GameObject runnerPrefab; // zombie_runner: Corredor.
    [SerializeField] private Avatar runnerAvatar;
    [SerializeField] private GameObject bloaterPrefab; // zombie_bloater: Explosivo gordo.
    [SerializeField] private Avatar bloaterAvatar;
    [SerializeField] private GameObject brutePrefab; // Bruto.
    [SerializeField] private GameObject bossPrefab; // Jefe Hulk propio.
    [SerializeField] private Avatar bruteAvatar;
    [SerializeField] private RuntimeAnimatorController zombieAnimator; // ZombieAnimator con walk_loop.

    [Header("Oleada de prueba temporal")]
    [SerializeField] private bool spawnTestWave = false; // Apagar cuando exista director de rondas.
    [SerializeField] private int testWaveCount = 8; // Zombies de la prueba.
    [SerializeField] private float testSpawnInterval = 2f; // Segundos entre apariciones.
    [SerializeField] private float testZombieHealth = 100f; // Vida del zombie de prueba.
    [SerializeField] private float testZombieSpeed = 2.2f; // Velocidad del zombie de prueba.

    private readonly Queue<ZombieController> availableZombies = new Queue<ZombieController>(); // Zombies libres.
    private readonly Dictionary<ZombieController, GameObject[]> modelsByZombie =
        new Dictionary<ZombieController, GameObject[]>(); // [normal, runner, bloater, brute] por zombie.
    private Transform playerTransform; // Jugador que persiguen.
    private int activeZombieCount; // Zombies vivos ahora.
    private int spawnIndex; // Siguiente punto de aparicion a usar.

    // Se avisa cuando muere un zombie, con aviso de headshot para la economia.
    public event Action<ZombieType, bool> OnZombieKilled;

    // Zombies vivos en este momento.
    public int ActiveZombieCount
    {
        get { return activeZombieCount; }
    }

    // Crea el pool completo antes de jugar.
    private void Awake()
    {
        Instance = this;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        playerTransform = player != null ? player.transform : null;

        for (int i = 0; i < poolSize; i++)
        {
            ZombieController zombie = CreateZombie(i + 1, i);
            zombie.gameObject.SetActive(false);
            availableZombies.Enqueue(zombie);
        }
    }

    // Lanza la oleada de prueba si esta activada.
    private void Start()
    {
        if (spawnTestWave)
        {
            StartCoroutine(TestWaveRoutine());
        }
    }

    // Saca un zombie del pool en el siguiente spawn disponible.
    public bool SpawnZombie(ZombieType type, float health, float speed)
    {
        if (availableZombies.Count == 0 || playerTransform == null)
        {
            return false;
        }

        Vector3 spawnPosition = GetNextSpawnPosition();
        ZombieController zombie = availableZombies.Dequeue();
        ShowModelForType(zombie, type);

        if (!zombie.Activate(spawnPosition, health, speed, playerTransform, type))
        {
            availableZombies.Enqueue(zombie);
            return false;
        }

        activeZombieCount++;
        return true;
    }

    // Oleada temporal para probar persecucion, barricadas y disparos.
    private IEnumerator TestWaveRoutine()
    {
        yield return new WaitForSeconds(1f);

        for (int i = 0; i < testWaveCount; i++)
        {
            SpawnZombie(ZombieType.Normal, testZombieHealth, testZombieSpeed);
            yield return new WaitForSeconds(testSpawnInterval);
        }
    }

    // Elige spawn por turno y lo ajusta dentro del suelo navegable.
    private Vector3 GetNextSpawnPosition()
    {
        if (MapBootstrap.Instance == null || MapBootstrap.Instance.SpawnPoints.Count == 0)
        {
            return new Vector3(0f, 0f, 18f);
        }

        IReadOnlyList<SpawnPoint> spawnPoints = MapBootstrap.Instance.SpawnPoints;
        Vector3 position = spawnPoints[spawnIndex % spawnPoints.Count].transform.position;
        spawnIndex++;

        // El suelo llega a 28 metros; los spawns a 23 quedan sobre NavMesh.
        position.x = Mathf.Clamp(position.x, -45f, 45f);
        position.z = Mathf.Clamp(position.z, -45f, 45f);
        position.y = 0f;
        return position;
    }

    // Muestra el modelo segun el tipo: runner, bloater, brute o normal.
    private void ShowModelForType(ZombieController zombie, ZombieType type)
    {
        if (!modelsByZombie.TryGetValue(zombie, out GameObject[] models)) return;
        int index = 0;
        if (type == ZombieType.Corredor) index = 1;
        else if (type == ZombieType.Explosivo) index = 2;
        else if (type == ZombieType.Bruto) index = 3;
        else if (type == ZombieType.Jefe) index = 4;
        for (int i = 0; i < models.Length; i++)
        {
            if (models[i] != null) models[i].SetActive(i == index);
        }
    }

    // Crea un zombie con modelos Polyy, colliders invisibles y agente.
    private ZombieController CreateZombie(int number, int index)
    {
        GameObject zombieObject = new GameObject("Zombie" + number);
        zombieObject.transform.SetParent(transform);
        zombieObject.SetActive(false);
        zombieObject.AddComponent<NavMeshAgent>();

        CreatePart("Cuerpo", PrimitiveType.Capsule, new Vector3(0f, 0.95f, 0f),
            new Vector3(0.65f, 0.75f, 0.65f), Color.white, zombieObject.transform, true, false);
        CreatePart("Cabeza", PrimitiveType.Sphere, new Vector3(0f, 1.52f, 0f),
            Vector3.one * 0.46f, Color.white, zombieObject.transform, true, false);

        GameObject[] models = new GameObject[5];
        if (normalPrefabs != null && normalPrefabs.Length > 0)
        {
            int pick = index % normalPrefabs.Length;
            Avatar avatar = normalAvatars != null && pick < normalAvatars.Length
                ? normalAvatars[pick] : null;
            models[0] = CreateModel(normalPrefabs[pick], avatar, zombieObject.transform);
        }
        models[1] = CreateModel(runnerPrefab, runnerAvatar, zombieObject.transform);
        models[2] = CreateModel(bloaterPrefab, bloaterAvatar, zombieObject.transform);
        models[3] = CreateModel(brutePrefab, bruteAvatar, zombieObject.transform);
        models[4] = CreateModel(bossPrefab != null ? bossPrefab : brutePrefab, null, zombieObject.transform);
        for (int i = 1; i < models.Length; i++)
        {
            if (models[i] != null) models[i].SetActive(false);
        }

        ZombieController zombie = zombieObject.AddComponent<ZombieController>();
        zombie.OnDied += HandleZombieDied;
        zombie.OnReturnedToPool += HandleZombieReturnedToPool;
        modelsByZombie[zombie] = models;
        return zombie;
    }

    // Instancia un modelo GLB con su Avatar Humanoid y el Animator comun.
    private GameObject CreateModel(GameObject prefab, Avatar avatar, Transform parent)
    {
        if (prefab == null)
        {
            Debug.LogError("ZombiePool: falta asignar un modelo Polyy en el Inspector.");
            return null;
        }
        GameObject model = Instantiate(prefab, parent);
        model.name = "Modelo";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * 1.12f;

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = zombieAnimator;
        // Si no se asigno Avatar en el Inspector, usar el que ya
        // trae el prefab (Toon Zombies lo trae puesto).
        if ((avatar == null || !avatar.isValid) &&
            animator.avatar != null && animator.avatar.isValid)
        {
            avatar = animator.avatar;
        }
        if (avatar == null || !avatar.isValid)
        {
            Debug.LogWarning("ZombiePool: Avatar faltante o invalido en " +
                prefab.name + ", revisa su campo en el Inspector.");
            if (normalAvatars != null && normalAvatars.Length > 0)
                avatar = normalAvatars[0];
        }
        animator.avatar = avatar;
        animator.applyRootMotion = false;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // Acabado mate: sin brillo pulido en los modelos.
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            foreach (Material material in renderer.materials)
            {
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0f);
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
                if (material.HasProperty("_SpecularHighlights"))
                    material.SetFloat("_SpecularHighlights", 0f);
                material.DisableKeyword("_SPECULARHIGHLIGHTS_ON");
            }
        }
        return model;
    }

    // Devuelve el zombie al pool tras su animacion de muerte.
    private void HandleZombieReturnedToPool(ZombieController zombie)
    {
        if (zombie != null && !availableZombies.Contains(zombie))
        {
            availableZombies.Enqueue(zombie);
        }
    }

    private void OnDestroy()
    {
        foreach (ZombieController zombie in modelsByZombie.Keys)
        {
            if (zombie != null)
            {
                zombie.OnDied -= HandleZombieDied;
                zombie.OnReturnedToPool -= HandleZombieReturnedToPool;
            }
        }
    }

    // Crea una parte del zombie con o sin collider.
    private GameObject CreatePart(
        string partName,
        PrimitiveType primitive,
        Vector3 localPosition,
        Vector3 scale,
        Color color,
        Transform parent,
        bool keepCollider,
        bool visible)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = partName;
        part.transform.SetParent(parent);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = scale;

        if (!keepCollider)
        {
            Collider partCollider = part.GetComponent<Collider>();
            if (partCollider != null)
            {
                Destroy(partCollider);
            }
        }

        Renderer partRenderer = part.GetComponent<Renderer>();
        if (partRenderer != null)
        {
            partRenderer.enabled = visible;
            Material material = new Material(Shader.Find("Standard"));
            material.color = color;
            partRenderer.sharedMaterial = material;
        }

        return part;
    }

    // Recibe aviso de muerte, devuelve el zombie al pool y avisa la baja.
    private void HandleZombieDied(ZombieController zombie, ZombieType type, bool wasHeadshot)
    {
        activeZombieCount = Mathf.Max(0, activeZombieCount - 1);
        OnZombieKilled?.Invoke(type, wasHeadshot);
    }
}

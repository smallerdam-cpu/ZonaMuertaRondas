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

    [Header("Modelo real")]
    [SerializeField] private GameObject zombieModelPrefab; // char_zombie_walker_male del pack.
    [SerializeField] private GameObject survivorModelPrefab; // char_survivor_male: segundo aspecto.
    [SerializeField] private RuntimeAnimatorController zombieAnimator; // ZombieAnimator con walk_loop.

    [Header("Oleada de prueba temporal")]
    [SerializeField] private bool spawnTestWave = false; // Apagar cuando exista director de rondas.
    [SerializeField] private int testWaveCount = 8; // Zombies de la prueba.
    [SerializeField] private float testSpawnInterval = 2f; // Segundos entre apariciones.
    [SerializeField] private float testZombieHealth = 100f; // Vida del zombie de prueba.
    [SerializeField] private float testZombieSpeed = 2.2f; // Velocidad del zombie de prueba.

    private readonly Queue<ZombieController> availableZombies = new Queue<ZombieController>(); // Zombies libres.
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
            ZombieController zombie = CreateZombie(i + 1, i % 2 == 1);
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
        position.x = Mathf.Clamp(position.x, -24f, 24f);
        position.z = Mathf.Clamp(position.z, -24f, 24f);
        position.y = 0f;
        return position;
    }

    // Crea un zombie con modelo real, colliders invisibles y agente.
    private ZombieController CreateZombie(int number, bool useSurvivorModel)
    {
        GameObject zombieObject = new GameObject("Zombie" + number);
        zombieObject.transform.SetParent(transform);

        // Inactivo al crear el agente para no pedir NavMesh todavia.
        zombieObject.SetActive(false);

        zombieObject.AddComponent<NavMeshAgent>();

        // Colliders invisibles: reciben disparos sin tapar el modelo.
        // La cabeza conserva su collider propio para el headshot.
        CreatePart(
            "Cuerpo",
            PrimitiveType.Capsule,
            new Vector3(0f, 0.95f, 0f),
            new Vector3(0.65f, 0.75f, 0.65f),
            Color.white,
            zombieObject.transform,
            true,
            false);

        CreatePart(
            "Cabeza",
            PrimitiveType.Sphere,
            new Vector3(0f, 1.72f, 0f),
            Vector3.one * 0.42f,
            Color.white,
            zombieObject.transform,
            true,
            false);

        // Mitad del pool con cada modelo para variedad visual.
        // El Animator es el mismo: ambos rigs son Humanoid y las
        // animaciones de zombie se aplican al superviviente infectado.
        GameObject modelPrefab = useSurvivorModel && survivorModelPrefab != null
            ? survivorModelPrefab
            : zombieModelPrefab;

        if (modelPrefab != null)
        {
            // Modelo real del pack como hijo visual del zombie del pool.
            GameObject model = Instantiate(modelPrefab, zombieObject.transform);
            model.name = "Modelo";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            Animator animator = model.GetComponent<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = zombieAnimator;
                animator.applyRootMotion = false; // Manda el NavMeshAgent.
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }
        else
        {
            Debug.LogError("ZombiePool: falta asignar Zombie Model Prefab en el Inspector.");
        }

        ZombieController zombie = zombieObject.AddComponent<ZombieController>();
        zombie.OnDied += HandleZombieDied;
        return zombie;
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
        availableZombies.Enqueue(zombie);
        OnZombieKilled?.Invoke(type, wasHeadshot);
    }
}

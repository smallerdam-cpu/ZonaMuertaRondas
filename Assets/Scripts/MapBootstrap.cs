using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Construye el mapa prototipo al iniciar la escena Juego.
// Crea suelo, paredes, coberturas, barricadas, zona de compra y spawns.
// Despues construye el NavMesh para que los zombies puedan navegar.
public partial class MapBootstrap : MonoBehaviour
{
    [SerializeField] private GameObject carFirePrefab; // VFX_Fire_01_Big_Smoke de Vefects.
    [SerializeField] private GameObject carPrefab; // old_rusty_car GLB.
    [SerializeField] private Texture2D[] carTextures; // Colores y quemado.
    [SerializeField] private GameObject containerPrefab; // Contenedor 3D mapa 2.
    [SerializeField] private GameObject[] housePrefabs; // Casas SketchUp configuradas.
    [SerializeField] private GameObject casasPueblo; // Casas acomodadas a mano en escena.
    [SerializeField] private bool mapaManual; // Escena Pueblo: terreno y casas a mano.
    [SerializeField] private GameObject vendingMachinePrefab; // MaquinaDeArmas: modelo real de la tienda.
    private int houseIndex;
    private int carIndex;
    // Acceso global al mapa para rondas, tienda y zombies.
    public static MapBootstrap Instance { get; private set; }

    private readonly List<SpawnPoint> spawnPoints = new List<SpawnPoint>(); // Puntos de aparicion.
    private readonly List<Barricade> barricades = new List<Barricade>(); // Barricadas del mapa.
    private BuyZone buyZone; // Zona de compra.
    private Vector3 vendingMachinePosition; // Posicion de la maquina expendedora.
    private Transform vendingMachine; // Maquina, para moverla lejos cada ronda.
    private Transform buyZoneTransform; // Zona de compra, se mueve con la maquina.
    // Materiales y texturas compartidos: cientos de cajas, pocos materiales.
    private readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
    private readonly Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
    private Transform mapRoot; // Padre de todo lo creado por el mapa.

    // Lista de puntos donde pueden aparecer zombies.
    public IReadOnlyList<SpawnPoint> SpawnPoints
    {
        get { return spawnPoints; }
    }

    // Lista de barricadas que los zombies pueden atacar.
    public IReadOnlyList<Barricade> Barricades
    {
        get { return barricades; }
    }

    // Zona donde el jugador podra comprar.
    public BuyZone BuyZone
    {
        get { return buyZone; }
    }

    // Posicion de la maquina expendedora para la tienda.
    public Vector3 VendingMachinePosition
    {
        get { return vendingMachinePosition; }
    }

    // Crea el mapa antes de que empiece la partida.
    private void Awake()
    {
        Instance = this;

        GameObject rootObject = new GameObject("Mapa");
        mapRoot = rootObject.transform;

        if (!mapaManual) CreateFloor();
        bool yard = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1;
        if (casasPueblo != null && !mapaManual) casasPueblo.SetActive(!yard);
        if (!yard && !mapaManual) CreatePerimeterWalls();
        if (yard && !mapaManual) CreateContainerYard(); else if (!yard && !mapaManual) CreateCover();
        if (!yard) CreateBarricades();
        CreateBuyZone();
        CreateVendingMachine();
        CreateSpawnPoints();
        BuildNavMeshNow();
        CreateNightLighting();
    }

    // Solo editor: construye el mapa sin Play para captura.
    // No se guarda en la escena ni entra al juego.
    public void BuildPreview()
    {
        ClearPreview();
        Instance = this;
        GameObject rootObject = new GameObject("MapaPreview");
        rootObject.hideFlags = HideFlags.DontSaveInEditor;
        mapRoot = rootObject.transform;
        if (!mapaManual) CreateFloor();
        bool yard = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1;
        if (casasPueblo != null && !mapaManual) casasPueblo.SetActive(!yard);
        if (!yard && !mapaManual) CreatePerimeterWalls();
        if (yard && !mapaManual) CreateContainerYard(); else if (!yard && !mapaManual) CreateCover();
        if (!yard) CreateBarricades();
        CreateBuyZone();
        CreateVendingMachine();
        CreateSpawnPoints();
        CreateNightLighting();
    }

    // Solo editor: borra la vista previa del mapa.
    public void ClearPreview()
    {
        GameObject preview = GameObject.Find("MapaPreview");
        if (preview != null) DestroyImmediate(preview);
    }

    // Construye el NavMesh en Awake, antes de que el pool cree zombies.
    // Fuerza la configuracion por codigo para no depender del Inspector.
    private void BuildNavMeshNow()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();

        if (surface == null)
        {
            surface = gameObject.AddComponent<NavMeshSurface>();
        }

        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
        surface.BuildNavMesh();
    }

    // Noche: niebla, luna azul debil y farolas sin sombras.
    private void CreateNightLighting()
    {
        // Mapa 2 es de dia: sin niebla, cielo claro, sol fuerte.
        if (PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1)
        {
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.65f, 0.68f);
            // Skybox de dia ya descargado en el proyecto.
            Material daySky = Resources.Load<Material>("Texturas/Sunny2 Skybox");
            if (daySky == null)
            {
                daySky = new Material(Shader.Find("Skybox/Procedural"));
                daySky.SetColor("_SkyTint", new Color(0.45f, 0.65f, 0.9f));
            }
            RenderSettings.skybox = daySky;
            Light sun = FindObjectOfType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = new Color(1f, 0.95f, 0.85f);
                sun.intensity = 1.15f;
                sun.shadowStrength = 0.55f;
            }
            GameObject rain = GameObject.Find("Lluvia");
            if (rain != null) Destroy(rain);
            return;
        }

        RenderSettings.fog = false; // Sin niebla: se ven los edificios del fondo.
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.07f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 5f;
        RenderSettings.fogEndDistance = 30f;
        // Sombras solo cerca y pocas luces por pixel: lo que mas pesa.
        QualitySettings.shadowDistance = 38f;
        QualitySettings.pixelLightCount = 2;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.09f);

        // Cielo nocturno con estrellas si esta el material; si no, procedural.
        Material starrySky = Resources.Load<Material>("Texturas/StarryNight Skybox");
        if (starrySky != null)
        {
            RenderSettings.skybox = starrySky;
        }
        else
        {
            Material nightSky = new Material(Shader.Find("Skybox/Procedural"));
            nightSky.SetFloat("_Exposure", 0.25f);
            nightSky.SetColor("_SkyTint", new Color(0.03f, 0.05f, 0.1f));
            nightSky.SetColor("_GroundColor", new Color(0.01f, 0.01f, 0.02f));
            RenderSettings.skybox = nightSky;
        }

        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.Skybox;
        }

        Light moon = FindObjectOfType<Light>();
        if (moon != null && moon.type == LightType.Directional)
        {
            moon.color = new Color(0.45f, 0.55f, 0.75f);
            moon.intensity = 0.22f;
            moon.shadowStrength = 0.55f;
        }

    }

    // Farola: poste simple con luz puntual sin sombras.
    private void CreateLamp(Vector3 position, Color color, float intensity, float range)
    {
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Farola";
        pole.transform.position = new Vector3(position.x, position.y * 0.5f, position.z);
        pole.transform.localScale = new Vector3(0.12f, position.y * 0.5f, 0.12f);
        pole.layer = LayerMask.NameToLayer("Ignore Raycast");
        Collider poleCollider = pole.GetComponent<Collider>();
        if (poleCollider != null) Destroy(poleCollider);
        Renderer poleRenderer = pole.GetComponent<Renderer>();
        if (poleRenderer != null)
        {
            Material poleMaterial = new Material(Shader.Find("Standard"));
            poleMaterial.color = new Color(0.08f, 0.08f, 0.09f);
            poleRenderer.sharedMaterial = poleMaterial;
        }

        GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "Foco";
        bulb.transform.position = position;
        bulb.transform.localScale = Vector3.one * 0.32f;
        bulb.layer = LayerMask.NameToLayer("Ignore Raycast");
        Collider bulbCollider = bulb.GetComponent<Collider>();
        if (bulbCollider != null) Destroy(bulbCollider);
        Renderer bulbRenderer = bulb.GetComponent<Renderer>();
        if (bulbRenderer != null)
        {
            Material bulbMaterial = new Material(Shader.Find("Unlit/Color"));
            bulbMaterial.color = color;
            bulbRenderer.sharedMaterial = bulbMaterial;
        }

        GameObject lightObject = new GameObject("LuzFarola");
        lightObject.transform.position = position;
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    // Crea el suelo principal de 56 por 56 metros, con area exterior para spawns.
    private void CreateFloor()
    {
        CreateBox(
            "Suelo",
            new Vector3(0f, -0.5f, 0f),
            new Vector3(96f, 1f, 96f),
            new Color(0.16f, 0.17f, 0.18f),
            mapRoot);
    }

    // Crea paredes perimetrales con huecos para las barricadas.
    private void CreatePerimeterWalls()
    {
        Color wallColor = new Color(0.38f, 0.4f, 0.43f);

        // Norte y sur: hueco central de 4 metros para barricada.
        CreateBox("ParedNorteIzquierda", new Vector3(-20f, 2.5f, 38f), new Vector3(36f, 5f, 1f), wallColor, mapRoot);
        CreateBox("ParedNorteDerecha", new Vector3(20f, 2.5f, 38f), new Vector3(36f, 5f, 1f), wallColor, mapRoot);
        CreateBox("ParedSurIzquierda", new Vector3(-20f, 2.5f, -38f), new Vector3(36f, 5f, 1f), wallColor, mapRoot);
        CreateBox("ParedSurDerecha", new Vector3(20f, 2.5f, -38f), new Vector3(36f, 5f, 1f), wallColor, mapRoot);

        // Este: hueco central de 4 metros.
        CreateBox("ParedEsteSur", new Vector3(38f, 2.5f, -20f), new Vector3(1f, 5f, 36f), wallColor, mapRoot);
        CreateBox("ParedEsteNorte", new Vector3(38f, 2.5f, 20f), new Vector3(1f, 5f, 36f), wallColor, mapRoot);

        // Oeste: hueco entre z 14 y z 18 para variar rutas.
        CreateBox("ParedOesteSur", new Vector3(-38f, 2.5f, -12f), new Vector3(1f, 5f, 52f), wallColor, mapRoot);
        CreateBox("ParedOesteNorte", new Vector3(-38f, 2.5f, 28f), new Vector3(1f, 5f, 20f), wallColor, mapRoot);
    }

    // Barril de metal como obstaculo.
    private void CreateBarrel(Vector3 position)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "TamborExplosivo";
        barrel.transform.SetParent(mapRoot);
        barrel.transform.position = position + new Vector3(0f, 0.55f, 0f);
        barrel.transform.localScale = new Vector3(0.75f, 0.55f, 0.75f);
        // Tambor rojo de metal con textura real y explosion al dispararle.
        Material barrelMaterial = new Material(Shader.Find("Standard"));
        Texture2D barrelTexture = Resources.Load<Texture2D>("Texturas/tambor");
        if (barrelTexture != null) barrelMaterial.mainTexture = barrelTexture;
        else barrelMaterial.color = new Color(0.72f, 0.1f, 0.08f);
        barrelMaterial.SetFloat("_Glossiness", 0.25f);
        barrel.GetComponent<Renderer>().material = barrelMaterial;
        barrel.AddComponent<ExplosiveBarrel>();
    }

    // Carro del mapa: modelo GLB con variedad de color, explota a disparos.
    private void CreateBurningCar(Vector3 position, float rotationY, Color color)
    {
        GameObject car = new GameObject("CarroEncendido");
        car.transform.SetParent(mapRoot);
        car.transform.position = position;
        car.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

        if (carPrefab != null)
        {
            GameObject model = Instantiate(carPrefab, car.transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one * 0.01f; // GLB en cm.

            if (carTextures != null && carTextures.Length > 0)
            {
                Texture2D tex = carTextures[carIndex % carTextures.Length];
                carIndex++;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                    foreach (Material m in r.materials)
                        if (m.HasProperty("_MainTex")) m.mainTexture = tex;
            }

            BoxCollider box = car.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.7f, 0f);
            box.size = new Vector3(4.2f, 1.4f, 1.9f);
        }
        else
        {
            CreateBox("Carroceria", new Vector3(0f, 0.65f, 0f),
                new Vector3(4.2f, 0.8f, 1.9f), color, car.transform);
        }

        // Solo humo al inicio; explota si le disparan mucho y queda en fuego.
        car.AddComponent<CarExplosive>().SetFirePrefab(carFirePrefab);
    }

    // Helicoptero caido al centro de la plaza, como cobertura grande.
    private void CreateHelicopter(Vector3 position, float rotationY)
    {
        GameObject heli = new GameObject("HelicopteroCaido");
        heli.transform.SetParent(mapRoot);
        heli.transform.position = position;
        heli.transform.rotation = Quaternion.Euler(0f, rotationY, 12f);
        Transform root = heli.transform;
        Color metal = new Color(0.22f, 0.24f, 0.26f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Fuselaje";
        body.transform.SetParent(root);
        body.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        body.transform.localScale = new Vector3(2.4f, 3.4f, 2.4f);
        body.GetComponent<Renderer>().material.color = metal;

        CreateBox("ColaHelicoptero", new Vector3(-5.2f, 1.6f, 0f),
            new Vector3(4.5f, 0.7f, 0.7f), metal, root);
        CreateBox("VentanaHelicoptero", new Vector3(1.8f, 1.7f, 1.05f),
            new Vector3(1.6f, 0.9f, 0.15f), new Color(0.05f, 0.08f, 0.12f), root);

        for (int i = 0; i < 3; i++)
        {
            GameObject blade = CreateBox("AspaRota", new Vector3(0f, 2.9f, 0f),
                new Vector3(7f, 0.08f, 0.45f), new Color(0.15f, 0.15f, 0.16f), root);
            blade.transform.localRotation = Quaternion.Euler(i * 14f, i * 60f, 0f);
        }
    }

    // Lluvia sobre todo el mapa con un solo sistema de particulas.
    private void CreateRain()
    {
        GameObject rain = new GameObject("Lluvia");
        rain.transform.SetParent(mapRoot);
        rain.transform.position = new Vector3(0f, 18f, 0f);
        ParticleSystem particles = rain.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.startLifetime = 1.1f;
        main.startSpeed = 0f;
        main.startSize = 0.025f;
        main.startColor = new Color(0.7f, 0.8f, 0.95f, 0.28f);
        main.maxParticles = 2500;
        main.gravityModifier = 2.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 1300f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(82f, 1f, 82f);
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.05f;
        renderer.lengthScale = 1.4f;
    }

    // Mueve la tienda al punto mas lejos del jugador entre cuatro esquinas.
    public void MoveShopFarFrom(Vector3 playerPosition)
    {
        bool yard = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1;
        Vector3[] spots = yard
            ? new[] { new Vector3(14f, 0f, 14f), new Vector3(-14f, 0f, 14f),
                      new Vector3(14f, 0f, -14f), new Vector3(-14f, 0f, -14f) }
            : new[] { new Vector3(30f, 0f, 21f), new Vector3(-30f, 0f, 21f),
                      new Vector3(30f, 0f, -21f), new Vector3(-30f, 0f, -21f) };

        Vector3 best = spots[0];
        float bestDistance = -1f;
        foreach (Vector3 spot in spots)
        {
            float distance = Vector3.Distance(playerPosition, spot);
            if (distance > bestDistance)
            {
                bestDistance = distance;
                best = spot;
            }
        }

        vendingMachinePosition = best;
        if (vendingMachine != null) vendingMachine.position = best;
        if (buyZoneTransform != null) buyZoneTransform.position = best;
    }

    // Crea las cuatro barricadas en los huecos de las paredes.
    private void CreateBarricades()
    {
        CreateBarricade("BarricadaNorte", new Vector3(0f, 0f, 38f), 0f);
        CreateBarricade("BarricadaSur", new Vector3(0f, 0f, -38f), 0f);
        CreateBarricade("BarricadaEste", new Vector3(38f, 0f, 0f), 90f);
        CreateBarricade("BarricadaOeste", new Vector3(-38f, 0f, 16f), 90f);
    }

    // Crea una barricada con collider, obstaculo NavMesh y cinco tablas.
    private void CreateBarricade(string objectName, Vector3 position, float rotationY)
    {
        GameObject barricadeObject = new GameObject(objectName);

        // Ignore Raycast queda fuera del bake del NavMesh: asi el hueco de
        // la barricada NO queda grabado en la malla y al romperse el paso
        // se abre de verdad. Mientras vive, bloquea el NavMeshObstacle
        // con carving; el collider sigue bloqueando al jugador.
        barricadeObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        barricadeObject.transform.SetParent(mapRoot);
        barricadeObject.transform.position = position;
        barricadeObject.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);

        BoxCollider boxCollider = barricadeObject.AddComponent<BoxCollider>();
        boxCollider.center = new Vector3(0f, 1.1f, 0f);
        boxCollider.size = new Vector3(4f, 2.2f, 0.4f);

        NavMeshObstacle obstacle = barricadeObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = new Vector3(0f, 1.1f, 0f);
        obstacle.size = new Vector3(4f, 2.2f, 0.4f);
        obstacle.carving = true;

        Barricade barricade = barricadeObject.AddComponent<Barricade>();
        Color plankColor = new Color(0.5f, 0.34f, 0.18f);

        for (int i = 0; i < 5; i++)
        {
            float plankY = 0.35f + i * 0.42f;
            GameObject plank = CreateBox(
                "Tabla" + (i + 1),
                new Vector3(0f, plankY, 0f),
                new Vector3(4f, 0.28f, 0.18f),
                plankColor,
                barricadeObject.transform);

            plank.layer = LayerMask.NameToLayer("Ignore Raycast");

            // Las tablas son solo visuales; el bloqueo lo hace el padre.
            Collider plankCollider = plank.GetComponent<Collider>();
            if (plankCollider != null)
            {
                Destroy(plankCollider);
            }

            barricade.RegisterPlank(plank);
        }

        barricades.Add(barricade);
    }

    // Crea la zona de compra verde cerca del inicio del jugador.
    private void CreateBuyZone()
    {
        GameObject zoneObject = new GameObject("ZonaCompra");
        zoneObject.transform.SetParent(mapRoot);
        zoneObject.transform.position = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1 ? new Vector3(14f, 0f, 14f) : new Vector3(30f, 0f, 21f);
        buyZoneTransform = zoneObject.transform;
        zoneObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        BoxCollider trigger = zoneObject.AddComponent<BoxCollider>();
        trigger.center = new Vector3(0f, 1.5f, 0f);
        trigger.size = new Vector3(7f, 3f, 5f);
        trigger.isTrigger = true;

        GameObject floorMark = CreateBox(
            "MarcaZonaCompra",
            new Vector3(0f, 0.03f, 0f),
            new Vector3(7f, 0.06f, 5f),
            new Color(0.1f, 0.65f, 0.25f),
            zoneObject.transform);
        floorMark.layer = LayerMask.NameToLayer("Ignore Raycast");

        Collider markCollider = floorMark.GetComponent<Collider>();
        if (markCollider != null)
        {
            Destroy(markCollider);
        }

        buyZone = zoneObject.AddComponent<BuyZone>();
    }

    // Crea la maquina expendedora junto a la zona de compra.
    // Ahi compra el jugador armas, municion y apoyo en cualquier momento.
    private void CreateVendingMachine()
    {
        vendingMachinePosition = PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1 ? new Vector3(14f, 0f, 14f) : new Vector3(30f, 0f, 21f);

        GameObject machine = new GameObject("MaquinaExpendedora");
        machine.transform.SetParent(mapRoot);
        machine.transform.position = vendingMachinePosition;
        vendingMachine = machine.transform;
        machine.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

        // Modelo real MaquinaDeArmas si esta asignado en el Inspector.
        // Conserva su rotacion y escala del prefab; solo se centra en la zona.
        if (vendingMachinePrefab != null)
        {
            GameObject model = Instantiate(vendingMachinePrefab, machine.transform);
            model.transform.localPosition = new Vector3(0f, 1.22f, 0f);
            return;
        }

        // Cuerpo principal rojo con collider para no atravesarla.
        CreateBox(
            "Cuerpo",
            new Vector3(0f, 1.1f, 0f),
            new Vector3(1.4f, 2.2f, 0.8f),
            new Color(0.75f, 0.12f, 0.12f),
            machine.transform);

        // Pantalla verde brillante de frente.
        GameObject screen = CreateBox(
            "Pantalla",
            new Vector3(0f, 1.45f, 0.43f),
            new Vector3(1f, 0.8f, 0.06f),
            new Color(0.2f, 0.95f, 0.45f),
            machine.transform);
        Destroy(screen.GetComponent<Collider>());

        // Letrero amarillo arriba.
        GameObject sign = CreateBox(
            "Letrero",
            new Vector3(0f, 2.35f, 0f),
            new Vector3(1.6f, 0.3f, 0.9f),
            new Color(1f, 0.8f, 0.15f),
            machine.transform);
        Destroy(sign.GetComponent<Collider>());

        // Ranura de entrega abajo.
        GameObject slot = CreateBox(
            "Ranura",
            new Vector3(0f, 0.45f, 0.43f),
            new Vector3(0.9f, 0.5f, 0.06f),
            new Color(0.08f, 0.08f, 0.1f),
            machine.transform);
        Destroy(slot.GetComponent<Collider>());
    }

    // Crea puntos de aparicion fuera de cada barricada y en esquinas.
    private void CreateSpawnPoints()
    {
        // Mapa 2 chico: spawns adentro, en esquinas del patio.
        if (PlayerPrefs.GetInt("ZonaMuerta_Mapa", 0) == 1)
        {
            Vector3[] inside = {
                new Vector3(-16f, 0f, 16f), new Vector3(16f, 0f, 16f),
                new Vector3(-16f, 0f, -16f), new Vector3(16f, 0f, -16f),
                new Vector3(0f, 0f, 12f), new Vector3(0f, 0f, -10f) };
            GameObject rootIn = new GameObject("PuntosAparicion");
            rootIn.transform.SetParent(mapRoot);
            for (int i = 0; i < inside.Length; i++)
            {
                GameObject o = new GameObject("Spawn" + (i + 1));
                o.transform.SetParent(rootIn.transform);
                o.transform.position = inside[i];
                SpawnPoint sp = o.AddComponent<SpawnPoint>();
                sp.Initialize(i + 1);
                spawnPoints.Add(sp);
            }
            return;
        }
        Vector3[] positions =
        {
            new Vector3(0f, 0f, 42f),
            new Vector3(0f, 0f, -42f),
            new Vector3(42f, 0f, 0f),
            new Vector3(-42f, 0f, 16f),
            new Vector3(-30f, 0f, 42f),
            new Vector3(30f, 0f, 42f),
            new Vector3(-30f, 0f, -42f),
            new Vector3(30f, 0f, -42f)
        };

        GameObject spawnsRoot = new GameObject("PuntosAparicion");
        spawnsRoot.transform.SetParent(mapRoot);

        for (int i = 0; i < positions.Length; i++)
        {
            GameObject spawnObject = new GameObject("Spawn" + (i + 1));
            spawnObject.transform.SetParent(spawnsRoot.transform);
            spawnObject.transform.position = positions[i];

            SpawnPoint spawnPoint = spawnObject.AddComponent<SpawnPoint>();
            spawnPoint.Initialize(i + 1);
            spawnPoints.Add(spawnPoint);
        }
    }

    // Crea un cubo con material de color y collider.
    private GameObject CreateBox(
        string objectName,
        Vector3 localPosition,
        Vector3 scale,
        Color color,
        Transform parent)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = objectName;
        box.transform.SetParent(parent);
        box.transform.localPosition = localPosition;
        box.transform.localRotation = Quaternion.identity;
        box.transform.localScale = scale;

        // Estatico para batching, salvo carros y maquina que se mueven/queman.
        if (parent != null && parent.name != "CarroEncendido" &&
            parent.name != "MaquinaExpendedora" && parent.name != "ZonaCompra")
        {
            box.isStatic = true;
        }

        Renderer boxRenderer = box.GetComponent<Renderer>();
        if (boxRenderer != null)
        {
            boxRenderer.sharedMaterial = GetBoxMaterial(objectName, scale, color);
            // Detalles chicos no proyectan sombra: menos shadow casters.
            if (objectName.StartsWith("Ventana") || objectName.StartsWith("Puerta") ||
                objectName.StartsWith("Franja") || objectName.StartsWith("Zocalo") ||
                objectName.StartsWith("Cornisa") || objectName.StartsWith("Escombro") ||
                objectName.StartsWith("Clima") || objectName.StartsWith("Tubo") ||
                objectName.StartsWith("Poste") || objectName.StartsWith("Escalon") ||
                objectName == "Suelo")
            {
                boxRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        return box;
    }

    // Material compartido por nombre, color y repeticion de textura.
    private Material GetBoxMaterial(string objectName, Vector3 scale, Color color)
    {
        string textureName = null;
        if (objectName == "Suelo") textureName = "Texturas/suelo";
        else if (objectName.StartsWith("Pared") || objectName.StartsWith("Muro") || objectName == "BloqueCentral")
            textureName = "Texturas/pared";
        else if (objectName.StartsWith("Techo")) textureName = "Texturas/techo";
        else if (objectName.StartsWith("Puerta")) textureName = "Texturas/puerta";
        else if (objectName.StartsWith("Ventana")) textureName = "Texturas/ventana";

        bool singleTexture = objectName.StartsWith("Puerta") || objectName.StartsWith("Ventana");
        float repeatX = singleTexture ? 1f : Mathf.Max(scale.x, scale.z) / 2.5f;
        float repeatY = singleTexture ? 1f
            : objectName == "Suelo" ? scale.z / 2.5f : scale.y / 2.5f;

        string key = objectName + "|" + color + "|" +
            repeatX.ToString("F2") + "x" + repeatY.ToString("F2");
        Material material;
        if (materialCache.TryGetValue(key, out material)) return material;

        material = new Material(Shader.Find("Standard"));
        material.color = color;
        material.SetFloat("_Glossiness", 0f);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_SpecularHighlights", 0f);
        material.DisableKeyword("_SPECULARHIGHLIGHTS_ON");

        if (textureName != null)
        {
            Texture2D texture;
            if (!textureCache.TryGetValue(textureName, out texture))
            {
                texture = Resources.Load<Texture2D>(textureName);
                textureCache[textureName] = texture;
            }
            if (texture != null)
            {
                material.mainTexture = texture;
                material.color = objectName == "ParedCasa" ? color : Color.white;
                material.mainTextureScale = new Vector2(repeatX, repeatY);
            }
        }

        materialCache[key] = material;
        return material;
    }
}

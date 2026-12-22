using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Construye el mapa prototipo al iniciar la escena Juego.
// Crea suelo, paredes, coberturas, barricadas, zona de compra y spawns.
// Despues construye el NavMesh para que los zombies puedan navegar.
public class MapBootstrap : MonoBehaviour
{
    [SerializeField] private GameObject carFirePrefab; // VFX_Fire_01_Big_Smoke de Vefects.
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

        CreateFloor();
        CreatePerimeterWalls();
        CreateCover();
        CreateBarricades();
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
        CreateFloor();
        CreatePerimeterWalls();
        CreateCover();
        CreateBarricades();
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
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.07f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 8f;
        RenderSettings.fogEndDistance = 42f;
        // Sombras solo cerca y pocas luces por pixel: lo que mas pesa.
        QualitySettings.shadowDistance = 38f;
        QualitySettings.pixelLightCount = 2;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.13f, 0.16f);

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
        if (mapRoot != null) pole.transform.SetParent(mapRoot);
        pole.transform.position = new Vector3(position.x, position.y * 0.5f, position.z);
        pole.transform.localScale = new Vector3(0.12f, position.y * 0.5f, 0.12f);
        pole.layer = LayerMask.NameToLayer("Ignore Raycast");
        Collider poleCollider = pole.GetComponent<Collider>();
        if (poleCollider != null) Destroy(poleCollider);
        Renderer poleRenderer = pole.GetComponent<Renderer>();
        if (poleRenderer != null)
        {
            poleRenderer.sharedMaterial = GetSimpleMaterial("FarolaPoste", "Standard", new Color(0.08f, 0.08f, 0.09f));
        }

        GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "Foco";
        if (mapRoot != null) bulb.transform.SetParent(mapRoot);
        bulb.transform.position = position;
        bulb.transform.localScale = Vector3.one * 0.32f;
        bulb.layer = LayerMask.NameToLayer("Ignore Raycast");
        Collider bulbCollider = bulb.GetComponent<Collider>();
        if (bulbCollider != null) Destroy(bulbCollider);
        Renderer bulbRenderer = bulb.GetComponent<Renderer>();
        if (bulbRenderer != null)
        {
            bulbRenderer.sharedMaterial = GetSimpleMaterial("FarolaFoco|" + color, "Unlit/Color", color);
        }

        GameObject lightObject = new GameObject("LuzFarola");
        if (mapRoot != null) lightObject.transform.SetParent(mapRoot);
        lightObject.transform.position = position;
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    // Material plano compartido por clave para farolas y detalles.
    private Material GetSimpleMaterial(string key, string shaderName, Color color)
    {
        if (materialCache.TryGetValue(key, out Material cached)) return cached;
        Shader shader = Shader.Find(shaderName);
        Material material = new Material(shader != null ? shader : Shader.Find("Standard"));
        material.color = color;
        materialCache[key] = material;
        return material;
    }

    // Crea el suelo principal de 96 por 96 metros, con area exterior para spawns.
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

    // Pueblo pequeno estilo Occupation: casas repetidas y plaza central.
    private void CreateCover()
    {
        Color crateColor = new Color(0.45f, 0.3f, 0.16f);
        Color concreteColor = new Color(0.5f, 0.52f, 0.54f);

        // Diez casas en dos filas: entre ellas quedan callejones de 6 m.
        float[] filasZ = { 28f, 14f, 0f, -14f, -28f };
        Color[] tonos =
        {
            new Color(0.78f, 0.68f, 0.52f), new Color(0.72f, 0.6f, 0.46f),
            new Color(0.75f, 0.64f, 0.5f), new Color(0.8f, 0.7f, 0.55f),
            new Color(0.7f, 0.58f, 0.44f)
        };
        for (int i = 0; i < filasZ.Length; i++)
        {
            CreateHouse(new Vector3(-17f, 0f, filasZ[i]), 90f, tonos[i]);
            CreateHouse(new Vector3(17f, 0f, filasZ[i]), -90f, tonos[(i + 2) % tonos.Length]);
        }

        // Edificios grandes en las esquinas, con callejones a las casas.
        CreateBuilding(new Vector3(-30f, 0f, 30f), 14f, new Color(0.62f, 0.55f, 0.47f));
        CreateBuilding(new Vector3(30f, 0f, 30f), 18f, new Color(0.55f, 0.52f, 0.5f));
        CreateBuilding(new Vector3(-30f, 0f, -30f), 12f, new Color(0.66f, 0.58f, 0.48f));
        CreateBuilding(new Vector3(30f, 0f, -30f), 16f, new Color(0.58f, 0.54f, 0.52f));

        CreateBox("Caja1", new Vector3(-6f, 0.6f, -4f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja2", new Vector3(-6f, 1.8f, -4f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja3", new Vector3(6f, 0.6f, 10f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja4", new Vector3(4f, 0.6f, -13f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("MuroBajoNorte", new Vector3(0f, 0.55f, 13f), new Vector3(7f, 1.1f, 0.6f), concreteColor, mapRoot);

        // Obstaculos extra: barriles, sacos y barreras de concreto.
        CreateBarrel(new Vector3(-9f, 0f, 12f));
        CreateBarrel(new Vector3(-8.2f, 0f, 12.6f));
        CreateBarrel(new Vector3(10f, 0f, -13f));
        CreateBarrel(new Vector3(11f, 0f, 6f));
        CreateBarrel(new Vector3(-11f, 0f, -8f));
        CreateBox("SacosArena1", new Vector3(-4f, 0.45f, 15f), new Vector3(3.4f, 0.9f, 1f),
            new Color(0.55f, 0.47f, 0.32f), mapRoot);
        CreateBox("SacosArena2", new Vector3(7f, 0.45f, 14f), new Vector3(1f, 0.9f, 3.4f),
            new Color(0.55f, 0.47f, 0.32f), mapRoot);
        CreateBox("BarreraConcreto1", new Vector3(-7f, 0.55f, -16f), new Vector3(3.6f, 1.1f, 0.7f),
            concreteColor, mapRoot);
        CreateBox("BarreraConcreto2", new Vector3(12f, 0.55f, 11f), new Vector3(0.7f, 1.1f, 3.6f),
            concreteColor, mapRoot);
        CreateBox("Caja5", new Vector3(9f, 0.6f, 19f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja6", new Vector3(-10f, 0.6f, -19f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);

        // Farolas naranjas de calle y luz verde de la maquina.
        CreateLamp(new Vector3(-8f, 4f, 30f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(8f, 4f, 30f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(-8f, 4f, -26f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(8f, 4f, -26f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(-8f, 4f, 16f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(8f, 4f, 16f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(-8f, 4f, -10f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);
        CreateLamp(new Vector3(8f, 4f, -10f), new Color(1f, 0.62f, 0.25f), 1.15f, 15f);

        // Carros encendidos y helicoptero caido al centro, estilo propio.
        CreateBurningCar(new Vector3(-5f, 0f, 7f), 25f, new Color(0.6f, 0.35f, 0.2f));
        CreateBurningCar(new Vector3(6f, 0f, -7f), -40f, new Color(0.25f, 0.3f, 0.45f));
        CreateBurningCar(new Vector3(-4f, 0f, 24f), 80f, new Color(0.45f, 0.45f, 0.48f));
        CreateBurningCar(new Vector3(5f, 0f, -24f), -15f, new Color(0.5f, 0.28f, 0.22f));
        CreateBarrel(new Vector3(-9f, 0f, -24f));
        CreateBarrel(new Vector3(10f, 0f, 24f));
        CreateBarrel(new Vector3(0f, 0f, 34f));
        CreateHelicopter(new Vector3(0f, 0f, 2f), 35f);
        CreateRain();
    }

    // Barril de metal como obstaculo.
    private void CreateBarrel(Vector3 position)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "TamborExplosivo";
        barrel.transform.SetParent(mapRoot);
        barrel.transform.position = position + new Vector3(0f, 0.55f, 0f);
        barrel.transform.localScale = new Vector3(0.75f, 0.55f, 0.75f);
        // Tambor rojo de metal con textura real compartida y explosion al dispararle.
        const string barrelKey = "TamborExplosivo";
        if (!materialCache.TryGetValue(barrelKey, out Material barrelMaterial))
        {
            barrelMaterial = new Material(Shader.Find("Standard"));
            if (!textureCache.TryGetValue("Texturas/tambor", out Texture2D barrelTexture))
            {
                barrelTexture = Resources.Load<Texture2D>("Texturas/tambor");
                textureCache["Texturas/tambor"] = barrelTexture;
            }
            if (barrelTexture != null) barrelMaterial.mainTexture = barrelTexture;
            else barrelMaterial.color = new Color(0.72f, 0.1f, 0.08f);
            barrelMaterial.SetFloat("_Glossiness", 0.25f);
            materialCache[barrelKey] = barrelMaterial;
        }
        barrel.GetComponent<Renderer>().sharedMaterial = barrelMaterial;
        barrel.AddComponent<ExplosiveBarrel>();
    }

    // Carro quemado: carroceria, cabina, ruedas, fuego y luz parpadeante.
    private void CreateBurningCar(Vector3 position, float rotationY, Color color)
    {
        GameObject car = new GameObject("CarroEncendido");
        car.transform.SetParent(mapRoot);
        car.transform.position = position;
        car.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
        Transform root = car.transform;

        CreateBox("Carroceria", new Vector3(0f, 0.65f, 0f), new Vector3(4.2f, 0.8f, 1.9f), color, root);
        CreateBox("CabinaCarro", new Vector3(-0.2f, 1.35f, 0f), new Vector3(2.1f, 0.7f, 1.7f),
            new Color(0.08f, 0.1f, 0.14f), root);
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -1.4f : 1.4f;
            float z = i % 2 == 0 ? -0.95f : 0.95f;
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Rueda";
            wheel.transform.SetParent(root);
            wheel.transform.localPosition = new Vector3(x, 0.4f, z);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wheel.transform.localScale = new Vector3(0.8f, 0.25f, 0.8f);
            wheel.GetComponent<Renderer>().material.color = new Color(0.05f, 0.05f, 0.05f);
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

    // Casa repetida: cuerpo, techo inclinado, puerta y ventanas.
    // rotationY gira la casa para que la puerta mire a la plaza.
    private void CreateHouse(Vector3 position, float rotationY, Color wallColor)
    {
        GameObject house = new GameObject("Casa");
        house.transform.SetParent(mapRoot);
        house.transform.position = position;
        house.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
        Transform root = house.transform;

        CreateBox("ParedCasa", new Vector3(0f, 3f, 0f), new Vector3(8f, 6f, 6f), wallColor, root);

        // Techo plano con borde, como las casas de la referencia.
        CreateBox("TechoCasa", new Vector3(0f, 6.15f, 0f),
            new Vector3(8.5f, 0.3f, 6.5f), new Color(0.42f, 0.36f, 0.3f), root);
        CreateBox("BordeTechoFrente", new Vector3(0f, 6.45f, 3.15f),
            new Vector3(8.5f, 0.35f, 0.25f), wallColor, root);
        CreateBox("BordeTechoAtras", new Vector3(0f, 6.45f, -3.15f),
            new Vector3(8.5f, 0.35f, 0.25f), wallColor, root);
        CreateBox("BordeTechoIzquierda", new Vector3(-4.15f, 6.45f, 0f),
            new Vector3(0.25f, 0.35f, 6.5f), wallColor, root);
        CreateBox("BordeTechoDerecha", new Vector3(4.15f, 6.45f, 0f),
            new Vector3(0.25f, 0.35f, 6.5f), wallColor, root);

        CreateBox("PuertaCasa", new Vector3(0f, 1.1f, 3.05f),
            new Vector3(1.1f, 2.2f, 0.12f), new Color(0.25f, 0.15f, 0.08f), root);
        CreateBox("VentanaCasa1", new Vector3(-2.4f, 2.4f, 3.05f),
            new Vector3(1.2f, 1.1f, 0.12f), new Color(0.1f, 0.16f, 0.22f), root);
        CreateBox("VentanaCasa2", new Vector3(2.4f, 2.4f, 3.05f),
            new Vector3(1.2f, 1.1f, 0.12f), new Color(0.1f, 0.16f, 0.22f), root);
        CreateBox("VentanaCasa3", new Vector3(-2.4f, 4.8f, 3.05f),
            new Vector3(1.2f, 1.1f, 0.12f), new Color(0.85f, 0.65f, 0.3f), root);
        CreateBox("VentanaCasa4", new Vector3(0f, 4.8f, 3.05f),
            new Vector3(1.2f, 1.1f, 0.12f), new Color(0.1f, 0.16f, 0.22f), root);
        CreateBox("VentanaCasa5", new Vector3(2.4f, 4.8f, 3.05f),
            new Vector3(1.2f, 1.1f, 0.12f), new Color(0.85f, 0.65f, 0.3f), root);
        // Detalles apocalipticos: zocalo, franja entre pisos y cornisa.
        CreateBox("ZocaloCasa", new Vector3(0f, 0.35f, 0f),
            new Vector3(8.15f, 0.7f, 6.15f), new Color(0.3f, 0.28f, 0.26f), root);
        CreateBox("FranjaCasa", new Vector3(0f, 3.05f, 0f),
            new Vector3(8.12f, 0.22f, 6.12f), new Color(0.45f, 0.4f, 0.34f), root);
        CreateBox("CornisaCasa", new Vector3(0f, 5.85f, 0f),
            new Vector3(8.3f, 0.28f, 6.3f), new Color(0.5f, 0.44f, 0.36f), root);

        // Porche: losa, dos postes y escalon frente a la puerta.
        CreateBox("PorcheCasa", new Vector3(0f, 2.55f, 3.7f),
            new Vector3(2.6f, 0.16f, 1.5f), new Color(0.4f, 0.34f, 0.28f), root);
        CreateBox("PostePorche1", new Vector3(-1.15f, 1.25f, 4.3f),
            new Vector3(0.16f, 2.5f, 0.16f), new Color(0.32f, 0.26f, 0.2f), root);
        CreateBox("PostePorche2", new Vector3(1.15f, 1.25f, 4.3f),
            new Vector3(0.16f, 2.5f, 0.16f), new Color(0.32f, 0.26f, 0.2f), root);
        CreateBox("EscalonCasa", new Vector3(0f, 0.12f, 3.55f),
            new Vector3(1.7f, 0.24f, 1.1f), new Color(0.42f, 0.4f, 0.38f), root);

        // Ventanas laterales tapadas, como las del frente.
        CreateBox("VentanaLateral1", new Vector3(-4.05f, 2.4f, 0f),
            new Vector3(0.12f, 1.1f, 1.2f), new Color(0.1f, 0.16f, 0.22f), root);
        CreateBox("VentanaLateral2", new Vector3(4.05f, 4.8f, 0f),
            new Vector3(0.12f, 1.1f, 1.2f), new Color(0.1f, 0.16f, 0.22f), root);
        CreateBox("VentanaTrasera", new Vector3(-1.8f, 4.8f, -3.05f),
            new Vector3(1.2f, 1.1f, 0.12f), new Color(0.1f, 0.16f, 0.22f), root);

        // Clima viejo, tubo de bajada, chimenea y tanque en el techo.
        CreateBox("ClimaCasa", new Vector3(3.1f, 3.6f, 3.25f),
            new Vector3(0.95f, 0.65f, 0.45f), new Color(0.62f, 0.62f, 0.6f), root);
        CreateBox("TuboCasa", new Vector3(-3.85f, 3f, 3.12f),
            new Vector3(0.16f, 6f, 0.16f), new Color(0.38f, 0.36f, 0.34f), root);
        CreateBox("ChimeneaCasa", new Vector3(-2.8f, 6.9f, -1.6f),
            new Vector3(0.8f, 1.3f, 0.8f), new Color(0.5f, 0.32f, 0.26f), root);
        CreateBox("TanqueCasa", new Vector3(2.7f, 6.85f, -1.5f),
            new Vector3(1.3f, 1.1f, 1.3f), new Color(0.16f, 0.16f, 0.18f), root);

        // Escombros frente a la casa.
        CreateBox("EscombroCasa1", new Vector3(-2.9f, 0.22f, 3.9f),
            new Vector3(1.1f, 0.45f, 0.8f), new Color(0.44f, 0.42f, 0.4f), root);
        CreateBox("EscombroCasa2", new Vector3(3.2f, 0.16f, 4.1f),
            new Vector3(0.8f, 0.32f, 0.65f), new Color(0.4f, 0.38f, 0.36f), root);
    }

    // Edificio grande de esquina: cuerpo alto y ventanas en rejilla.
    private void CreateBuilding(Vector3 position, float height, Color wallColor)
    {
        GameObject building = new GameObject("Edificio");
        building.transform.SetParent(mapRoot);
        building.transform.position = position;
        Transform root = building.transform;

        CreateBox("ParedEdificio", new Vector3(0f, height * 0.5f, 0f),
            new Vector3(12f, height, 12f), wallColor, root);
        CreateBox("TechoEdificio", new Vector3(0f, height + 0.2f, 0f),
            new Vector3(12.6f, 0.4f, 12.6f), new Color(0.36f, 0.34f, 0.32f), root);
        CreateBox("PuertaEdificio", new Vector3(0f, 1.4f, position.z > 0f ? -6.05f : 6.05f),
            new Vector3(1.8f, 2.8f, 0.12f), new Color(0.22f, 0.16f, 0.1f), root);

        // Ventanas al frente que mira a la avenida, algunas encendidas.
        float frente = position.z > 0f ? -6.05f : 6.05f;
        int pisos = Mathf.FloorToInt(height / 3f);
        for (int piso = 0; piso < pisos; piso++)
        {
            for (int col = 0; col < 4; col++)
            {
                bool encendida = (piso * 4 + col) % 5 == 0;
                CreateBox("VentanaEdificio",
                    new Vector3(-4.5f + col * 3f, 2.2f + piso * 3f, frente),
                    new Vector3(1.4f, 1.6f, 0.12f),
                    encendida ? new Color(0.9f, 0.68f, 0.3f) : new Color(0.1f, 0.15f, 0.21f),
                    root);
            }
        }
    }

    // Mueve la tienda al punto mas lejos del jugador entre cuatro esquinas.
    public void MoveShopFarFrom(Vector3 playerPosition)
    {
        Vector3[] spots =
        {
            new Vector3(30f, 0f, 21f), new Vector3(-30f, 0f, 21f),
            new Vector3(30f, 0f, -21f), new Vector3(-30f, 0f, -21f)
        };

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
        zoneObject.transform.position = new Vector3(30f, 0f, 21f);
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
        vendingMachinePosition = new Vector3(30f, 0f, 21f);

        GameObject machine = new GameObject("MaquinaExpendedora");
        machine.transform.SetParent(mapRoot);
        machine.transform.position = vendingMachinePosition;
        vendingMachine = machine.transform;
        machine.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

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

        // Estatico para batching, salvo carros, maquina y tablas de barricada dinamicas.
        if (parent != null && parent.name != "CarroEncendido" &&
            parent.name != "MaquinaExpendedora" && parent.name != "ZonaCompra" &&
            !objectName.StartsWith("Tabla"))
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

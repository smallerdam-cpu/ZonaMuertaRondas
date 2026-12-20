using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Construye el mapa prototipo al iniciar la escena Juego.
// Crea suelo, paredes, coberturas, barricadas, zona de compra y spawns.
// Despues construye el NavMesh para que los zombies puedan navegar.
public class MapBootstrap : MonoBehaviour
{
    // Acceso global al mapa para rondas, tienda y zombies.
    public static MapBootstrap Instance { get; private set; }

    private readonly List<SpawnPoint> spawnPoints = new List<SpawnPoint>(); // Puntos de aparicion.
    private readonly List<Barricade> barricades = new List<Barricade>(); // Barricadas del mapa.
    private BuyZone buyZone; // Zona de compra.
    private Vector3 vendingMachinePosition; // Posicion de la maquina expendedora.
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

    // Crea el suelo principal de 56 por 56 metros, con area exterior para spawns.
    private void CreateFloor()
    {
        CreateBox(
            "Suelo",
            new Vector3(0f, -0.5f, 0f),
            new Vector3(56f, 1f, 56f),
            new Color(0.16f, 0.17f, 0.18f),
            mapRoot);
    }

    // Crea paredes perimetrales con huecos para las barricadas.
    private void CreatePerimeterWalls()
    {
        Color wallColor = new Color(0.38f, 0.4f, 0.43f);

        // Norte y sur: hueco central de 4 metros para barricada.
        CreateBox("ParedNorteIzquierda", new Vector3(-11f, 2f, 20f), new Vector3(18f, 4f, 1f), wallColor, mapRoot);
        CreateBox("ParedNorteDerecha", new Vector3(11f, 2f, 20f), new Vector3(18f, 4f, 1f), wallColor, mapRoot);
        CreateBox("ParedSurIzquierda", new Vector3(-11f, 2f, -20f), new Vector3(18f, 4f, 1f), wallColor, mapRoot);
        CreateBox("ParedSurDerecha", new Vector3(11f, 2f, -20f), new Vector3(18f, 4f, 1f), wallColor, mapRoot);

        // Este: hueco central de 4 metros.
        CreateBox("ParedEsteSur", new Vector3(20f, 2f, -11f), new Vector3(1f, 4f, 18f), wallColor, mapRoot);
        CreateBox("ParedEsteNorte", new Vector3(20f, 2f, 11f), new Vector3(1f, 4f, 18f), wallColor, mapRoot);

        // Oeste: hueco entre z 8 y z 12 para variar rutas.
        CreateBox("ParedOesteSur", new Vector3(-20f, 2f, -6f), new Vector3(1f, 4f, 28f), wallColor, mapRoot);
        CreateBox("ParedOesteNorte", new Vector3(-20f, 2f, 16f), new Vector3(1f, 4f, 8f), wallColor, mapRoot);
    }

    // Crea cajas y contenedores como cobertura dentro del mapa.
    private void CreateCover()
    {
        Color crateColor = new Color(0.45f, 0.3f, 0.16f);
        Color blueContainer = new Color(0.12f, 0.32f, 0.55f);
        Color redContainer = new Color(0.55f, 0.16f, 0.14f);
        Color concreteColor = new Color(0.5f, 0.52f, 0.54f);

        CreateBox("ContenedorAzul", new Vector3(-10f, 1.3f, 8f), new Vector3(6f, 2.6f, 2.4f), blueContainer, mapRoot);
        CreateBox("ContenedorRojo", new Vector3(10f, 1.3f, -8f), new Vector3(6f, 2.6f, 2.4f), redContainer, mapRoot);
        CreateBox("BloqueCentral", new Vector3(0f, 1f, 2f), new Vector3(5f, 2f, 2f), concreteColor, mapRoot);

        CreateBox("Caja1", new Vector3(-6f, 0.6f, -4f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja2", new Vector3(-6f, 1.8f, -4f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja3", new Vector3(6f, 0.6f, 10f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja4", new Vector3(13f, 0.6f, 4f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja5", new Vector3(-13f, 0.6f, -11f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);
        CreateBox("Caja6", new Vector3(4f, 0.6f, -13f), new Vector3(1.2f, 1.2f, 1.2f), crateColor, mapRoot);

        CreateBox("MuroBajoNorte", new Vector3(0f, 0.55f, 13f), new Vector3(7f, 1.1f, 0.6f), concreteColor, mapRoot);
        CreateBox("MuroBajoSur", new Vector3(-8f, 0.55f, -14f), new Vector3(0.6f, 1.1f, 7f), concreteColor, mapRoot);
        CreateBox("MuroBajoEste", new Vector3(14f, 0.55f, -3f), new Vector3(0.6f, 1.1f, 7f), concreteColor, mapRoot);
    }

    // Crea las cuatro barricadas en los huecos de las paredes.
    private void CreateBarricades()
    {
        CreateBarricade("BarricadaNorte", new Vector3(0f, 0f, 20f), 0f);
        CreateBarricade("BarricadaSur", new Vector3(0f, 0f, -20f), 0f);
        CreateBarricade("BarricadaEste", new Vector3(20f, 0f, 0f), 90f);
        CreateBarricade("BarricadaOeste", new Vector3(-20f, 0f, 10f), 90f);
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
        zoneObject.transform.position = new Vector3(0f, 0f, -16f);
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
        vendingMachinePosition = new Vector3(5f, 0f, -18f);

        GameObject machine = new GameObject("MaquinaExpendedora");
        machine.transform.SetParent(mapRoot);
        machine.transform.position = vendingMachinePosition;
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
            new Vector3(0f, 0f, 23f),
            new Vector3(0f, 0f, -23f),
            new Vector3(23f, 0f, 0f),
            new Vector3(-23f, 0f, 10f),
            new Vector3(-17f, 0f, 23f),
            new Vector3(17f, 0f, 23f),
            new Vector3(-17f, 0f, -23f),
            new Vector3(17f, 0f, -23f)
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

        Renderer boxRenderer = box.GetComponent<Renderer>();
        if (boxRenderer != null)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.color = color;
            boxRenderer.sharedMaterial = material;
        }

        return box;
    }
}

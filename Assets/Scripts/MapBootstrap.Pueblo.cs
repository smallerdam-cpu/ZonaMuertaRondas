using UnityEngine;

// Parte de MapBootstrap: mapa Pueblo.
public partial class MapBootstrap
{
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

    // Casa repetida: cuerpo, techo inclinado, puerta y ventanas.
    // rotationY gira la casa para que la puerta mire a la plaza.
    private void CreateHouse(Vector3 position, float rotationY, Color wallColor)
    {
        // Casa SketchUp configurada si esta asignada; si no, la de cajas.
        if (housePrefabs != null && housePrefabs.Length > 0)
        {
            GameObject prefab = housePrefabs[houseIndex % housePrefabs.Length];
            houseIndex++;
            if (prefab != null)
            {
                GameObject model = Instantiate(prefab, position, Quaternion.Euler(0f, rotationY, 0f), mapRoot);
                model.name = prefab.name;
                return;
            }
        }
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

}

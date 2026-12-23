using UnityEngine;

// Parte de MapBootstrap: mapa Patio de Contenedores.
public partial class MapBootstrap
{
    // Mapa 2: patio de contenedores corto y cerrado, inspirado en patios
    // de carga clasicos, con distribucion propia.
    private void CreateContainerYard()
    {
        Color[] colors = {
            new Color(0.25f, 0.32f, 0.4f), new Color(0.45f, 0.25f, 0.18f),
            new Color(0.3f, 0.38f, 0.3f), new Color(0.5f, 0.42f, 0.2f) };
        // Patio chico 40x40: bloques centrales y muros de contenedores.
        float[,] spots = {
            {-7f, 7f, 90f}, {-4.2f, 7f, 90f}, {4.2f, 7f, 90f}, {7f, 7f, 90f},
            {-7f, -7f, 90f}, {-4.2f, -7f, 90f}, {4.2f, -7f, 90f}, {7f, -7f, 90f},
            {0f, 15f, 90f}, {1f, 18.5f, 78f}, {0f, -15f, 90f}, {-1f, -18.5f, 102f},
            {-17f, 0f, 0f}, {17f, 0f, 0f} };
        // Perimetro cerrado de contenedores apilados.
        for (float t = -18.2f; t <= 18.2f; t += 6.05f)
        {
            spots = AppendSpot(spots, t, 20f, 90f);
            spots = AppendSpot(spots, t, -20f, 90f);
            spots = AppendSpot(spots, 20f, t, 0f);
            spots = AppendSpot(spots, -20f, t, 0f);
        }
        // Esquinas selladas.
        spots = AppendSpot(spots, 20f, 20f, 45f);
        spots = AppendSpot(spots, -20f, 20f, -45f);
        spots = AppendSpot(spots, 20f, -20f, -45f);
        spots = AppendSpot(spots, -20f, -20f, 45f);
        for (int i = 0; i < spots.GetLength(0); i++)
        {
            if (containerPrefab != null)
            {
                GameObject cont = Instantiate(containerPrefab, mapRoot);
                cont.transform.position = new Vector3(spots[i, 0], 0f, spots[i, 1]);
                cont.transform.rotation = Quaternion.Euler(0f, spots[i, 2], 0f);
                BoxCollider box = cont.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.3f, 0f);
                box.size = new Vector3(2.6f, 2.6f, 6f);
            }
            else
            {
                GameObject cont = CreateBox("Contenedor", new Vector3(spots[i, 0], 1.3f, spots[i, 1]),
                    new Vector3(2.6f, 2.6f, 6f), colors[i % colors.Length], mapRoot);
                cont.transform.rotation = Quaternion.Euler(0f, spots[i, 2], 0f);
                string[] names = { "azul", "rojo", "verde", "cafe" };
                Texture2D tex = Resources.Load<Texture2D>(
                    "Texturas/contenedor-" + names[i % names.Length]);
                if (tex != null)
                {
                    Material m = cont.GetComponent<Renderer>().material;
                    m.mainTexture = tex; m.color = Color.white;
                    m.mainTextureScale = Vector2.one;
                }
            }
        }
        // Segunda planta en algunos contenedores, como patio de carga real.
        for (int i = 0; i < spots.GetLength(0); i += 3)
        {
            GameObject top = CreateBox("ContenedorArriba",
                new Vector3(spots[i, 0], 3.96f, spots[i, 1]),
                new Vector3(2.6f, 2.6f, 6f), colors[(i + 1) % colors.Length], mapRoot);
            top.transform.rotation = Quaternion.Euler(0f, spots[i, 2], 0f);
            string[] names = { "azul", "rojo", "verde", "cafe" };
            Texture2D tex = Resources.Load<Texture2D>(
                "Texturas/contenedor-" + names[(i + 1) % names.Length]);
            if (tex != null)
            {
                Material m = top.GetComponent<Renderer>().material;
                m.mainTexture = tex; m.color = Color.white;
                m.mainTextureScale = Vector2.one;
            }
        }
        
        CreateBurningCar(new Vector3(-14f, 0f, -14f), 35f, colors[0]);
        CreateBurningCar(new Vector3(14f, 0f, 14f), -120f, colors[1]);
        CreateBarrel(new Vector3(-12f, 0f, 14f));
        CreateBarrel(new Vector3(12f, 0f, -14f));
        CreateBarrel(new Vector3(0f, 0f, 0f));
        CreateLamp(new Vector3(-20f, 5f, 20f), new Color(1f, 0.6f, 0.3f), 1.2f, 18f);
        CreateLamp(new Vector3(20f, 5f, -20f), new Color(1f, 0.6f, 0.3f), 1.2f, 18f);
    }


    // Muros de vegetacion con imagen, estilo juegos clasicos: planos con
    // textura de arbustos rodeando el patio, baratos de renderizar.
    private void CreateVegetationWalls()
    {
        Texture2D tex = Resources.Load<Texture2D>("Texturas/vegetacion");
        if (tex == null) return;
        Material mat = new Material(Shader.Find("Unlit/Transparent Cutout"));
        mat.mainTexture = tex;
        mat.mainTextureScale = new Vector2(8f, 1f);
        // Dos tramos por lado, dejando libre el hueco de cada barricada.
        Vector3[] pos = {
            new Vector3(-20f, 3f, 37.4f), new Vector3(20f, 3f, 37.4f),
            new Vector3(-20f, 3f, -37.4f), new Vector3(20f, 3f, -37.4f),
            new Vector3(37.4f, 3f, -20f), new Vector3(37.4f, 3f, 20f),
            new Vector3(-37.4f, 3f, -12f), new Vector3(-37.4f, 3f, 28f) };
        float[] rots = { 180f, 180f, 0f, 0f, -90f, -90f, 90f, 90f };
        for (int i = 0; i < pos.Length; i++)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wall.name = "Vegetacion";
            wall.transform.SetParent(mapRoot);
            wall.transform.position = pos[i];
            wall.transform.rotation = Quaternion.Euler(0f, rots[i], 0f);
            wall.transform.localScale = new Vector3(36f, 6f, 1f);
            wall.GetComponent<Renderer>().material = mat;
            Destroy(wall.GetComponent<Collider>());
        }
    }

    // Agrega un contenedor a la lista de posiciones.
    private float[,] AppendSpot(float[,] spots, float x, float z, float rot)
    {
        float[,] next = new float[spots.GetLength(0) + 1, 3];
        for (int i = 0; i < spots.GetLength(0); i++)
            for (int j = 0; j < 3; j++) next[i, j] = spots[i, j];
        next[spots.GetLength(0), 0] = x;
        next[spots.GetLength(0), 1] = z;
        next[spots.GetLength(0), 2] = rot;
        return next;
    }
}

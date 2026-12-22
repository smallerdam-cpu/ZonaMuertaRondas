using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Particulas reutilizables: sangre, radioactivo, explosion y disparo.
// No va en ningun GameObject, se crea solo la primera vez que se usa.
public class EffectsManager : MonoBehaviour
{
    private static EffectsManager instance; // Unica instancia.
    private readonly List<ParticleSystem> pool = new List<ParticleSystem>(); // Sistemas libres.
    private int poolIndex; // Siguiente sistema a reutilizar.
    private Material sharedSoftMaterial; // Material compartido para humo/fuego/chispas.
    private Material sharedBloodMaterial; // Material compartido para sangre.

    // Devuelve la instancia, creandola si no existe.
    public static EffectsManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject holder = new GameObject("EffectsManager");
                instance = holder.AddComponent<EffectsManager>();
                DontDestroyOnLoad(holder);
            }

            return instance;
        }
    }

    // Prepara 12 sistemas de particulas reutilizables.
    private void Awake()
    {
        sharedSoftMaterial = CreateParticleMaterial("Efectos/humo");
        sharedBloodMaterial = CreateParticleMaterial("Efectos/sangre");

        for (int i = 0; i < 12; i++)
        {
            GameObject effectObject = new GameObject("Particulas" + (i + 1));
            effectObject.transform.SetParent(transform);
            ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
            Configure(particles);
            pool.Add(particles);
        }
    }

    // Configura un sistema: rafaga corta, gravedad y material simple.
    private void Configure(ParticleSystem particles)
    {
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.gravityModifier = 1.2f;
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sharedSoftMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    // Lanza una rafaga de color en una posicion.
    public void Burst(Vector3 position, Color color, int count, float speed)
    {
        if (pool.Count == 0)
        {
            return;
        }

        ParticleSystem particles = NextSystem();
        particles.transform.position = position;
        SetSoftTexture(particles);

        ParticleSystem.MainModule main = particles.main;
        main.startColor = color;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        main.gravityModifier = 1.2f;
        particles.Emit(count);
    }

    // Sangre al herir o matar un zombie normal.
    public void Blood(Vector3 position, int count)
    {
        if (pool.Count == 0)
        {
            return;
        }

        // Gotas oscuras con textura de salpicadura irregular.
        ParticleSystem particles = NextSystem();
        particles.transform.position = position;
        SetBloodTexture(particles);
        ParticleSystem.MainModule main = particles.main;
        main.startColor = new Color(0.42f, 0.01f, 0.01f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
        main.gravityModifier = 1.6f;
        particles.Emit(count);
    }

    // Asigna el material compartido de sangre sin crear materiales nuevos.
    private void SetBloodTexture(ParticleSystem particles)
    {
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sharedBloodMaterial != null ? sharedBloodMaterial : sharedSoftMaterial;
    }

    // Liquido radioactivo verde del Escupidor y el Explosivo.
    public void Radioactive(Vector3 position, int count)
    {
        Burst(position, new Color(0.25f, 1f, 0.15f), count, 3f);
    }

    // Explosion naranja con muchas particulas rapidas.
    public void Explosion(Vector3 position)
    {
        Burst(position, new Color(1f, 0.45f, 0.08f), 70, 7f);
        Burst(position, new Color(0.2f, 0.2f, 0.2f), 30, 3f);
    }

    // Chispas del canon al disparar.
    public void Muzzle(Vector3 position, Vector3 direction)
    {
        Burst(position + direction * 0.1f, new Color(1f, 0.75f, 0.2f), 8, 2.5f);
    }

    // Explosion grande real: bola de fuego suave, chispas, humo y destello de luz.
    public void BigExplosion(Vector3 position, float scale)
    {
        if (pool.Count == 0)
        {
            return;
        }

        // Bola de fuego: particulas grandes con textura suave.
        ParticleSystem fireball = NextSystem();
        fireball.transform.position = position;
        ParticleSystem.MainModule main = fireball.main;
        main.startColor = new Color(1f, 0.5f, 0.12f, 0.95f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f * scale, 5f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.7f * scale, 1.3f * scale);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.gravityModifier = -0.6f; // El fuego sube.
        SetSoftTexture(fireball);
        fireball.Emit(Mathf.RoundToInt(46 * scale));

        // Chispas rapidas.
        Burst(position, new Color(1f, 0.8f, 0.3f), Mathf.RoundToInt(60 * scale), 11f * scale);
        // Humo oscuro que sube despues.
        ParticleSystem smoke = NextSystem();
        smoke.transform.position = position + Vector3.up * 0.5f;
        ParticleSystem.MainModule smokeMain = smoke.main;
        smokeMain.startColor = new Color(0.16f, 0.16f, 0.18f, 0.8f);
        smokeMain.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f * scale);
        smokeMain.startSize = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.5f * scale);
        smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        smokeMain.gravityModifier = -0.8f;
        SetSoftTexture(smoke);
        smoke.Emit(Mathf.RoundToInt(30 * scale));

        StartCoroutine(FlashRoutine(position, scale));
    }

    // Siguiente sistema del pool.
    private ParticleSystem NextSystem()
    {
        ParticleSystem particles = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Count;
        return particles;
    }

    // Restaura siempre el material compartido suave (evita que quede pegada la textura de sangre).
    private void SetSoftTexture(ParticleSystem particles)
    {
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sharedSoftMaterial;
    }

    // Material de particulas transparente de verdad (sin cuadrados opacos).
    public static Material CreateParticleMaterial(string texturePath = "Efectos/humo")
    {
        Material material = new Material(Shader.Find("Particles/Standard Unlit"));
        material.SetFloat("_Mode", 2f); // Transparent.
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_ALPHABLEND_ON");
        material.renderQueue = 3000;
        Texture2D texture = Resources.Load<Texture2D>(texturePath);
        if (texture == null && texturePath != "Efectos/humo")
        {
            texture = Resources.Load<Texture2D>("Efectos/humo");
        }
        if (texture != null) material.mainTexture = texture;
        return material;
    }

    // Destello de luz breve de la explosion.
    private IEnumerator FlashRoutine(Vector3 position, float scale)
    {
        GameObject holder = new GameObject("DestelloExplosion");
        holder.transform.position = position + Vector3.up * 0.5f;
        Light flash = holder.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.55f, 0.18f);
        flash.intensity = 6f * scale;
        flash.range = 16f * scale;
        flash.shadows = LightShadows.None;
        float elapsed = 0f;
        while (elapsed < 0.28f)
        {
            // Si cambio la escena, la luz ya no existe: salir sin error.
            if (flash == null || holder == null) yield break;
            elapsed += Time.deltaTime;
            flash.intensity = 6f * scale * Mathf.Clamp01(1f - elapsed / 0.28f);
            yield return null;
        }
        if (holder != null) Destroy(holder);
    }
}

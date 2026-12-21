using System.Collections.Generic;
using UnityEngine;

// Particulas reutilizables: sangre, radioactivo, explosion y disparo.
// No va en ningun GameObject, se crea solo la primera vez que se usa.
public class EffectsManager : MonoBehaviour
{
    private static EffectsManager instance; // Unica instancia.
    private readonly List<ParticleSystem> pool = new List<ParticleSystem>(); // Sistemas libres.
    private int poolIndex; // Siguiente sistema a reutilizar.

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
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
    }

    // Lanza una rafaga de color en una posicion.
    public void Burst(Vector3 position, Color color, int count, float speed)
    {
        if (pool.Count == 0)
        {
            return;
        }

        ParticleSystem particles = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Count;
        particles.transform.position = position;

        ParticleSystem.MainModule main = particles.main;
        main.startColor = color;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        particles.Emit(count);
    }

    // Sangre al herir o matar un zombie normal.
    public void Blood(Vector3 position, int count)
    {
        Burst(position, new Color(0.55f, 0.02f, 0.02f), count, 3.5f);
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
}

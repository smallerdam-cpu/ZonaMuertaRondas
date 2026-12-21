using UnityEngine;

// Carro con humo: si le disparan mucho explota y queda en fuego.
// Va agregado por codigo en MapBootstrap, no se pone a mano.
public class CarExplosive : MonoBehaviour, IDamageable
{
    private float health = 350f; // Aguanta disparos un buen rato.
    private bool exploded; // Solo explota una vez.
    private ParticleSystem smoke; // Humo gris antes de explotar.
    private ParticleSystem fire; // Fuego permanente despues.
    private Light fireLight; // Luz del fuego.
    private GameObject vefectsFire; // Fuego real de Vefects, apagado hasta explotar.

    // Recibe el prefab de fuego de Vefects desde MapBootstrap.
    public void SetFirePrefab(GameObject prefab)
    {
        if (prefab == null) return;
        vefectsFire = Instantiate(prefab, transform);
        vefectsFire.transform.localPosition = new Vector3(1.2f, 1.1f, 0f);
        vefectsFire.SetActive(false);
    }

    // Crea humo, fuego apagado y luz apagada sobre el cofre.
    private void Awake()
    {
        smoke = CreateParticles("HumoCarro", new Color(0.35f, 0.35f, 0.38f, 0.55f), 0.8f, 1.6f, 26f);
        fire = CreateParticles("FuegoCarro", new Color(1f, 0.45f, 0.1f, 0.9f), 0.55f, 2.4f, 60f);
        fire.Stop();

        GameObject lightObject = new GameObject("LuzFuego");
        lightObject.transform.SetParent(transform);
        lightObject.transform.localPosition = new Vector3(1.2f, 1.8f, 0f);
        fireLight = lightObject.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.5f, 0.15f);
        fireLight.intensity = 2.2f;
        fireLight.range = 11f;
        fireLight.shadows = LightShadows.None;
        fireLight.enabled = false;
        lightObject.AddComponent<FlickerLight>();
    }

    // Sistema de particulas en bucle con textura suave de humo.
    private ParticleSystem CreateParticles(string nombre, Color color, float size, float speed, float rate)
    {
        GameObject holder = new GameObject(nombre);
        holder.transform.SetParent(transform);
        holder.transform.localPosition = new Vector3(1.2f, 1.2f, 0f);
        ParticleSystem particles = holder.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.startLifetime = 0.9f;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.maxParticles = 160;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = rate;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(1.6f, 0.3f, 1.4f);
        Material material = EffectsManager.CreateParticleMaterial();
        particles.GetComponent<ParticleSystemRenderer>().material = material;
        return particles;
    }

    // Recibe disparos; al llegar a cero explota.
    public void TakeDamage(float damage, Vector3 hitPoint, bool isHeadshot)
    {
        if (exploded) return;
        health -= damage;
        if (health <= 0f) Explode();
    }

    // Explosion grande, dano en area, carro quemado y fuego permanente.
    private void Explode()
    {
        exploded = true;
        Vector3 center = transform.position + Vector3.up;
        EffectsManager.Instance.BigExplosion(center, 1.6f);
        if (AudioManager.Instance != null) AudioManager.Instance.Explosion();
        ExplosionDamage.Apply(center, 7f, 300f);

        smoke.Stop();
        if (vefectsFire != null) vefectsFire.SetActive(true);
        else fire.Play();
        fireLight.enabled = true;

        // Carroceria carbonizada.
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            if (renderer is ParticleSystemRenderer) continue;
            if (vefectsFire != null && renderer.transform.IsChildOf(vefectsFire.transform)) continue;
            renderer.material.color = new Color(0.08f, 0.07f, 0.07f);
        }
    }
}

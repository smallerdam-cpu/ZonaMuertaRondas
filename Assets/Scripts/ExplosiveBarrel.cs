using System.Collections;
using UnityEngine;

// Tambor rojo explosivo: aguanta pocos disparos y estalla en area.
// Va agregado por codigo en MapBootstrap, no se pone a mano.
public class ExplosiveBarrel : MonoBehaviour, IDamageable
{
    private float health = 40f; // Vida del tambor.
    private bool exploded; // Evita doble explosion en cadena.
    private Renderer barrelRenderer; // Para ocultarlo al explotar.
    private Collider barrelCollider; // Para dejar de bloquear al explotar.

    // Guarda renderer y collider propios.
    private void Awake()
    {
        barrelRenderer = GetComponent<Renderer>();
        barrelCollider = GetComponent<Collider>();
    }

    // Recibe disparos y dano de otras explosiones (cadena).
    public void TakeDamage(float damage, Vector3 hitPoint, bool isHeadshot)
    {
        if (exploded) return;
        health -= damage;
        if (health <= 0f) Explode();
    }

    // Estalla: efecto grande, sonido, dano en area y reaparece a los 25 s.
    private void Explode()
    {
        exploded = true;
        Vector3 center = transform.position;
        EffectsManager.Instance.BigExplosion(center, 1f);
        if (AudioManager.Instance != null) AudioManager.Instance.Explosion();
        ExplosionDamage.Apply(center, 5.5f, 220f);

        if (barrelRenderer != null) barrelRenderer.enabled = false;
        if (barrelCollider != null) barrelCollider.enabled = false;
        StartCoroutine(RespawnRoutine());
    }

    // El tambor vuelve a aparecer listo para explotar otra vez.
    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(25f);
        health = 40f;
        exploded = false;
        if (barrelRenderer != null) barrelRenderer.enabled = true;
        if (barrelCollider != null) barrelCollider.enabled = true;
    }
}

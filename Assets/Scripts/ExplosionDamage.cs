using UnityEngine;

// Dano en area compartido por granadas, tambores y carros.
// No va en ningun GameObject.
public static class ExplosionDamage
{
    // Aplica dano con caida por distancia a zombies, tambores, carros y jugador.
    public static void Apply(Vector3 center, float radius, float maxDamage)
    {
        Collider[] hits = Physics.OverlapSphere(center, radius);
        foreach (Collider hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null) continue;

            float distance = Vector3.Distance(center, hit.transform.position);
            float damage = maxDamage * Mathf.Clamp01(1f - distance / radius);
            if (damage > 0f)
            {
                damageable.TakeDamage(damage, hit.transform.position, false);
            }
        }
    }
}

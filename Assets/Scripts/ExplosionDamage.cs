using System.Collections.Generic;
using UnityEngine;

// Dano en area compartido por granadas, tambores y carros.
// No va en ningun GameObject.
public static class ExplosionDamage
{
    private static readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();

    // Aplica dano con caida por distancia a zombies, tambores, carros y jugador.
    // Cada objetivo recibe dano una sola vez aunque tenga varios colliders.
    public static void Apply(Vector3 center, float radius, float maxDamage)
    {
        if (radius <= 0f || maxDamage <= 0f) return;

        KillMedals.LastExplosionTime = Time.time;
        alreadyHit.Clear();
        Collider[] hits = Physics.OverlapSphere(center, radius);
        foreach (Collider hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null || !alreadyHit.Add(damageable)) continue;

            Vector3 hitPoint = hit.ClosestPoint(center);
            float distance = Vector3.Distance(center, hitPoint);
            float damage = maxDamage * Mathf.Clamp01(1f - distance / radius);
            if (damage > 0f)
            {
                damageable.TakeDamage(damage, hitPoint, false);
            }
        }
        alreadyHit.Clear();
    }
}

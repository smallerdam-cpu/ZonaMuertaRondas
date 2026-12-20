using UnityEngine;

// Contrato para todo lo que puede recibir dano de las armas.
// Los zombies lo implementaran en el siguiente paso.
public interface IDamageable
{
    // Recibe dano indicando punto de impacto y si fue en la cabeza.
    void TakeDamage(float amount, Vector3 hitPoint, bool isHeadshot);
}

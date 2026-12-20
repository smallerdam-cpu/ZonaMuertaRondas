using UnityEngine;

// Marca un punto donde pueden aparecer zombies.
// MapBootstrap crea estos puntos fuera de las barricadas.
public class SpawnPoint : MonoBehaviour
{
    [SerializeField] private int spawnId; // Numero para identificar el punto.

    // Identificador del punto de aparicion.
    public int SpawnId
    {
        get { return spawnId; }
    }

    // Asigna el identificador cuando MapBootstrap crea el punto.
    public void Initialize(int id)
    {
        spawnId = id;
    }

    // Dibuja una esfera roja en Scene para ubicar el punto sin jugar.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.6f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2f);
    }
}

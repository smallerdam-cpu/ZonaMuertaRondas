using UnityEngine;

// Zona donde el jugador podra abrir la tienda con la tecla B.
// Solo detecta si el jugador esta dentro; la tienda llega en un paso posterior.
public class BuyZone : MonoBehaviour
{
    // True mientras el jugador permanece dentro de la zona.
    public bool IsPlayerInside { get; private set; }

    // Marca entrada del jugador al trigger.
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            IsPlayerInside = true;
        }
    }

    // Marca salida del jugador del trigger.
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            IsPlayerInside = false;
        }
    }
}

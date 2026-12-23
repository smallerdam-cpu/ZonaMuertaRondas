using UnityEngine;

// Linterna del jugador: tecla T enciende y apaga.
// Va en un GameObject hijo de la Main Camera llamado "Linterna".
public class FlashlightController : MonoBehaviour
{
    private Light spot; // Luz de la linterna.
    private bool on = true; // Empieza encendida, es de noche.

    // Crea la luz con su textura de haz si no existe.
    private void Awake()
    {
        spot = GetComponent<Light>();
        if (spot == null) spot = gameObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.spotAngle = 55f;
        spot.range = 28f;
        spot.intensity = 1.6f;
        spot.color = new Color(1f, 0.95f, 0.85f);
        spot.shadows = LightShadows.None; // Sin sombras: rendimiento.
        spot.enabled = on;
    }

    // T alterna la linterna con clic de interruptor.
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            on = !on;
            spot.enabled = on;
            if (AudioManager.Instance != null) AudioManager.Instance.DryFire();
        }
    }
}

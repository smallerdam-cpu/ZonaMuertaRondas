using UnityEngine;

// Luz de fuego que parpadea, para carros encendidos.
public class FlickerLight : MonoBehaviour
{
    private Light fireLight;
    private float baseIntensity;

    // Guarda la luz y su intensidad base.
    private void Awake()
    {
        fireLight = GetComponent<Light>();
        baseIntensity = fireLight.intensity;
    }

    // Parpadea con ruido para parecer llamas.
    private void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * 9f, 0f);
        fireLight.intensity = baseIntensity * (0.75f + noise * 0.6f);
    }
}

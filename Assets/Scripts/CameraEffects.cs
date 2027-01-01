using UnityEngine;

// Balanceo al caminar y retroceso de camara al disparar.
// Va en la Main Camera del Jugador.
public class CameraEffects : MonoBehaviour
{
    private Vector3 basePosition; // Posicion original de la camara.
    private float bobTime; // Tiempo del balanceo.
    private float recoil; // Retroceso actual en grados.
    private CharacterController controller; // Para saber si se mueve.
    private Transform weaponView; // ArmaVista, balanceo propio.
    private Vector3 weaponBase; // Posicion original del arma.

    private void Awake()
    {
        basePosition = transform.localPosition;
        controller = GetComponentInParent<CharacterController>();
    }

    private void LateUpdate() // Despues del mouse, para sumar encima.
    {
        // Balanceo suave solo si el jugador se mueve en el suelo.
        bool moving = controller != null && controller.isGrounded &&
            controller.velocity.magnitude > 0.5f;
        if (moving) bobTime += Time.deltaTime * 9f;
        float bobY = moving ? Mathf.Sin(bobTime) * 0.035f : 0f;
        float bobX = moving ? Mathf.Cos(bobTime * 0.5f) * 0.025f : 0f;
        PlayerController player = GetComponentInParent<PlayerController>();
        float targetY = player != null && player.IsCrouching ? 1f : 1.7f;
        basePosition.y = Mathf.Lerp(basePosition.y, targetY, Time.deltaTime * 10f);
        transform.localPosition = basePosition + new Vector3(bobX, bobY, 0f);

        // El arma va en su propia camara: balanceo directo en ArmaVista.
        if (weaponView == null)
        {
            Transform found = transform.Find("ArmaVista");
            if (found != null) { weaponView = found; weaponBase = found.localPosition; }
        }
        if (weaponView != null)
            weaponView.localPosition = weaponBase + new Vector3(bobX * 1.6f, bobY * 1.6f, 0f);

        // Retroceso: clic de disparo patea la camara hacia arriba.
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked)
            recoil = Mathf.Min(recoil + 1.1f, 3.5f);
        recoil = Mathf.Lerp(recoil, 0f, Time.deltaTime * 9f);
        Vector3 rot = transform.localEulerAngles;
        transform.localRotation = Quaternion.Euler(rot.x - recoil, rot.y, rot.z);
    }
}

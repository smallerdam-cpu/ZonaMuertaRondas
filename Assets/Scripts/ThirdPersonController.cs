using UnityEngine;

// Alterna primera y tercera persona con V. Clase propia (POO):
// solo mueve la camara y muestra u oculta el modelo del jugador.
[DefaultExecutionOrder(100)]
public class ThirdPersonController : MonoBehaviour
{
    [SerializeField] private GameObject playerModel; // Modelo visible en tercera persona.
    [SerializeField] private Transform cameraTransform; // Main Camera del Jugador.
    [SerializeField] private RuntimeAnimatorController animatorController; // Mismo Animator de los zombies.

    private bool thirdPerson;
    private Animator modelAnimator;
    private CharacterController characterController;
    private GameObject weaponView;

    // Prepara el modelo oculto y la camara en primera persona.
    private void Start()
    {
        characterController = GetComponent<CharacterController>();
        // Aspecto elegido en tienda: Robert Smith o Esqueleto.
        Transform skeleton = transform.Find("Esqueleto");
        if (CharacterCatalog.Selected == 1 && skeleton != null)
        {
            if (playerModel != null) playerModel.SetActive(false);
            playerModel = skeleton.gameObject;
        }
        else if (skeleton != null) skeleton.gameObject.SetActive(false);
        if (playerModel != null)
        {
            modelAnimator = playerModel.GetComponentInChildren<Animator>();
            if (modelAnimator != null && animatorController != null)
                modelAnimator.runtimeAnimatorController = animatorController;
            if (modelAnimator != null) modelAnimator.applyRootMotion = false;
            playerModel.SetActive(false);
        }
        if (cameraTransform != null)
        {
            // Edificios escala 100: sin occlusion culling no desaparecen.
            Camera cam = cameraTransform.GetComponent<Camera>();
            if (cam != null) cam.useOcclusionCulling = false;
            Transform weapon = cameraTransform.Find("ArmaVista");
            if (weapon != null) weaponView = weapon.gameObject;
        }
    }

    // V alterna la vista; la animacion sigue la velocidad real.
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.V) && Time.timeScale > 0f && Cursor.lockState == CursorLockMode.Locked) SetThirdPerson(!thirdPerson);
        if (thirdPerson && modelAnimator != null && characterController != null)
        {
            float speed = new Vector3(characterController.velocity.x, 0f,
                characterController.velocity.z).magnitude;
            modelAnimator.SetFloat("Velocidad", speed);
            modelAnimator.speed = 1f;
        }
    }

    // CameraEffects reescribe la posicion cada frame: imponerla despues.
    private void LateUpdate()
    {
        if (cameraTransform == null) return;
        if (!thirdPerson) return; // Agachado y balanceo mandan en 1ra persona.
        // Tercera persona con colision: si hay casa detras, acerca la camara.
        Vector3 head = transform.position + Vector3.up * 1.85f;
        Vector3 desired = transform.TransformPoint(new Vector3(0.55f, 1.85f, -3.2f));
        Vector3 direction = desired - head;
        float distance = direction.magnitude;
        // Todos los impactos: se ignora el propio jugador y el terreno.
        RaycastHit[] hits = Physics.SphereCastAll(head + direction.normalized * 0.6f, 0.25f,
            direction.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        float closest = distance;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (hits[i].collider is TerrainCollider) continue;
            if (hits[i].distance + 0.6f < closest) closest = hits[i].distance + 0.6f;
        }
        if (closest < distance)
            desired = head + direction.normalized * Mathf.Max(0.4f, closest - 0.15f);
        cameraTransform.position = desired;
    }

    // Coloca la camara detras del hombro o en los ojos.
    private void SetThirdPerson(bool value)
    {
        thirdPerson = value;
        if (playerModel != null) playerModel.SetActive(value);
        if (weaponView != null) weaponView.SetActive(!value);
        if (cameraTransform != null)
            cameraTransform.localPosition = value
                ? new Vector3(0.55f, 1.85f, -3.2f)
                : new Vector3(0f, 1.7f, 0f);
    }
}

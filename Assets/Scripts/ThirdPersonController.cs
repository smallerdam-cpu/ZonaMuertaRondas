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
            Transform weapon = cameraTransform.Find("ArmaVista");
            if (weapon != null) weaponView = weapon.gameObject;
        }
    }

    // V alterna la vista; la animacion sigue la velocidad real.
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.V)) SetThirdPerson(!thirdPerson);
        if (thirdPerson && modelAnimator != null && characterController != null)
        {
            float speed = new Vector3(characterController.velocity.x, 0f,
                characterController.velocity.z).magnitude;
            modelAnimator.SetBool("Corriendo", speed > 3f);
            modelAnimator.speed = speed < 0.2f ? 0.2f : 1f;
        }
    }

    // CameraEffects reescribe la posicion cada frame: imponerla despues.
    private void LateUpdate()
    {
        if (cameraTransform != null)
            cameraTransform.localPosition = thirdPerson
                ? new Vector3(0.55f, 1.85f, -3.2f)
                : new Vector3(0f, 1.7f, 0f);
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

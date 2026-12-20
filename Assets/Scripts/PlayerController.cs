using UnityEngine;

// Controlador FPS del jugador: movimiento, mouse, correr, agacharse y saltar.
// Va en el GameObject "Jugador" junto con un CharacterController.
// La Main Camera debe ser hija de "Jugador" y asignarse en el Inspector.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Camara")]
    [SerializeField] private Transform cameraTransform; // Main Camera hija del jugador.
    [SerializeField] private float mouseSensitivity = 2f; // Sensibilidad del mouse.
    [SerializeField] private float minPitch = -85f; // Limite para mirar hacia abajo.
    [SerializeField] private float maxPitch = 85f; // Limite para mirar hacia arriba.

    [Header("Movimiento")]
    [SerializeField] private float walkSpeed = 5f; // Velocidad caminando.
    [SerializeField] private float runSpeed = 8f; // Velocidad corriendo con Shift.
    [SerializeField] private float crouchSpeed = 2.5f; // Velocidad agachado.
    [SerializeField] private float jumpHeight = 1.2f; // Altura del salto en metros.
    [SerializeField] private float gravity = -20f; // Gravedad aplicada al jugador.

    [Header("Agacharse")]
    [SerializeField] private float normalHeight = 1.8f; // Alto normal de la capsula.
    [SerializeField] private float crouchHeight = 1.1f; // Alto de la capsula agachado.
    [SerializeField] private float normalCameraY = 1.7f; // Altura normal de la camara.
    [SerializeField] private float crouchCameraY = 1f; // Altura de la camara agachado.
    [SerializeField] private float crouchSmooth = 10f; // Suavidad al agacharse y levantarse.

    private CharacterController characterController; // Capsula que mueve al jugador.
    private float pitch; // Rotacion vertical de la camara.
    private float verticalVelocity; // Velocidad vertical para salto y gravedad.
    private bool isCrouching; // True mientras el jugador esta agachado.
    private float speedMultiplier = 1f; // Velocidad segun personaje.

    // True si el jugador se esta moviendo en el suelo.
    public bool IsMoving { get; private set; }

    // True si el jugador esta corriendo.
    public bool IsRunning { get; private set; }

    // Sensibilidad del mouse, ajustable desde menu y pausa.
    public float MouseSensitivity
    {
        get { return mouseSensitivity; }
        set { mouseSensitivity = Mathf.Clamp(value, 0.5f, 5f); }
    }

    // Multiplicador de velocidad del personaje elegido.
    public float SpeedMultiplier
    {
        get { return speedMultiplier; }
        set { speedMultiplier = Mathf.Clamp(value, 0.5f, 1.5f); }
    }

    // True si el jugador esta agachado.
    public bool IsCrouching
    {
        get { return isCrouching; }
    }

    // Prepara referencias y bloquea el cursor al iniciar la partida.
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        mouseSensitivity = GameSettings.Sensitivity;

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        LockCursor();
    }

    // Lee entradas cada frame: mouse, movimiento, salto y cursor.
    private void Update()
    {
        HandleCursorInput();
        Look();
        Move();
    }

    // Esc libera el cursor para probar; clic en la ventana lo vuelve a bloquear.
    private void HandleCursorInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UnlockCursor();
        }
        else if (Input.GetMouseButtonDown(0) &&
                 Cursor.lockState != CursorLockMode.Locked &&
                 Time.timeScale > 0f)
        {
            LockCursor();
        }
    }

    // Gira el cuerpo con el mouse X y la camara con el mouse Y.
    private void Look()
    {
        if (Cursor.lockState != CursorLockMode.Locked || cameraTransform == null)
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // Mueve al jugador con WASD o flechas segun la direccion que mira.
    private void Move()
    {
        float inputX = Input.GetAxisRaw("Horizontal");
        float inputZ = Input.GetAxisRaw("Vertical");
        Vector3 inputDirection = new Vector3(inputX, 0f, inputZ);
        inputDirection = Vector3.ClampMagnitude(inputDirection, 1f);

        isCrouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        bool wantsRun = Input.GetKey(KeyCode.LeftShift) && !isCrouching && inputZ > 0f;

        float currentSpeed = walkSpeed;
        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else if (wantsRun)
        {
            currentSpeed = runSpeed;
        }

        Vector3 moveDirection = transform.TransformDirection(inputDirection);
        Vector3 velocity = moveDirection * currentSpeed * speedMultiplier;

        IsMoving = inputDirection.magnitude > 0.1f && characterController.isGrounded;
        IsRunning = wantsRun && IsMoving;

        ApplyCrouch();
        ApplyGravityAndJump();

        velocity.y = verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    // Ajusta alto de capsula y camara al agacharse o levantarse.
    private void ApplyCrouch()
    {
        float targetHeight = isCrouching ? crouchHeight : normalHeight;
        float targetCameraY = isCrouching ? crouchCameraY : normalCameraY;

        characterController.height = Mathf.Lerp(
            characterController.height,
            targetHeight,
            crouchSmooth * Time.deltaTime);

        characterController.center = new Vector3(
            0f,
            characterController.height * 0.5f,
            0f);

        if (cameraTransform != null)
        {
            Vector3 cameraPosition = cameraTransform.localPosition;
            cameraPosition.y = Mathf.Lerp(
                cameraPosition.y,
                targetCameraY,
                crouchSmooth * Time.deltaTime);
            cameraTransform.localPosition = cameraPosition;
        }
    }

    // Aplica gravedad constante y salto con Espacio cuando toca el suelo.
    private void ApplyGravityAndJump()
    {
        if (characterController.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (Input.GetButtonDown("Jump"))
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    // Bloquea y oculta el cursor para jugar FPS.
    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Libera y muestra el cursor.
    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}

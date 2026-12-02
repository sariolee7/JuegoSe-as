using UnityEngine;

/// <summary>
/// Movimiento en tercera persona estilo Zelda, relativo a la cámara.
/// Requiere un CharacterController. Compatible con Unity 2022.3 LTS (Input Manager clásico).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Cámara que define hacia dónde es 'adelante'. Si se deja vacío usa Camera.main.")]
    [SerializeField] private Transform cameraTransform;
    [Tooltip("Animator opcional del modelo (parámetros: Speed, Grounded, Jump).")]
    [SerializeField] private Animator animator;

    [Header("Movimiento")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float acceleration = 12f;
    [Tooltip("Grados por segundo al girar hacia la dirección de movimiento.")]
    [SerializeField] private float turnSpeed = 720f;

    [Header("Salto y gravedad")]
    [SerializeField] private bool allowJump = true;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;
    [Tooltip("Pequeña fuerza hacia abajo para mantenerse pegado al suelo en rampas.")]
    [SerializeField] private float groundedStickForce = -2f;

    [Header("Entradas (Input Manager)")]
    [SerializeField] private string horizontalAxis = "Horizontal";
    [SerializeField] private string verticalAxis = "Vertical";
    [SerializeField] private KeyCode runKey = KeyCode.LeftShift;
    [SerializeField] private string jumpButton = "Jump";

    private CharacterController controller;
    private float currentSpeed;
    private float verticalVelocity;
    private bool canMove = true;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    /// <summary>Lo usa GameStateManager para congelar al jugador durante el diálogo.</summary>
    public bool CanMove
    {
        get => canMove;
        set
        {
            canMove = value;
            if (!canMove) currentSpeed = 0f;
        }
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        Vector2 input = canMove
            ? new Vector2(Input.GetAxisRaw(horizontalAxis), Input.GetAxisRaw(verticalAxis))
            : Vector2.zero;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 moveDir = GetCameraRelativeDirection(input);

        // Velocidad horizontal con aceleración suave
        float targetSpeed = input.sqrMagnitude > 0.01f
            ? (Input.GetKey(runKey) ? runSpeed : walkSpeed) * input.magnitude
            : 0f;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);

        // Girar el personaje hacia donde camina
        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        // Gravedad y salto
        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
            verticalVelocity = groundedStickForce;

        bool dialogueJustEnded = GameStateManager.Instance != null && GameStateManager.Instance.DialogueEndedThisFrame;
        if (canMove && allowJump && grounded && !dialogueJustEnded && Input.GetButtonDown(jumpButton))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (animator) animator.SetTrigger(JumpHash);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * currentSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (animator)
        {
            animator.SetFloat(SpeedHash, currentSpeed, 0.1f, Time.deltaTime);
            animator.SetBool(GroundedHash, controller.isGrounded);
        }
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f) return Vector3.zero;
        if (cameraTransform == null) return new Vector3(input.x, 0f, input.y).normalized;

        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        Vector3 dir = forward * input.y + right * input.x;
        return dir.sqrMagnitude > 1f ? dir.normalized : dir;
    }

    /// <summary>Gira al jugador para mirar a un punto (p. ej. al NPC al iniciar diálogo).</summary>
    public void FaceTowards(Vector3 worldPoint)
    {
        Vector3 dir = Vector3.ProjectOnPlane(worldPoint - transform.position, Vector3.up);
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }
}

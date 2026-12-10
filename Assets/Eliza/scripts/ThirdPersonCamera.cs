using UnityEngine;

/// <summary>
/// Cámara orbital en tercera persona: sigue al jugador, gira con el ratón
/// y se acerca si choca con paredes. Colócala en la Main Camera.
/// Sin temblor: sigue al jugador directamente en LateUpdate (sin SmoothDamp) y suaviza solo el alejamiento tras un choque.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;
    [Tooltip("Altura del punto que mira la cámara (aprox. hombros/cabeza).")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Distancia")]
    [SerializeField] private float distance = 5f;
    [SerializeField] private float minDistance = 1.5f;
    [SerializeField] private float maxDistance = 8f;
    [SerializeField] private float zoomSpeed = 4f;
    [Tooltip("Velocidad (m/s) con la que la cámara vuelve a alejarse después de chocar.")]
    [SerializeField] private float recoverSpeed = 12f;

    [Header("Rotación")]
    [SerializeField] private float mouseSensitivity = 3f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 70f;
    [SerializeField] private bool invertY = false;

    [Header("Colisión")]
    [SerializeField] private LayerMask collisionLayers = ~0;
    [SerializeField] private float collisionRadius = 0.25f;

    [Header("Cursor")]
    [SerializeField] private bool lockCursorOnStart = true;

    private float yaw;
    private float pitch = 15f;
    private float currentDistance;
    private bool inputEnabled = true;

    /// <summary>Lo usa GameStateManager para detener la cámara durante el diálogo.</summary>
    public bool InputEnabled
    {
        get => inputEnabled;
        set
        {
            inputEnabled = value;
            SetCursorLocked(value && lockCursorOnStart);
        }
    }

    /// <summary>Orienta la cámara (p. ej. tras aparecer en un punto de otra escena).</summary>
    public void SnapToTarget(float newYaw)
    {
        yaw = newYaw;
        currentDistance = distance;
    }

    private void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player) target = player.transform;
        }

        yaw = transform.eulerAngles.y;
        currentDistance = distance;
        SetCursorLocked(lockCursorOnStart);
    }

    // LateUpdate: corre después del Update del jugador, así la cámara siempre ve su posición final del frame.
    private void LateUpdate()
    {
        if (target == null) return;

        if (inputEnabled)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch += Input.GetAxis("Mouse Y") * mouseSensitivity * (invertY ? 1f : -1f);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            distance -= Input.GetAxis("Mouse ScrollWheel") * zoomSpeed;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

            // Escape libera el cursor, clic lo vuelve a bloquear (útil en el editor)
            if (Input.GetKeyDown(KeyCode.Escape)) SetCursorLocked(false);
            else if (Input.GetMouseButtonDown(0) && lockCursorOnStart) SetCursorLocked(true);
        }

        Vector3 pivot = target.position + targetOffset;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;

        // Distancia libre de obstáculos
        float wanted = distance;
        if (Physics.SphereCast(pivot, collisionRadius, back, out RaycastHit hit, distance,
                               collisionLayers, QueryTriggerInteraction.Ignore))
        {
            wanted = Mathf.Max(hit.distance, 0.2f);
        }

        // Si hay pared, se acerca al instante (no atraviesa); al despejarse, se aleja suave.
        currentDistance = wanted < currentDistance
            ? wanted
            : Mathf.MoveTowards(currentDistance, wanted, recoverSpeed * Time.deltaTime);

        transform.position = pivot + back * currentDistance;
        transform.rotation = rotation;
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
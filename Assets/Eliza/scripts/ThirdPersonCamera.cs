using UnityEngine;

/// <summary>
/// Cámara orbital en tercera persona: sigue al jugador, gira con el ratón/stick derecho
/// y se acerca si choca con paredes. Colócala en la Main Camera.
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

    [Header("Rotación")]
    [SerializeField] private float mouseSensitivity = 3f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 70f;
    [SerializeField] private bool invertY = false;
    [Tooltip("Suavizado del seguimiento (0 = instantáneo).")]
    [SerializeField] private float followSmoothTime = 0.05f;

    [Header("Colisión")]
    [SerializeField] private LayerMask collisionLayers = ~0;
    [SerializeField] private float collisionRadius = 0.25f;

    [Header("Cursor")]
    [SerializeField] private bool lockCursorOnStart = true;

    private float yaw;
    private float pitch = 15f;
    private Vector3 followVelocity;
    private Vector3 smoothedPivot;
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

    private void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player) target = player.transform;
        }

        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        if (target) smoothedPivot = target.position + targetOffset;

        SetCursorLocked(lockCursorOnStart);
    }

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

        Vector3 desiredPivot = target.position + targetOffset;
        smoothedPivot = Vector3.SmoothDamp(smoothedPivot, desiredPivot, ref followVelocity, followSmoothTime);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = rotation * Vector3.back;

        // Evitar atravesar paredes: acercar la cámara si algo bloquea la vista
        float finalDistance = distance;
        if (Physics.SphereCast(smoothedPivot, collisionRadius, back, out RaycastHit hit, distance,
                               collisionLayers, QueryTriggerInteraction.Ignore))
        {
            finalDistance = Mathf.Max(hit.distance, 0.2f);
        }

        transform.position = smoothedPivot + back * finalDistance;
        transform.rotation = rotation;
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}

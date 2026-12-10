using UnityEngine;

/// <summary>Compatibilidad Unity 2022 / Unity 6 (velocity pasó a linearVelocity).</summary>
public static class PhysicsCompat
{
    public static Vector3 GetVelocity(Rigidbody rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVelocity(Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}

/// <summary>
/// Caja/objeto que se puede agarrar con E (queda frente al jugador y lo sigue) y soltar con E.
/// Choca con paredes mientras se arrastra. Para empujarlo sin agarrarlo, el Player necesita PlayerPusher.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class GrabbableObject : MonoBehaviour, IInteractable
{
    [SerializeField] private string grabPrompt = "Agarrar";
    [SerializeField] private string dropPrompt = "Soltar";
    [Tooltip("Radio de la zona (en metros) donde aparece 'Presiona E'.")]
    [SerializeField] private float zoneRadius = 2f;
    [Tooltip("Distancia frente al jugador a la que queda el objeto (mide del centro del jugador al del objeto).")]
    [SerializeField] private float holdDistance = 1.7f;
    [SerializeField] private float followSpeed = 15f;
    [SerializeField] private float maxSpeed = 8f;
    [Tooltip("Cuánto se levanta el objeto del suelo al agarrarlo (metros). 0 = se arrastra por el suelo.")]
    [SerializeField] private float liftHeight = 0.8f;
    [Tooltip("Si el objeto queda más lejos que esto (atascado detrás de algo), se suelta solo.")]
    [SerializeField] private float breakDistance = 3f;

    private Rigidbody rb;
    private Collider[] cols;
    private Transform holder;
    private CharacterController holderCC;
    private bool held;
    private float yOffset;   // altura del objeto respecto al jugador al momento de agarrarlo

    public bool IsHeld => held;
    public string InteractionPrompt => held ? dropPrompt : grabPrompt;
    public Transform InteractionPoint => transform;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        cols = GetComponentsInChildren<Collider>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;   // no se vuelca al empujarlo
        rb.interpolation = RigidbodyInterpolation.Interpolate;  // movimiento fluido
    }

    private void OnEnable() => InteractableRegistry.All.Add(this);

    private void OnDisable()
    {
        InteractableRegistry.All.Remove(this);
        if (held) Drop();
    }

    public bool CanInteract(PlayerInteractor interactor)
    {
        if (held) return true;   // siempre se puede soltar
        if (SceneLoader.IsBusy) return false;
        if (GameStateManager.Instance != null && GameStateManager.Instance.State != GameState.Exploration) return false;
        return InteractableRegistry.InZone(transform, interactor.transform.position, zoneRadius);
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (held) Drop();
        else Grab(interactor);
    }

    private void Grab(PlayerInteractor interactor)
    {
        holder = interactor.transform;
        holderCC = holder.GetComponent<CharacterController>();
        held = true;
        yOffset = rb.position.y - holder.position.y;
        rb.useGravity = false;   // flota mientras lo llevas
        SetIgnorePlayer(true);
    }

    private void Drop()
    {
        held = false;
        rb.useGravity = true;    // al soltarlo cae
        SetIgnorePlayer(false);
        holder = null;
    }

    private void SetIgnorePlayer(bool ignore)
    {
        if (holderCC == null) return;
        foreach (var c in cols)
            if (c) Physics.IgnoreCollision(c, holderCC, ignore);
    }

    private void FixedUpdate()
    {
        if (!held) return;
        if (holder == null) { Drop(); return; }

        // Solo se mueve en horizontal: la gravedad y las paredes siguen funcionando
        Vector3 target = holder.position + holder.forward * holdDistance;
        Vector3 to = target - rb.position;
        to.y = 0f;

        if (to.magnitude > breakDistance) { Drop(); return; }

        Vector3 v = Vector3.ClampMagnitude(to * followSpeed, maxSpeed);

        // Sube hasta la altura de carga (relativa al jugador, así funciona en rampas y escalones)
        float targetY = holder.position.y + yOffset + liftHeight;
        v.y = Mathf.Clamp((targetY - rb.position.y) * followSpeed, -maxSpeed, maxSpeed);

        PhysicsCompat.SetVelocity(rb, v);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, zoneRadius);
    }
}
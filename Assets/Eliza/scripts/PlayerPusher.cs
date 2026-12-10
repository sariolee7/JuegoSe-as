using UnityEngine;

/// <summary>
/// Ponlo en el Player (junto al CharacterController). Permite empujar objetos con Rigidbody
/// simplemente caminando contra ellos. No depende de otros scripts.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerPusher : MonoBehaviour
{
    [SerializeField] private float pushPower = 2.5f;
    [Tooltip("No empuja objetos con más masa que esto (kg).")]
    [SerializeField] private float maxMass = 50f;

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic || body.mass > maxMass) return;
        if (hit.moveDirection.y < -0.3f) return;   // si estás encima, no lo empujes hacia abajo

        Vector3 dir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        if (dir.sqrMagnitude < 0.001f) return;
        dir.Normalize();

        Vector3 v = GetVelocity(body);
        v.x = dir.x * pushPower;
        v.z = dir.z * pushPower;
        SetVelocity(body, v);
    }

    private static Vector3 GetVelocity(Rigidbody rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    private static void SetVelocity(Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
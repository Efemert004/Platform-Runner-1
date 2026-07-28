using UnityEngine;

/// <summary>
/// A flat, stationary platform that continuously moves racers in one selected
/// horizontal direction while they remain in contact with its upper surface.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public sealed class DirectionalPushPlatform : MonoBehaviour
{
    public enum PushDirection
    {
        Left,
        Right,
        ForwardLeft,
        ForwardRight,
        BackwardLeft,
        BackwardRight
    }

    [Header("Platform push")]
    [Tooltip("The platform applies exactly one of these directions.")]
    [SerializeField] private PushDirection pushDirection =
        PushDirection.Right;

    [Tooltip("Horizontal movement added to a racer while it is on the platform.")]
    [Min(0f)]
    [SerializeField] private float pushSpeed = 3f;

    private Rigidbody platformBody;

    private void Awake()
    {
        platformBody = GetComponent<Rigidbody>();
        ConfigureBody();
    }

    private void OnValidate()
    {
        pushSpeed = Mathf.Max(0f, pushSpeed);
    }

    private void OnCollisionStay(Collision collision)
    {
        RunnerMotor racer = FindRacer(collision);
        if (racer == null || racer.IsRespawning)
            return;

        Vector3 worldDirection =
            transform.TransformDirection(GetLocalDirection());
        worldDirection.y = 0f;

        if (worldDirection.sqrMagnitude < 0.001f)
            return;

        racer.ApplyPlatformDrift(
            worldDirection.normalized * pushSpeed);
    }

    public void Configure(
        PushDirection direction,
        float configuredPushSpeed)
    {
        pushDirection = direction;
        pushSpeed = Mathf.Max(0f, configuredPushSpeed);
    }

    private Vector3 GetLocalDirection()
    {
        switch (pushDirection)
        {
            case PushDirection.Left:
                return Vector3.left;
            case PushDirection.Right:
                return Vector3.right;
            case PushDirection.ForwardLeft:
                return Vector3.forward + Vector3.left;
            case PushDirection.ForwardRight:
                return Vector3.forward + Vector3.right;
            case PushDirection.BackwardLeft:
                return Vector3.back + Vector3.left;
            case PushDirection.BackwardRight:
                return Vector3.back + Vector3.right;
            default:
                return Vector3.right;
        }
    }

    private RunnerMotor FindRacer(Collision collision)
    {
        if (collision.collider != null)
        {
            RunnerMotor racer =
                collision.collider.GetComponentInParent<RunnerMotor>();

            if (racer != null)
                return racer;
        }

        if (collision.rigidbody != null)
            return collision.rigidbody.GetComponentInParent<RunnerMotor>();

        return null;
    }

    private void ConfigureBody()
    {
        platformBody.useGravity = false;
        platformBody.isKinematic = true;
        platformBody.interpolation = RigidbodyInterpolation.Interpolate;
        platformBody.collisionDetectionMode =
            CollisionDetectionMode.ContinuousSpeculative;
        platformBody.constraints = RigidbodyConstraints.FreezeAll;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 direction =
            transform.TransformDirection(GetLocalDirection()).normalized;
        Vector3 start = transform.position + Vector3.up;
        Vector3 end = start + direction * 4f;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawSphere(end, 0.2f);
    }
}

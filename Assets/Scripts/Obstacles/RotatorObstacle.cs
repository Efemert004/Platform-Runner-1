using UnityEngine;

/// <summary>
/// Physics-synchronised rotator used by Obstacle1004.
/// The kinematic root rotates every child stick around the Y axis. Only colliders
/// marked Push apply an impulse; the hub is marked Restart and is handled by RunnerMotor.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class RotatorObstacle : MonoBehaviour
{
    [Header("Rotation")]
    [SerializeField] private float degreesPerSecond = 180f;

    [Header("Stick force")]
    [SerializeField] private float tangentialPush = 10f;
    [SerializeField] private float outwardPush = 3.5f;
    [SerializeField] private float backwardPush = 6f;
    [SerializeField] private float upwardPush = 8f;
    [SerializeField] private float movementLockDuration = 0.55f;

    private Rigidbody obstacleBody;

    private void Awake()
    {
        obstacleBody = GetComponent<Rigidbody>();
        ConfigureBody();
    }

    private void FixedUpdate()
    {
        Quaternion rotationStep = Quaternion.Euler(
            0f,
            degreesPerSecond * Time.fixedDeltaTime,
            0f);

        obstacleBody.MoveRotation(
            obstacleBody.rotation * rotationStep);
    }

    private void OnCollisionEnter(Collision collision)
    {
        RunnerMotor racer = FindRacer(collision);
        if (racer == null || racer.IsRespawning)
            return;

        if (!TryGetPushContact(collision, out ContactPoint pushContact))
            return;

        Vector3 axis = transform.up.normalized;
        Vector3 radial = Vector3.ProjectOnPlane(
            pushContact.point - transform.position,
            axis);

        if (radial.sqrMagnitude < 0.001f)
        {
            radial = Vector3.ProjectOnPlane(
                racer.RacerTransform.position - transform.position,
                axis);
        }

        radial = radial.sqrMagnitude > 0.001f
            ? radial.normalized
            : transform.right;

        float rotationDirection = Mathf.Sign(degreesPerSecond);
        if (Mathf.Approximately(rotationDirection, 0f))
            rotationDirection = 1f;

        Vector3 tangent =
            Vector3.Cross(axis, radial).normalized * rotationDirection;

        Vector3 velocityImpulse =
            tangent * tangentialPush +
            radial * outwardPush +
            Vector3.back * backwardPush +
            axis * upwardPush;

        racer.ApplyExternalImpulse(
            velocityImpulse,
            movementLockDuration);
    }

    public void Configure(
        float rotationSpeed,
        float tangentialForce,
        float outwardForce,
        float backwardForce,
        float upwardForce,
        float lockDuration)
    {
        degreesPerSecond = rotationSpeed;
        tangentialPush = tangentialForce;
        outwardPush = outwardForce;
        backwardPush = backwardForce;
        upwardPush = upwardForce;
        movementLockDuration = Mathf.Max(0f, lockDuration);
    }

    private void ConfigureBody()
    {
        obstacleBody.useGravity = false;
        obstacleBody.isKinematic = true;
        obstacleBody.interpolation = RigidbodyInterpolation.Interpolate;
        obstacleBody.collisionDetectionMode =
            CollisionDetectionMode.ContinuousSpeculative;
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

    private bool TryGetPushContact(
        Collision collision,
        out ContactPoint pushContact)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            Collider obstacleCollider = GetOwnedCollider(contact);

            if (obstacleCollider == null)
                continue;

            ObstacleResponseMarker marker =
                obstacleCollider.GetComponent<ObstacleResponseMarker>();

            if (marker != null &&
                marker.Response == ObstacleResponse.Push)
            {
                pushContact = contact;
                return true;
            }
        }

        pushContact = default;
        return false;
    }

    private Collider GetOwnedCollider(ContactPoint contact)
    {
        if (IsOwnedByThisObstacle(contact.thisCollider))
            return contact.thisCollider;

        if (IsOwnedByThisObstacle(contact.otherCollider))
            return contact.otherCollider;

        return null;
    }

    private bool IsOwnedByThisObstacle(Collider candidate)
    {
        if (candidate == null)
            return false;

        Transform candidateTransform = candidate.transform;
        return candidateTransform == transform ||
               candidateTransform.IsChildOf(transform);
    }
}

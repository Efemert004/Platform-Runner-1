using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Shared movement core for every racer (player and AI). This is the ONE copy of the
/// forward+swerve+rotate+respawn logic, so the player and opponents can never drift
/// apart in feel (DRY). Subclasses are thin: they only decide a steering command.
///
/// Design notes:
///  - Template Method: FixedUpdate runs the fixed physics recipe and calls the abstract
///    GetSteering() for the one thing that differs between player and AI.
///  - DIP: collision handling depends on IObstacleClassifier, not on concrete rules.
///  - Events: crash/restart/finish are C# events so UI, the fail counter and the future
///    RaceManager subscribe without this class knowing about them.
///  - Serialized field NAMES are kept identical to the original Characters.cs so the
///    prefab-baked values and the scene's forwardSpeed=8 override keep applying after
///    the fields moved up into this base type.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public abstract class RunnerMotor : MonoBehaviour, IRacer
{
    private const RigidbodyConstraints NormalRotationConstraints =
        RigidbodyConstraints.FreezeRotationX |
        RigidbodyConstraints.FreezeRotationZ;

    [Header("Movement")]
    [SerializeField] protected float forwardSpeed = 5f;
    [SerializeField] protected float horizontalSpeed = 8f;
    [SerializeField] protected float rotationSpeed = 2f;
    [SerializeField] protected float minimumX = -7.5f;
    [SerializeField] protected float maximumX = 7.5f;

    [Header("Respawn")]
    [SerializeField] protected float respawnDelay = 1f;
    [SerializeField] protected GameObject respawnEffectPrefab;
    [SerializeField] protected float respawnEffectDelay = 0.5f;
    [SerializeField] protected float respawnEffectYOffset = -0.05f;

    [Header("Obstacle response (data-driven, Open/Closed)")]
    [Tooltip("Root-name prefixes that RESTART this racer.")]
    [SerializeField] protected string[] restartPrefixes = { "Obstacle" };
    [Tooltip("Root-name prefixes this racer only PUSHES through (no restart). Opponents set this to Obstacle101 (the rotator stick).")]
    [SerializeField] protected string[] pushPrefixes = new string[0];

    protected Rigidbody body;
    protected bool isRespawning;

    private float targetX;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private IObstacleClassifier obstacleClassifier;
    private Collider progressCollider;
    private Vector3 platformDriftVelocity;
    private float platformDriftValidUntil;
    private bool hasFinished;
    private float externalImpulseLockUntil;
    private bool rotationLockedByExternalImpulse;

    // ---- IRacer ----
    public event Action<IRacer> Crashed;
    public event Action<IRacer> Restarted;
    public event Action<IRacer> Finished;

    /// <summary>Ranking hook: the RaceManager ranks racers by this value.</summary>
    // Some character visuals/colliders are offset from their Rigidbody root.
    // Ranking by the collider centre keeps their visible course position accurate.
    public float ForwardProgress =>
        progressCollider != null
            ? progressCollider.bounds.center.z
            : body.position.z;
    public Transform RacerTransform => transform;
    public abstract bool IsPlayer { get; }

    /// <summary>
    /// Model-forward correction applied after steering. The player model faces Unity +Z,
    /// while the opponent model is authored facing the opposite direction.
    /// </summary>
    protected virtual float FacingYawOffset => 0f;

    /// <summary>
    /// AI runners may strafe left/right while their character art keeps looking down-track.
    /// The player leaves this false and continues to lean toward its movement direction.
    /// </summary>
    protected virtual bool KeepFacingCourseForward => false;

    // ---- Read-only accessors for subclasses / steering ----
    public float CurrentX => body.position.x;
    public float MinimumX => minimumX;
    public float MaximumX => maximumX;
    public float ForwardSpeed => forwardSpeed;
    public bool IsRespawning => isRespawning;
    public Vector3 StartPosition => startPosition;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody>();
        progressCollider = GetComponent<Collider>();
        body.constraints = NormalRotationConstraints;

        // Each racer captures ITS OWN start pose, so restart is independent per agent.
        startPosition = body.position;
        startRotation = body.rotation;
        targetX = body.position.x;

        obstacleClassifier = new NamePrefixObstacleClassifier(restartPrefixes, pushPrefixes);

        OnMotorAwake();
    }

    /// <summary>Subclass initialisation hook (runs after the motor is set up).</summary>
    protected virtual void OnMotorAwake() { }

    // Registering in Start (not Awake) guarantees RaceManager.Awake has already run,
    // so RaceManager.Instance is non-null regardless of scene object order.
    protected virtual void Start()
    {
        RaceManager.Instance?.Register(this);
    }

    protected virtual void OnDestroy()
    {
        RaceManager.Instance?.Unregister(this);
    }

    /// <summary>The one thing subclasses differ on: what lateral target to steer toward.</summary>
    protected abstract SteeringDecision GetSteering(float deltaTime);

    private void FixedUpdate()
    {
        if (isRespawning)
            return;

        // Tap-to-start gate: nobody (player or AI) moves until the first tap.
        if (RaceManager.Instance != null && !RaceManager.Instance.HasStarted)
            return;

        // Let obstacle impulses control the Rigidbody briefly. Without this pause,
        // the normal auto-run MovePosition would immediately cancel the knockback.
        if (Time.time < externalImpulseLockUntil)
            return;

        if (rotationLockedByExternalImpulse)
        {
            body.angularVelocity = Vector3.zero;
            body.constraints = NormalRotationConstraints;
            rotationLockedByExternalImpulse = false;
        }

        // Physics contacts (e.g. the spinning rotator stick) impart Y-axis angular
        // velocity, and Y is intentionally left free so we can steer the yaw. Zero it
        // every step so a bump never makes the racer spin like a top; facing is then
        // set explicitly by MoveRotation below.
        body.angularVelocity = Vector3.zero;

        float deltaTime = Time.fixedDeltaTime;
        SteeringDecision decision = GetSteering(deltaTime);

        // ---- Lateral swerve (identical maths to the original player controller) ----
        float nextX = body.position.x;

        if (decision.Active)
        {
            targetX = Mathf.Clamp(decision.TargetX, minimumX, maximumX);
            nextX = Mathf.MoveTowards(
                body.position.x,
                targetX,
                horizontalSpeed * deltaTime
            );
        }

        nextX = Mathf.Clamp(nextX, minimumX, maximumX);

        // A directional platform refreshes this velocity while the racer remains on it.
        Vector3 activePlatformDrift =
            Time.fixedTime <= platformDriftValidUntil
                ? platformDriftVelocity
                : Vector3.zero;

        // ---- Forward advance along +Z (optionally eased by the AI brake) ----
        float appliedForwardSpeed = forwardSpeed * Mathf.Clamp01(decision.SpeedScale);

        Vector3 controlVelocity = new Vector3(
            (nextX - body.position.x) / deltaTime,
            0f,
            appliedForwardSpeed
        );

        // Controls and the platform are independent velocities and are added together.
        // Example: 4 units left + 2 units right = 2 units left.
        Vector3 totalPlanarVelocity =
            controlVelocity + activePlatformDrift;

        nextX = Mathf.Clamp(
            body.position.x + totalPlanarVelocity.x * deltaTime,
            minimumX,
            maximumX
        );

        Vector3 nextPosition = new Vector3(
            nextX,
            body.position.y,
            body.position.z + totalPlanarVelocity.z * deltaTime
        );

        body.MovePosition(nextPosition);

        // ---- Yaw toward movement direction (yaw-only; X/Z rotation is frozen) ----
        float horizontalVelocity =
            (nextX - body.position.x) / deltaTime;

        Vector3 movementDirection = new Vector3(
            horizontalVelocity,
            0f,
            totalPlanarVelocity.z
        );

        if (movementDirection.sqrMagnitude < 0.001f)
            movementDirection = Vector3.forward;

        Quaternion targetRotation;

        if (KeepFacingCourseForward)
        {
            // Keep the opponent's root at its fixed authored yaw. Lateral avoidance still
            // changes position, but it no longer makes the visual turn sideways.
            targetRotation = Quaternion.Euler(0f, FacingYawOffset, 0f);
            body.MoveRotation(targetRotation);
        }
        else
        {
            targetRotation =
                Quaternion.LookRotation(movementDirection.normalized) *
                Quaternion.Euler(0f, FacingYawOffset, 0f);

            Quaternion smoothRotation = Quaternion.Slerp(
                body.rotation,
                targetRotation,
                rotationSpeed * deltaTime
            );

            body.MoveRotation(smoothRotation);
        }
    }

    /// <summary>
    /// Applies an obstacle knockback to every kind of racer (player and AI).
    /// Normal auto-run is suspended briefly so the physics impulse remains visible.
    /// </summary>
    public void ApplyExternalImpulse(
        Vector3 velocityChange,
        float movementLockDuration)
    {
        if (isRespawning)
            return;

        externalImpulseLockUntil = Mathf.Max(
            externalImpulseLockUntil,
            Time.time + Mathf.Max(0f, movementLockDuration));

        // Collision contacts can add angular velocity even when AddForce is applied
        // through the centre. Lock all rotation only for the knockback window so the
        // racer flies upright instead of spinning like a top.
        body.angularVelocity = Vector3.zero;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        rotationLockedByExternalImpulse = true;

        body.linearVelocity = Vector3.zero;
        body.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    /// <summary>
    /// Refreshed by a directional platform during collision contact. It intentionally
    /// does not lock normal movement, so steering against the push remains possible.
    /// </summary>
    public void ApplyPlatformDrift(Vector3 planarVelocity)
    {
        if (isRespawning)
            return;

        planarVelocity.y = 0f;
        platformDriftVelocity = planarVelocity;
        platformDriftValidUntil =
            Time.fixedTime + Time.fixedDeltaTime * 2f;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isRespawning)
            return;

        // Racer-vs-racer contacts classify as None (their names are not "Obstacle*"),
        // so bumping never restarts anyone - exactly as required.
        Transform hitTransform = collision.collider != null
            ? collision.collider.transform
            : collision.transform;

        if (obstacleClassifier.Classify(hitTransform) == ObstacleResponse.Restart)
            StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        isRespawning = true;
        Crashed?.Invoke(this);

        // Reset ONLY this agent, to ITS OWN captured start pose. Never touches the race.
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = startPosition;
        body.rotation = startRotation;
        body.constraints = NormalRotationConstraints;
        platformDriftVelocity = Vector3.zero;
        platformDriftValidUntil = 0f;
        targetX = startPosition.x;
        externalImpulseLockUntil = 0f;
        rotationLockedByExternalImpulse = false;

        OnRespawnPositionReset();

        float effectDelay = Mathf.Min(respawnEffectDelay, respawnDelay);
        yield return new WaitForSeconds(effectDelay);

        if (respawnEffectPrefab != null)
        {
            Vector3 effectPosition =
                startPosition + Vector3.up * respawnEffectYOffset;

            Instantiate(respawnEffectPrefab, effectPosition, Quaternion.identity);
        }

        float remainingDelay = respawnDelay - effectDelay;
        if (remainingDelay > 0f)
            yield return new WaitForSeconds(remainingDelay);

        isRespawning = false;
        OnRestartComplete();
        Restarted?.Invoke(this);
    }

    /// <summary>Subclass hook: reset steering state right after the pose snaps back.</summary>
    protected virtual void OnRespawnPositionReset() { }

    /// <summary>Subclass hook: called once the respawn delay has elapsed.</summary>
    protected virtual void OnRestartComplete() { }

    /// <summary>Called by the finish trigger; raises Finished once.</summary>
    public void ReportFinished()
    {
        if (hasFinished)
            return;

        hasFinished = true;
        Finished?.Invoke(this);
    }
}

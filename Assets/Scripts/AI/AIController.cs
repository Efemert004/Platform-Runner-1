using UnityEngine;

/// <summary>
/// AI opponent. Reuses the shared RunnerMotor for all physics/motion and only replaces
/// the human mouse input with context-steering decisions that produce a target X.
///
/// Obstacle handling split (the key correctness point):
///  - STEERING: every "Obstacle*" (including the rotator stick) is avoided as a solid body.
///  - RESTART:  pushPrefixes = { "Obstacle101" } (set on the opponent prefab), so touching
///    the rotator stick only bumps the opponent - every OTHER obstacle restarts it.
/// </summary>
public class AIController : RunnerMotor
{
    [SerializeField] private OpponentProfile profile = OpponentProfile.Default;

    [Header("Visual orientation")]
    [Tooltip("Yaw correction for the selected opponent model. The direct HyperCasual model faces +Z, so it uses 0.")]
    [SerializeField] private float facingYawOffset = 180f;

    // Shared scratch buffer for neighbour queries (used synchronously, so sharing is safe).
    private static readonly Collider[] racerBuffer = new Collider[16];

    private ContextSteeringSensor sensor;
    private System.Random rng;
    private float decisionTimer;
    private float chosenX;
    private float cachedSpeedScale = 1f;
    private float noisePhase;

    public override bool IsPlayer => false;
    protected override float FacingYawOffset => facingYawOffset;
    protected override bool KeepFacingCourseForward => true;

    /// <summary>
    /// Injected by the spawner before the first physics step. Applies per-agent tuning to
    /// the shared motor fields and (re)builds the brain, so it works whether Configure runs
    /// before or after Awake.
    /// </summary>
    public void Configure(OpponentProfile assignedProfile)
    {
        profile = assignedProfile;
        forwardSpeed = profile.ForwardSpeed;
        horizontalSpeed = profile.MaxLateralSpeed;
        InitBrain();
    }

    protected override void OnMotorAwake()
    {
        InitBrain();
    }

    private void InitBrain()
    {
        sensor = new ContextSteeringSensor(profile.SlotCount, MinimumX, MaximumX, profile.BodyRadius);
        rng = new System.Random(profile.Seed);
        noisePhase = (float)rng.NextDouble() * 100f;
        chosenX = CurrentX;
        decisionTimer = 0f;
        cachedSpeedScale = 1f;
    }

    protected override SteeringDecision GetSteering(float deltaTime)
    {
        // Private runtime fields are cleared when scripts recompile during Play Mode.
        // Rebuild the brain lazily so a hot reload cannot leave the sensor null.
        if (sensor == null || rng == null)
            InitBrain();

        // Reaction latency: only re-decide every ReactionInterval seconds; hold the last
        // target between decisions. Laggier agents commit late and occasionally clip -
        // which reads as human error and feeds the independent restart loop.
        decisionTimer -= deltaTime;

        if (decisionTimer <= 0f)
        {
            chosenX = DecideTargetX(out cachedSpeedScale);
            decisionTimer = profile.ReactionInterval;
        }

        return new SteeringDecision(true, chosenX, cachedSpeedScale);
    }

    private float DecideTargetX(out float speedScale)
    {
        Vector3 position = RacerTransform.position;

        float sensorTarget = sensor.Evaluate(
            position, CurrentX, ForwardSpeed, profile, chosenX, out speedScale);

        // Organic per-agent wander so no two clear-track paths overlay.
        noisePhase += profile.ReactionInterval;
        float noise =
            (Mathf.PerlinNoise(noisePhase, profile.Seed * 0.001f) - 0.5f)
            * 2f * profile.NoiseAmplitude;

        float separation = ComputeSeparationBias();

        float candidate = Mathf.Clamp(sensorTarget + noise + separation, MinimumX, MaximumX);

        // Re-validate: never let noise/separation shove us back into a blocked corridor.
        if (sensor.DangerAt(candidate) > sensor.DangerAt(sensorTarget) + 0.2f)
            candidate = sensorTarget;

        return candidate;
    }

    // Lateral anti-clump push away from nearby racers (player + opponents). Kept separate
    // from the obstacle danger field and re-validated by the caller.
    private float ComputeSeparationBias()
    {
        int count = Physics.OverlapSphereNonAlloc(
            RacerTransform.position,
            profile.SeparationRadius,
            racerBuffer,
            ~0,
            QueryTriggerInteraction.Ignore
        );
        count = Mathf.Min(count, racerBuffer.Length);

        float bias = 0f;

        for (int i = 0; i < count; i++)
        {
            Collider col = racerBuffer[i];
            if (col == null)
                continue;

            Transform t = col.transform;
            if (t == RacerTransform)
                continue;
            if (!t.CompareTag("opponent") && !t.CompareTag("player"))
                continue;

            float dz = Mathf.Abs(t.position.z - RacerTransform.position.z);
            if (dz > profile.SeparationRadius)
                continue;

            float dx = CurrentX - t.position.x;
            float dist = Mathf.Max(0.1f, Mathf.Abs(dx));

            // Deterministic tie-break when perfectly aligned, so two agents don't mirror-lock.
            float direction = Mathf.Approximately(dx, 0f)
                ? (RacerTransform.GetInstanceID() % 2 == 0 ? 1f : -1f)
                : Mathf.Sign(dx);

            bias += direction / dist;
        }

        return bias * profile.SeparationWeight;
    }

    protected override void OnRespawnPositionReset()
    {
        chosenX = StartPosition.x;
        decisionTimer = 0f;
        cachedSpeedScale = 1f;
    }
}

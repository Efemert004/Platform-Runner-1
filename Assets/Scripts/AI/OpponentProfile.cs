using UnityEngine;

/// <summary>
/// Per-opponent tuning. Varying these (rather than the pathing) is what makes the 10
/// opponents feel intelligent yet non-identical and occasionally fallible. The seed only
/// fixes each brain's PERSONALITY; exact trajectories are not reproducible because 11
/// MovePosition bodies physically bump each other (which the brief wants).
/// </summary>
[System.Serializable]
public struct OpponentProfile
{
    [Header("Identity")]
    public int Seed;

    [Header("Motor tuning (varied around the player's 8 / 8)")]
    public float ForwardSpeed;
    public float MaxLateralSpeed;

    [Header("Sensing / decision")]
    public float LookAheadDistance;   // how far ahead in +Z the brain scans
    public float ReactionInterval;    // seconds between re-decisions (higher = laggier)
    public float SafetyMargin;        // extra clearance added around obstacles
    public float DynamicPadding;      // extra X inflation to account for movers
    public int SlotCount;             // lateral resolution of the danger field

    [Header("Prediction / reachability (smarter avoidance)")]
    public float PredictionHorizon;    // seconds of motion lead when predicting movers (capped)
    public float ReachabilityWeight;   // [0,1] how strongly clear-but-unreachable gaps are avoided
    public float ReactionUrgencyScale; // [0..1] how much the reaction interval shrinks near danger

    [Header("Character")]
    public float NoiseAmplitude;      // organic lateral wander on a clear track
    public float SeparationRadius;    // how close a neighbour must be to be avoided
    public float SeparationWeight;    // strength of the anti-clump push
    public float BodyRadius;          // capsule radius (~0.5)

    [Header("Timing brake")]
    public float MinSpeedScale;        // slowest the brain will ease to when boxed in
    public float BrakeDangerThreshold; // danger/cost level above which it starts easing

    public static OpponentProfile Default => new OpponentProfile
    {
        Seed = 0,
        ForwardSpeed = 8f,
        MaxLateralSpeed = 8f,
        LookAheadDistance = 14f,
        ReactionInterval = 0.10f,
        SafetyMargin = 0.4f,
        DynamicPadding = 0.6f,
        SlotCount = 61,
        PredictionHorizon = 1.0f,
        ReachabilityWeight = 1.0f,
        ReactionUrgencyScale = 0.45f,
        NoiseAmplitude = 0.5f,
        SeparationRadius = 1.6f,
        SeparationWeight = 0.5f,
        BodyRadius = 0.5f,
        MinSpeedScale = 0.55f,
        BrakeDangerThreshold = 0.85f
    };

    /// <summary>
    /// Deterministically derive a distinct profile for opponent <paramref name="index"/>.
    /// A single "skill" roll drives correlated traits: skilled agents look farther, react
    /// faster, keep tighter margins, wander less, PREDICT movers farther and refuse
    /// unreachable gaps; reckless agents do the opposite and crash (and independently
    /// restart) more - which reads as human error.
    /// </summary>
    public static OpponentProfile Generate(int index, int total, int masterSeed)
    {
        var rng = new System.Random(masterSeed + index * 7919);
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        float skill = Range(0.35f, 1f);

        OpponentProfile p = Default;
        p.Seed = masterSeed + index * 7919;
        p.ForwardSpeed = Range(7.4f, 8.6f);            // avg near the player's 8, for lead changes
        p.MaxLateralSpeed = Range(7f, 9f);
        p.LookAheadDistance = Mathf.Lerp(9f, 18f, skill);
        p.ReactionInterval = Mathf.Lerp(0.22f, 0.05f, skill);
        p.SafetyMargin = Mathf.Lerp(0.15f, 0.75f, skill);
        p.NoiseAmplitude = Mathf.Lerp(0.9f, 0.25f, skill);
        p.PredictionHorizon = Mathf.Lerp(0.5f, 1.3f, skill);      // skilled lead movers farther
        p.ReachabilityWeight = Mathf.Lerp(0.45f, 1f, skill);      // reckless still dive at bad gaps
        p.ReactionUrgencyScale = Mathf.Lerp(0.6f, 0.35f, skill);  // skilled tighten more near danger
        return p;
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared, self-bootstrapping motion tracker for animated / kinematic obstacles.
///
/// Why it exists: the obstacle prefabs are Animator-driven (UpdateMode Normal) sitting on
/// kinematic Rigidbodies, so Rigidbody.linearVelocity is ~0 / unreliable. This tracker
/// estimates each obstacle's world velocity, its observed lateral travel range and its
/// widest observed footprint from the frame-to-frame delta of Collider.bounds.center, which
/// always reflects the latest Animator write. The steering sensor then predicts where a
/// mover WILL be when the runner arrives, instead of only seeing where it IS now.
///
/// Zero wiring (hard requirement): the tracker creates itself via
/// [RuntimeInitializeOnLoadMethod] on a hidden DontDestroyOnLoad object, and discovers
/// obstacles itself with a periodic scan of every collider under a root whose name
/// StartsWith "Obstacle" (including inactive roots). There is nothing to place in a scene
/// and nothing to assign in the Inspector. Runtime-spawned obstacles are picked up by the
/// next scan (or immediately, when the sensor calls Register on an OverlapBox hit).
///
/// Sampling runs once per FixedUpdate (the physics/decision cadence the opponents read on),
/// but velocity is divided by REAL elapsed time and change-gated + EMA-smoothed, so it does
/// not alias against the Update-loop Animator (some fixed steps see a fresh pose, some see
/// none). This keeps the estimate stable across the Update-vs-FixedUpdate mismatch.
/// </summary>
public sealed class ObstacleMotionTracker : MonoBehaviour
{
    /// <summary>Estimated motion snapshot for one obstacle, consumed by the sensor.</summary>
    public readonly struct MotionSample
    {
        public readonly Vector3 Velocity;   // EMA-smoothed world velocity of bounds.center
        public readonly Vector3 MinCenter;  // observed min of bounds.center (per axis)
        public readonly Vector3 MaxCenter;  // observed max of bounds.center (per axis)
        public readonly Vector3 MaxExtent;  // widest bounds.extents ever seen (swept footprint)
        public readonly bool Valid;         // false until at least one velocity delta measured

        public MotionSample(Vector3 velocity, Vector3 minCenter, Vector3 maxCenter, Vector3 maxExtent, bool valid)
        {
            Velocity = velocity;
            MinCenter = minCenter;
            MaxCenter = maxCenter;
            MaxExtent = maxExtent;
            Valid = valid;
        }
    }

    private sealed class Entry
    {
        public Collider Col;
        public Vector3 LastCenter;
        public float LastMoveTime;
        public Vector3 Vel;
        public Vector3 MinCenter;
        public Vector3 MaxCenter;
        public Vector3 MaxExtent;
        public bool Initialized;   // baseline captured from a first ACTIVE sample
        public bool HasVel;        // at least one velocity delta measured
    }

    // EMA weight on the newest raw velocity. Absorbs Update-vs-FixedUpdate aliasing and AABB
    // jitter while still reacting to reversals within a frame or two.
    private const float VelocitySmoothing = 0.4f;

    // Below this per-step centre displacement we treat the obstacle as momentarily still and
    // gently decay the velocity toward zero (also damps overshoot right at turning points).
    private const float MoveEpsilon = 0.0005f;
    private const float StillDecay = 0.1f;

    // A single-step jump larger than this is a teleport / pooled recycle, not real motion:
    // reset the baseline and observed range so a discontinuity cannot poison the prediction.
    private const float TeleportThreshold = 8f;

    // Per-axis velocity clamp so a one-frame spike can never blow up the prediction.
    private const float MaxSpeedPerAxis = 40f;

    // How often the tracker rescans the scene for new / re-enabled obstacles.
    private const float RescanInterval = 2f;

    private static ObstacleMotionTracker instance;
    public static ObstacleMotionTracker Instance => instance;

    private readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>(128);
    private readonly List<int> keyScratch = new List<int>(128);
    private readonly List<int> deadScratch = new List<int>(32);
    private float rescanTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        var go = new GameObject("~ObstacleMotionTracker") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ObstacleMotionTracker>();
    }

    private void Awake()
    {
        // Survive scene reloads as a single instance; a stray duplicate destroys itself.
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        Rescan();
    }

    /// <summary>
    /// Discover every obstacle collider in the scene (including inactive roots) and start
    /// tracking any not seen yet. Cheap enough to run every couple of seconds; also called
    /// once on Awake so ranges start warming before any runner is near.
    /// </summary>
    private void Rescan()
    {
        Collider[] all = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Collider c = all[i];
            if (c != null && HasObstacleAncestor(c.transform))
                Register(c);
        }
    }

    /// <summary>
    /// Begin tracking a collider if it is not already tracked. Idempotent and cheap; the
    /// sensor also calls it on OverlapBox hits so a just-spawned obstacle is covered before
    /// the next scan. The baseline is captured lazily on the first ACTIVE sample, so an
    /// inactive collider's stale/origin bounds never seed the observed range.
    /// </summary>
    public void Register(Collider col)
    {
        if (col == null)
            return;

        int id = col.GetInstanceID();
        if (entries.ContainsKey(id))
            return;

        entries[id] = new Entry
        {
            Col = col,
            LastCenter = Vector3.zero,
            LastMoveTime = 0f,
            Vel = Vector3.zero,
            MinCenter = Vector3.zero,
            MaxCenter = Vector3.zero,
            MaxExtent = Vector3.zero,
            Initialized = false,
            HasVel = false
        };
    }

    /// <summary>Latest motion snapshot for a collider, if it is being tracked.</summary>
    public bool TryGetSample(Collider col, out MotionSample sample)
    {
        if (col != null && entries.TryGetValue(col.GetInstanceID(), out Entry e) && e.Initialized)
        {
            sample = new MotionSample(e.Vel, e.MinCenter, e.MaxCenter, e.MaxExtent, e.HasVel);
            return true;
        }

        sample = default;
        return false;
    }

    private void FixedUpdate()
    {
        rescanTimer -= Time.fixedDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = RescanInterval;
            Rescan();
        }

        float now = Time.time;

        // Iterate over a key snapshot so destroyed entries can be pruned inside the loop.
        keyScratch.Clear();
        keyScratch.AddRange(entries.Keys);
        deadScratch.Clear();

        for (int i = 0; i < keyScratch.Count; i++)
        {
            int id = keyScratch[i];
            Entry e = entries[id];

            if (e.Col == null)
            {
                deadScratch.Add(id);
                continue;
            }

            // Disabled obstacles are not animating; hold their last known state.
            if (!e.Col.gameObject.activeInHierarchy)
                continue;

            Bounds b = e.Col.bounds;
            Vector3 center = b.center;

            if (!e.Initialized)
            {
                // First active reading: seed the baseline from the real (active) pose.
                e.LastCenter = center;
                e.LastMoveTime = now;
                e.MinCenter = center;
                e.MaxCenter = center;
                e.MaxExtent = b.extents;
                e.Vel = Vector3.zero;
                e.HasVel = false;
                e.Initialized = true;
                continue;
            }

            Vector3 delta = center - e.LastCenter;
            float distSqr = delta.sqrMagnitude;

            if (distSqr > TeleportThreshold * TeleportThreshold)
            {
                // Teleport / pool recycle: drop the poisoned history, do not fabricate speed.
                e.LastCenter = center;
                e.LastMoveTime = now;
                e.MinCenter = center;
                e.MaxCenter = center;
                e.MaxExtent = b.extents;
                e.Vel = Vector3.zero;
                e.HasVel = false;
                continue;
            }

            if (distSqr > MoveEpsilon * MoveEpsilon)
            {
                float dt = now - e.LastMoveTime;
                if (dt > 1e-4f)
                {
                    Vector3 raw = delta / dt;
                    raw.x = Mathf.Clamp(raw.x, -MaxSpeedPerAxis, MaxSpeedPerAxis);
                    raw.y = Mathf.Clamp(raw.y, -MaxSpeedPerAxis, MaxSpeedPerAxis);
                    raw.z = Mathf.Clamp(raw.z, -MaxSpeedPerAxis, MaxSpeedPerAxis);

                    e.Vel = e.HasVel ? Vector3.Lerp(e.Vel, raw, VelocitySmoothing) : raw;
                    e.HasVel = true;
                }

                e.LastCenter = center;
                e.LastMoveTime = now;
            }
            else
            {
                // Momentarily still (or at a turning point): ease velocity toward zero.
                e.Vel = Vector3.Lerp(e.Vel, Vector3.zero, StillDecay);
            }

            // Observed travel range (clamps prediction) and swept footprint (covers spinners
            // whose centre barely moves but whose arm sweeps a wide arc over one rotation).
            e.MinCenter = Vector3.Min(e.MinCenter, center);
            e.MaxCenter = Vector3.Max(e.MaxCenter, center);
            e.MaxExtent = Vector3.Max(e.MaxExtent, b.extents);
        }

        for (int i = 0; i < deadScratch.Count; i++)
            entries.Remove(deadScratch[i]);
    }

    private static bool HasObstacleAncestor(Transform t)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.name.StartsWith("Obstacle"))
                return true;
            current = current.parent;
        }
        return false;
    }
}

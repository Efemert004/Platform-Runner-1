using UnityEngine;

/// <summary>
/// Reactive context-steering sensor. Discretises the track width into slots, paints a
/// danger value per slot from every obstacle currently overlapping a look-ahead box, and
/// returns the clearest slot to swerve toward. Plain C# (no MonoBehaviour) so it is cheap
/// and unit-testable.
///
/// Important behaviours:
///  - The scan box is aligned to WORLD +Z (the race axis), not the yawed facing, so hard
///    swerves never skew the corridor read.
///  - The box is centered on the TRACK CENTRE and spans the full track width, so a runner
///    near an edge still senses obstacles across the whole lane (not just its own side).
///  - Live collider.bounds are read every call, so animated / kinematic obstacles are
///    handled at their current pose without any velocity estimation.
///  - The rotator stick is NOT special-cased here: for STEERING purposes every "Obstacle*"
///    is avoided (it is a solid, track-blocking body). The stick exemption applies only to
///    the RESTART decision, which lives in the motor's classifier.
///  - When even the best slot is heavily blocked (an animated bar sweeping the whole gap),
///    it returns a sub-1 speed scale so the caller can ease forward and let the gap open.
/// </summary>
public sealed class ContextSteeringSensor
{
    private readonly int slotCount;
    private readonly float minX;
    private readonly float maxX;
    private readonly float bodyRadius;
    private readonly float slotWidth;
    private readonly float trackWidth;
    private readonly float trackCenterX;

    private readonly float[] danger;
    private readonly Collider[] hitBuffer = new Collider[32];

    public ContextSteeringSensor(int slotCount, float minX, float maxX, float bodyRadius)
    {
        this.slotCount = Mathf.Max(8, slotCount);
        this.minX = minX;
        this.maxX = maxX;
        this.bodyRadius = bodyRadius;
        this.trackWidth = Mathf.Max(0.01f, maxX - minX);
        this.trackCenterX = (minX + maxX) * 0.5f;
        this.slotWidth = trackWidth / (this.slotCount - 1);
        this.danger = new float[this.slotCount];
    }

    /// <summary>
    /// Evaluate the danger field and pick a target X. Also outputs a forward speed scale.
    /// </summary>
    public float Evaluate(
        Vector3 position,
        float currentX,
        float forwardSpeed,
        in OpponentProfile p,
        float previousTargetX,
        out float speedScale)
    {
        System.Array.Clear(danger, 0, danger.Length);

        float lookAhead = Mathf.Max(1f, p.LookAheadDistance);

        // World +Z aligned box just ahead of the runner. Centred on the TRACK CENTRE (not
        // the runner's X) and spanning the full width, so edge runners still see the whole
        // lane and never steer into an obstacle sitting on the far side.
        Vector3 boxCenter = new Vector3(
            trackCenterX,
            position.y + 1.2f,
            position.z + lookAhead * 0.5f
        );
        Vector3 halfExtents = new Vector3(
            trackWidth * 0.5f + bodyRadius,
            1.3f,
            lookAhead * 0.5f
        );

        int count = Physics.OverlapBoxNonAlloc(
            boxCenter,
            halfExtents,
            hitBuffer,
            Quaternion.identity,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        // Truncation guard: if the buffer filled we still process what we got (never index OOB).
        count = Mathf.Min(count, hitBuffer.Length);

        for (int i = 0; i < count; i++)
        {
            Collider col = hitBuffer[i];
            if (col == null)
                continue;

            Transform t = col.transform;

            // Skip the ground plane and anything that is not an obstacle. Racers are
            // avoided by the caller's separation term, not the obstacle danger field.
            if (t.CompareTag("ground"))
                continue;
            if (!HasObstacleAncestor(t))
                continue;

            Bounds b = col.bounds;
            float relativeZ = b.min.z - position.z;

            // Ignore obstacles fully behind us or beyond the look-ahead horizon.
            if (relativeZ > lookAhead)
                continue;
            if (b.max.z < position.z)
                continue;

            // Closer in Z => more urgent. 1 at contact, fading to 0 at the horizon.
            float zWeight = 1f - Mathf.Clamp01(relativeZ / lookAhead);

            float clearance = bodyRadius + p.SafetyMargin + p.DynamicPadding;
            PaintDanger(b.min.x - clearance, b.max.x + clearance, zWeight);
        }

        // Score each slot: prefer clear lanes, near the current X, near the last target.
        int bestSlot = 0;
        float bestScore = float.NegativeInfinity;

        for (int s = 0; s < slotCount; s++)
        {
            float slotX = SlotToWorld(s);
            float d = Mathf.Clamp01(danger[s]);

            float interest =
                1f
                - 0.15f * (Mathf.Abs(slotX - currentX) / trackWidth)       // smoothness
                - 0.05f * (Mathf.Abs(slotX - previousTargetX) / trackWidth); // hysteresis

            float score = interest * (1f - d);

            if (score > bestScore)
            {
                bestScore = score;
                bestSlot = s;
            }
        }

        float target = SlotToWorld(bestSlot);

        // Timing brake: if the best available slot is still heavily blocked, ease forward
        // speed so a moving gap has time to open instead of forcing a crash.
        float bestDanger = Mathf.Clamp01(danger[bestSlot]);
        float brakeT = Mathf.Clamp01(
            (bestDanger - p.BrakeDangerThreshold) / Mathf.Max(0.01f, 1f - p.BrakeDangerThreshold));
        speedScale = Mathf.Clamp(Mathf.Lerp(1f, p.MinSpeedScale, brakeT), p.MinSpeedScale, 1f);

        return target;
    }

    /// <summary>Danger [0,1] at a world X (used to re-validate biased targets).</summary>
    public float DangerAt(float worldX)
    {
        return danger[WorldToSlot(worldX)];
    }

    private void PaintDanger(float loX, float hiX, float weight)
    {
        int lo = WorldToSlot(loX);
        int hi = WorldToSlot(hiX);

        for (int s = lo; s <= hi; s++)
            danger[s] = Mathf.Max(danger[s], weight);
    }

    private int WorldToSlot(float x)
    {
        int s = Mathf.RoundToInt((x - minX) / slotWidth);
        return Mathf.Clamp(s, 0, slotCount - 1);
    }

    private float SlotToWorld(int slot)
    {
        return minX + slot * slotWidth;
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

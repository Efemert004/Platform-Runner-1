/// <summary>
/// The per-step steering command handed from a controller to the shared motor.
/// The player produces it from mouse drag; the AI produces it from context steering.
/// </summary>
public readonly struct SteeringDecision
{
    /// <summary>Whether lateral movement should be applied this step (analog of "is dragging").</summary>
    public readonly bool Active;

    /// <summary>Desired world-space X target (the motor clamps it to the track bounds).</summary>
    public readonly float TargetX;

    /// <summary>
    /// Multiplier on forward speed in [0,1]. 1 = full speed (default / player).
    /// The AI eases this below 1 to "time" a moving gap it cannot out-swerve.
    /// </summary>
    public readonly float SpeedScale;

    public SteeringDecision(bool active, float targetX, float speedScale)
    {
        Active = active;
        TargetX = targetX;
        SpeedScale = speedScale;
    }
}

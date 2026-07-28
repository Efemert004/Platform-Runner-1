using System;
using UnityEngine;

/// <summary>
/// Contract every racer (the player and all AI opponents) fulfils so that the
/// upcoming Singleton RaceManager can rank runners by forward progress and react
/// to their lifecycle events without depending on any concrete controller type.
/// </summary>
public interface IRacer
{
    /// <summary>Forward progress along the +Z race axis (world position.z).</summary>
    float ForwardProgress { get; }

    /// <summary>True for the human-controlled racer, false for AI opponents.</summary>
    bool IsPlayer { get; }

    /// <summary>The racer's transform (for distance / camera / UI queries).</summary>
    Transform RacerTransform { get; }

    /// <summary>Fired the instant a restart-worthy obstacle is hit.</summary>
    event Action<IRacer> Crashed;

    /// <summary>Fired once this racer has finished respawning at its own start pose.</summary>
    event Action<IRacer> Restarted;

    /// <summary>Fired when this racer crosses the finish line.</summary>
    event Action<IRacer> Finished;
}

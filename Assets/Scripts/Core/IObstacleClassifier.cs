using UnityEngine;

/// <summary>
/// How a racer should respond to a physical contact.
/// </summary>
public enum ObstacleResponse
{
    /// <summary>Not an obstacle (another racer, ground, decor) - ignore.</summary>
    None,

    /// <summary>An obstacle that must NOT restart the racer (the rotator stick) - just bump through it.</summary>
    Push,

    /// <summary>An obstacle that restarts the racer to its start pose.</summary>
    Restart
}

/// <summary>
/// Decides, for a given collided transform, whether it should restart the racer,
/// merely push it, or be ignored. Kept as an abstraction so the rule is injectable
/// and testable (DIP), and so new obstacle behaviours never require touching the motor.
/// </summary>
public interface IObstacleClassifier
{
    ObstacleResponse Classify(Transform hit);
}

/// <summary>
/// Name-prefix classifier (consistent with the existing name-based detection).
/// It resolves the TOP-MOST "Obstacle*" ancestor of the hit collider - obstacle
/// prefabs have child colliders named "arm", "Cylinder", "Cube", etc., so testing
/// the directly-hit node would misfire; the owning obstacle root is what matters.
///
/// Open/Closed: push/restart behaviour is pure data (serialized prefix arrays), so
/// exempting a future obstacle needs no code change - only an inspector edit.
///   Player:   restart={"Obstacle"}                 push={}              -> restarts on everything, incl. the stick.
///   Opponent: restart={"Obstacle"}                 push={"Obstacle101"} -> restarts on all but the rotator stick.
/// </summary>
public sealed class NamePrefixObstacleClassifier : IObstacleClassifier
{
    private const string ObstaclePrefix = "Obstacle";

    private readonly string[] restartPrefixes;
    private readonly string[] pushPrefixes;

    public NamePrefixObstacleClassifier(string[] restartPrefixes, string[] pushPrefixes)
    {
        this.restartPrefixes = restartPrefixes ?? System.Array.Empty<string>();
        this.pushPrefixes = pushPrefixes ?? System.Array.Empty<string>();
    }

    public ObstacleResponse Classify(Transform hit)
    {
        // A multipart obstacle can override the root rule on the exact collider part.
        // Obstacle1004 uses this for Restart hub + Push sticks.
        ObstacleResponseMarker partMarker =
            hit.GetComponentInParent<ObstacleResponseMarker>();

        if (partMarker != null)
            return partMarker.Response;

        // Walk the whole parent chain and remember the HIGHEST ancestor whose name
        // starts with "Obstacle" - that is the obstacle's root GameObject.
        Transform obstacleRoot = null;
        Transform current = hit;

        while (current != null)
        {
            if (current.name.StartsWith(ObstaclePrefix))
                obstacleRoot = current;

            current = current.parent;
        }

        if (obstacleRoot == null)
            return ObstacleResponse.None;

        string rootName = obstacleRoot.name;

        // Push wins over restart so the rotator-stick exemption is honoured.
        for (int i = 0; i < pushPrefixes.Length; i++)
            if (rootName.StartsWith(pushPrefixes[i]))
                return ObstacleResponse.Push;

        for (int i = 0; i < restartPrefixes.Length; i++)
            if (rootName.StartsWith(restartPrefixes[i]))
                return ObstacleResponse.Restart;

        return ObstacleResponse.None;
    }
}

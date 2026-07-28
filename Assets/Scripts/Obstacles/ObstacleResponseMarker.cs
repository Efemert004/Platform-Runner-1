using UnityEngine;

/// <summary>
/// Overrides the owning obstacle's default collision response for one collider part.
/// A rotator can therefore restart racers at its hub while its sticks only push them.
/// </summary>
[DisallowMultipleComponent]
public sealed class ObstacleResponseMarker : MonoBehaviour
{
    [SerializeField] private ObstacleResponse response = ObstacleResponse.Restart;

    public ObstacleResponse Response => response;

    public void Configure(ObstacleResponse configuredResponse)
    {
        response = configuredResponse;
    }
}

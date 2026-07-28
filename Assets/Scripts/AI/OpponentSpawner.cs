using UnityEngine;

/// <summary>
/// Spawns the opponent field from a single prefab (the same Characters@Running model).
/// Opponents are lined up on the SAME start line as the player: the spawner anchors to the
/// player's position (auto-found, or an explicit reference) and spreads the 10 opponents
/// across the track width at the player's Y/Z, leaving the player's own X free.
/// Each opponent captures its OWN start pose in RunnerMotor.Awake, so its restart is fully
/// independent - this spawner just places, tags and profiles them.
/// </summary>
public class OpponentSpawner : MonoBehaviour
{
    [Header("Prefab (Characters@Running variant with AIController)")]
    [SerializeField] private GameObject opponentPrefab;

    [Header("Start line")]
    [Tooltip("Optional. If set, opponents line up at this transform's position. " +
             "If left empty, the player (Characters component) is found automatically.")]
    [SerializeField] private Transform startReference;
    [Tooltip("Fallback start position used only if no player / reference is found.")]
    [SerializeField] private Vector3 fallbackStart = new Vector3(0f, 0.01f, -7f);
    [Tooltip("Optional per-index backward stagger (metres in -Z) to form a grid instead of a single line. 0 = one line.")]
    [SerializeField] private float rowStagger = 0f;
    [Tooltip("Raises the opponent root so its scaled capsule starts just above the platform instead of intersecting it.")]
    [SerializeField] private float spawnYOffset = 0f;
    [Tooltip("Compensates for the opponent visual/collider centre being 2.17 metres in front of its physics root.")]
    [SerializeField] private float spawnZOffset = -2.17f;

    [Header("Field")]
    [SerializeField] private int opponentCount = 10;
    [SerializeField] private float laneMin = -7.5f;
    [SerializeField] private float laneMax = 7.5f;
    [Tooltip("Keep opponents at least this far (in X) from the player's lane.")]
    [SerializeField] private float playerClearance = 0.8f;
    [SerializeField] private int masterSeed = 12345;
    [SerializeField] private string opponentTag = "opponent";

    private void Start()
    {
        if (opponentPrefab == null)
        {
            Debug.LogError("OpponentSpawner: opponentPrefab is not assigned.");
            return;
        }

        Vector3 startLine = ResolveStartLine(out float playerX);

        for (int i = 0; i < opponentCount; i++)
        {
            float x = ComputeStartX(i, opponentCount, playerX);
            float z = startLine.z + spawnZOffset - rowStagger * i;
            Vector3 spawnPosition = new Vector3(
                x,
                startLine.y + spawnYOffset,
                z);

            GameObject go = Instantiate(
                opponentPrefab,
                spawnPosition,
                opponentPrefab.transform.rotation);
            go.name = $"Opponent_{i:00}";

            if (!string.IsNullOrEmpty(opponentTag))
                go.tag = opponentTag;

            AIController ai = go.GetComponent<AIController>();
            if (ai == null)
            {
                // The prefab must already be the AI variant. Surface the misconfiguration
                // instead of silently AddComponent-ing a second RunnerMotor onto one body.
                Debug.LogError(
                    $"OpponentSpawner: prefab '{opponentPrefab.name}' has no AIController; skipping this instance.",
                    go);
                Destroy(go);
                continue;
            }

            // Awake has already run (Instantiate is synchronous); Configure re-inits the
            // brain with the real profile, and Start (which registers with RaceManager)
            // runs later this frame, after Configure.
            ai.Configure(OpponentProfile.Generate(i, opponentCount, masterSeed));
        }
    }

    // Anchor to the player so opponents share the player's exact start line.
    private Vector3 ResolveStartLine(out float playerX)
    {
        Transform anchor = startReference;

        if (anchor == null)
        {
            Characters player = FindFirstObjectByType<Characters>();
            if (player != null)
                anchor = player.transform;
        }

        if (anchor != null)
        {
            playerX = anchor.position.x;
            return anchor.position;
        }

        playerX = fallbackStart.x;
        return fallbackStart;
    }

    // Even spread across the track, pushed off the player's lane so nobody spawns on top of them.
    private float ComputeStartX(int index, int count, float playerX)
    {
        float t = count <= 1 ? 0.5f : index / (float)(count - 1);
        float x = Mathf.Lerp(laneMin, laneMax, t);

        // Nudge out of the player's clearance band.
        if (Mathf.Abs(x - playerX) < playerClearance)
            x += (x >= playerX) ? playerClearance : -playerClearance;

        return Mathf.Clamp(x, laneMin, laneMax);
    }
}

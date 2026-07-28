using UnityEngine;

/// <summary>
/// Keeps HUD elements hidden until the race starts (tap-to-start), then reveals them.
/// Put this on an always-active object (e.g. the RaceManager) and list the objects to reveal.
///
/// For a target that carries a Canvas (like the FAIL counter) it toggles Canvas.enabled
/// rather than the GameObject, so the object stays active — any GameObject.Find lookups
/// and serialized references to its children keep working while it is merely invisible.
/// </summary>
public class RevealOnRaceStart : MonoBehaviour
{
    [Tooltip("HUD objects to hide until the first tap, then show.")]
    [SerializeField] private GameObject[] revealTargets;

    private RaceManager raceManager;

    private void Awake()
    {
        // Hide immediately, before the first frame is drawn.
        SetVisible(false);
    }

    private void Start()
    {
        raceManager = RaceManager.Instance;

        if (raceManager == null || raceManager.HasStarted)
        {
            // No gate available (or already started) — just show.
            SetVisible(true);
            return;
        }

        raceManager.Started += HandleStarted;
    }

    private void OnDestroy()
    {
        if (raceManager != null)
            raceManager.Started -= HandleStarted;
    }

    private void HandleStarted() => SetVisible(true);

    private void SetVisible(bool visible)
    {
        if (revealTargets == null)
            return;

        for (int i = 0; i < revealTargets.Length; i++)
        {
            GameObject target = revealTargets[i];
            if (target == null)
                continue;

            Canvas canvas = target.GetComponent<Canvas>();
            if (canvas != null)
                canvas.enabled = visible;   // keep object active, just show/hide
            else
                target.SetActive(visible);
        }
    }
}

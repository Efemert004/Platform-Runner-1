using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Header("Opening camera move")]
    [SerializeField] private bool playOpeningMove = true;
    [SerializeField] private Vector3 openingStartPosition =
        new Vector3(0f, 12.88f, -101.14f);
    [SerializeField] private Vector3 normalCameraPositionAtStart =
        new Vector3(0f, 8.48f, -86.83f);
    [SerializeField, Min(0.01f)] private float openingMoveDuration = 1f;

    [Header("Follow")]
    [SerializeField] private float followSmoothTime = 0.45f;

    private Vector3 offset;
    private Vector3 currentVelocity;
    private float openingMoveElapsed;
    private bool isPlayingOpeningMove;
    private bool hasStarted;

    private void Start()
    {
        if (target == null)
            return;

        // The first screenshot is the normal follow framing at the player's START pose.
        // Store it as an offset so the end point keeps following the player while they run.
        offset = normalCameraPositionAtStart - target.position;

        if (!playOpeningMove)
        {
            transform.position = target.position + offset;
            hasStarted = true;
            return;
        }

        // Hold the wide opening framing until the race starts (tap-to-start), then zoom in.
        transform.position = openingStartPosition;

        if (RaceManager.Instance == null || RaceManager.Instance.HasStarted)
            BeginOpeningMove();
        else
            RaceManager.Instance.Started += HandleRaceStarted;
    }

    private void OnDestroy()
    {
        if (RaceManager.Instance != null)
            RaceManager.Instance.Started -= HandleRaceStarted;
    }

    private void HandleRaceStarted() => BeginOpeningMove();

    private void BeginOpeningMove()
    {
        openingMoveElapsed = 0f;
        isPlayingOpeningMove = true;
        hasStarted = true;
        currentVelocity = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        // Before the tap: hold the wide opening shot, no zoom, no follow.
        if (!hasStarted)
        {
            transform.position = openingStartPosition;
            return;
        }

        if (isPlayingOpeningMove)
        {
            openingMoveElapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                openingMoveElapsed / openingMoveDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            // The destination moves with the runner, preventing a jump when normal
            // following takes over at the end of the opening shot.
            Vector3 movingEndPosition = target.position + offset;
            transform.position = Vector3.Lerp(
                openingStartPosition,
                movingEndPosition,
                easedProgress);

            if (progress >= 1f)
            {
                isPlayingOpeningMove = false;
                currentVelocity = Vector3.zero;
            }

            return;
        }

        Vector3 desiredPosition = target.position + offset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref currentVelocity,
            followSmoothTime
        );
    }
}

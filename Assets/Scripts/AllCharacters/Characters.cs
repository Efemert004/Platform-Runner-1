using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// The human player. All movement/physics/respawn now lives in the shared RunnerMotor;
/// this class only turns mouse press+drag into a steering target and owns the player-only
/// FAIL counter. Behaviour is identical to the original monolithic controller.
///
/// The player uses the DEFAULT obstacle rule (restart on every "Obstacle*", including the
/// rotator stick Obstacle101) because pushPrefixes is left empty in the inspector/prefab.
/// </summary>
public class Characters : RunnerMotor
{
    private static readonly int HorizontalAnimationHash =
        Animator.StringToHash("Horizontal");

    [Header("Player input")]
    [SerializeField] private float dragSensitivity = 0.02f;

    [Header("Player UI")]
    [SerializeField] private TMP_Text failCounterText;

    private int failCounter = 0;
    private bool isDragging;
    private float previousPointerX;
    private float pointerTargetX;
    private bool ownsFailCounter;
    private Animator playerAnimator;

    public override bool IsPlayer => true;

    protected override void OnMotorAwake()
    {
        pointerTargetX = CurrentX;
        playerAnimator = GetComponentInChildren<Animator>();

        // Only the human player owns the shared FAIL label. Characters only ever lives on
        // the player (opponents use AIController), so IsPlayer is reliable and does not
        // depend on the scene tag being set exactly to "player".
        ownsFailCounter = IsPlayer;
        if (!ownsFailCounter)
            return;

        if (failCounterText == null)
        {
            // GameObject.Find ignores INACTIVE objects, and the FAIL counter is inactive
            // until the race starts (tap-to-start), so search including inactive objects.
            TMP_Text[] allTexts =
                FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i].gameObject.name == "FailCounterText")
                {
                    failCounterText = allTexts[i];
                    break;
                }
            }
        }

        UpdateFailCounterText();
    }

    private void OnEnable()
    {
        // Event-driven UI: the FAIL counter reacts to our own crash event instead of
        // being mutated inside the movement/respawn code.
        Crashed += HandleCrashed;
    }

    private void OnDisable()
    {
        Crashed -= HandleCrashed;
    }

    private void Update()
    {
        if (IsRespawning)
        {
            isDragging = false;
            UpdateDirectionalAnimation(0f);
            return;
        }

        if (Pointer.current == null)
        {
            UpdateDirectionalAnimation(0f);
            return;
        }

        Pointer pointer = Pointer.current;
        var press = pointer.press;

        if (press.wasPressedThisFrame)
        {
            isDragging = true;
            previousPointerX =
                pointer.position.ReadValue().x;
            pointerTargetX = CurrentX;
        }

        if (press.isPressed)
        {
            float currentPointerX =
                pointer.position.ReadValue().x;

            // Use only the finger/mouse movement since the previous rendered frame.
            // An absolute target captured on mouse-down would behave like a spring:
            // when a platform pushed the racer, holding the pointer still pulled the
            // racer back to the old X and silently cancelled the platform force.
            float draggedPixels =
                currentPointerX - previousPointerX;
            pointerTargetX = Mathf.Clamp(
                CurrentX + draggedPixels * dragSensitivity,
                MinimumX,
                MaximumX
            );
            previousPointerX = currentPointerX;
        }

        if (press.wasReleasedThisFrame)
        {
            isDragging = false;
            pointerTargetX = CurrentX;
        }

        float horizontalAnimation = isDragging
            ? Mathf.Clamp(pointerTargetX - CurrentX, -1f, 1f)
            : 0f;

        UpdateDirectionalAnimation(horizontalAnimation);
    }

    // Only steer while dragging, so X holds when idle - preserving the original feel.
    protected override SteeringDecision GetSteering(float deltaTime)
    {
        return new SteeringDecision(isDragging, pointerTargetX, 1f);
    }

    protected override void OnRespawnPositionReset()
    {
        isDragging = false;
        pointerTargetX = StartPosition.x;
        UpdateDirectionalAnimation(0f);
    }

    private void UpdateDirectionalAnimation(float horizontal)
    {
        if (playerAnimator == null)
            return;

        playerAnimator.SetFloat(
            HorizontalAnimationHash,
            horizontal,
            0.12f,
            Time.deltaTime);
    }

    private void HandleCrashed(IRacer racer)
    {
        if (!ownsFailCounter || !object.ReferenceEquals(racer, this))
            return;

        failCounter++;
        UpdateFailCounterText();
    }

    private void UpdateFailCounterText()
    {
        if (!ownsFailCounter)
            return;

        if (FailCounterUI.Instance != null)
            FailCounterUI.Instance.SetCount(failCounter);

        // Keep the legacy scene reference updated even though RaceManager hides it.
        if (failCounterText != null)
            failCounterText.text = $"FAIL: {failCounter}";
    }
}

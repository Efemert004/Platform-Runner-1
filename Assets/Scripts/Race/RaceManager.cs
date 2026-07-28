using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Central race authority (Singleton). Every racer registers itself here, and this is the
/// ranking hook the next task will build on: rank 1 = furthest along +Z. It also relays
/// crash/finish events so UI can subscribe in one place instead of to 11 objects.
/// It also owns the race lifecycle: the race stays frozen until the player's first tap.
/// </summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Start")]
    [Tooltip("If true, the first mouse click / screen tap starts the race.")]
    [SerializeField] private bool startOnFirstTap = true;
    [Tooltip("Optional 'tap to start' prompt to hide once the race begins (e.g. LetsTap).")]
    [SerializeField] private GameObject tapPrompt;
    [SerializeField] private GameObject FailCounter;

    private readonly List<IRacer> racers = new List<IRacer>();
    private FailCounterUI failCounterUI;
    public IReadOnlyList<IRacer> Racers => racers;

    public event Action<IRacer> RacerRegistered;
    public event Action<IRacer> RacerCrashed;
    public event Action<IRacer> RacerFinished;

    /// <summary>False until the player taps to start; RunnerMotor gates all movement on this.</summary>
    public bool HasStarted { get; private set; }

    /// <summary>Raised once, the moment the race starts (tap-to-start).</summary>
    public event Action Started;

    /// <summary>Begins the race. Idempotent: only the first call has an effect.</summary>
    public void StartRace()
    {
        if (HasStarted)
            return;

        HasStarted = true;

        if (tapPrompt != null)
            tapPrompt.SetActive(false);

        // The old scene text stays disabled; the styled card owns the visible counter.
        if (FailCounter != null)
            FailCounter.SetActive(false);

        failCounterUI?.Show();

        Started?.Invoke();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (FailCounter != null)
            FailCounter.SetActive(false);

        failCounterUI = GetComponent<FailCounterUI>();
        if (failCounterUI == null)
            failCounterUI = gameObject.AddComponent<FailCounterUI>();
    }

    private void Update()
    {
        // Race stays frozen (RunnerMotor/camera/leaderboard all gate on HasStarted)
        // until the player's first tap. No extra scene wiring required.
        if (HasStarted || !startOnFirstTap)
            return;

        if (TapDetectedThisFrame())
            StartRace();
    }

    private static bool TapDetectedThisFrame()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;

        return false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Register(IRacer racer)
    {
        if (racer == null || racers.Contains(racer))
            return;

        racers.Add(racer);
        racer.Crashed += HandleCrashed;
        racer.Finished += HandleFinished;
        RacerRegistered?.Invoke(racer);
    }

    public void Unregister(IRacer racer)
    {
        if (racer == null || !racers.Remove(racer))
            return;

        racer.Crashed -= HandleCrashed;
        racer.Finished -= HandleFinished;
    }

    /// <summary>1-based rank by forward progress (1 = leader). Ranking task builds on this.</summary>
    public int GetRank(IRacer racer)
    {
        if (racer == null)
            return -1;

        int rank = 1;
        float progress = racer.ForwardProgress;

        for (int i = 0; i < racers.Count; i++)
            if (racers[i] != racer && racers[i].ForwardProgress > progress)
                rank++;

        return rank;
    }

    public IRacer Player
    {
        get
        {
            for (int i = 0; i < racers.Count; i++)
                if (racers[i].IsPlayer)
                    return racers[i];

            return null;
        }
    }

    public int PlayerRank => GetRank(Player);

    private void HandleCrashed(IRacer racer) => RacerCrashed?.Invoke(racer);
    private void HandleFinished(IRacer racer) => RacerFinished?.Invoke(racer);
}

using UnityEngine;

/// <summary>
/// Finish volume. Place a trigger collider near the end of the ground (z ~ 170). When any
/// racer enters, it fires that racer's Finished event (relayed by the RaceManager). This is
/// the missing race-completion object noted in the brief.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FinishLine : MonoBehaviour
{
    private void Reset()
    {
        // Make the attached collider a trigger by default for convenience.
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        RunnerMotor motor = other.GetComponentInParent<RunnerMotor>();
        if (motor != null)
            motor.ReportFinished();
    }
}

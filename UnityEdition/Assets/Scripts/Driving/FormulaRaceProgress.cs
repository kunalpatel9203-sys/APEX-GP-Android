using UnityEngine;

/// <summary>
/// Detects forward crossings of the start/finish plane and tracks lap count/time.
/// This first-pass tracker uses a plane test, so the finish gate needs no trigger collider.
/// </summary>
[DisallowMultipleComponent]
public sealed class FormulaRaceProgress : MonoBehaviour
{
    [SerializeField] private Transform finishLine;
    [SerializeField, Min(1)] private int totalLaps = 5;

    private Vector3 previousPosition;
    private Vector3 gatePosition;
    private Vector3 gateNormal = Vector3.right;
    private bool initialized;
    private float lapStartTime;
    private float lastLapTime;

    public int CurrentLap { get; private set; }
    public int TotalLaps => totalLaps;
    public float LastLapTime => lastLapTime;
    public float CurrentLapTime => CurrentLap == 0 || IsFinished ? 0f : Time.time - lapStartTime;
    public bool RaceStarted { get; private set; }
    public bool IsFinished { get; private set; }

    public void Configure(Vector3 linePosition, Vector3 lineForward, int laps)
    {
        gatePosition = linePosition;
        gateNormal = lineForward.sqrMagnitude > 0.01f ? lineForward.normalized : Vector3.right;
        totalLaps = Mathf.Max(1, laps);
        previousPosition = transform.position;
        initialized = true;
    }

    private void Awake()
    {
        if (finishLine != null)
        {
            gatePosition = finishLine.position;
            gateNormal = finishLine.right;
            previousPosition = transform.position;
            initialized = true;
        }
    }

    private void Update()
    {
        if (!initialized)
        {
            previousPosition = transform.position;
            return;
        }

        float previousSide = Vector3.Dot(previousPosition - gatePosition, gateNormal);
        float currentSide = Vector3.Dot(transform.position - gatePosition, gateNormal);

        if (!IsFinished && previousSide < 0f && currentSide >= 0f)
            RegisterLineCrossing();

        previousPosition = transform.position;
    }

    private void RegisterLineCrossing()
    {
        if (!RaceStarted)
        {
            RaceStarted = true;
            CurrentLap = 1;
            lapStartTime = Time.time;
            return;
        }

        lastLapTime = Time.time - lapStartTime;
        lapStartTime = Time.time;
        CurrentLap++;

        if (CurrentLap > totalLaps)
        {
            CurrentLap = totalLaps;
            IsFinished = true;
        }
    }
}
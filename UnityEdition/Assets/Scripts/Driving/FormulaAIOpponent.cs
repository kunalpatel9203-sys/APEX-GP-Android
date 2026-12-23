using UnityEngine;

/// <summary>
/// Simple waypoint racing opponent for the first driving sandbox.
/// Uses the same FormulaCarController as the player; tune speed targets in Inspector.
/// </summary>
[DisallowMultipleComponent]
public sealed class FormulaAIOpponent : MonoBehaviour
{
    [SerializeField] private FormulaCarController car;
    [SerializeField, Min(0f)] private float straightLineTargetKph = 205f;
    [SerializeField, Min(0f)] private float minimumCornerSpeedKph = 92f;
    [SerializeField, Min(1f)] private float waypointReachDistance = 13f;
    [SerializeField, Min(1)] private int lookAheadWaypoints = 3;
    [SerializeField, Range(0.1f, 2f)] private float steeringGain = 0.9f;
    [SerializeField, Min(0f)] private float brakingMarginKph = 9f;

    private Vector3[] path;
    private int waypointIndex;

    public void Configure(FormulaCarController controller, Vector3[] racingLine, int startIndex)
    {
        car = controller;
        path = racingLine;
        waypointIndex = path == null || path.Length == 0 ? 0 : (startIndex % path.Length + path.Length) % path.Length;
    }

    private void Update()
    {
        if (car == null || path == null || path.Length < 4) return;

        Vector3 currentWaypoint = path[waypointIndex];
        currentWaypoint.y = transform.position.y;
        if (Vector3.Distance(transform.position, currentWaypoint) < waypointReachDistance)
            waypointIndex = (waypointIndex + 1) % path.Length;

        int targetIndex = (waypointIndex + lookAheadWaypoints) % path.Length;
        int nextIndex = (targetIndex + 2) % path.Length;
        Vector3 target = path[targetIndex];
        Vector3 localTarget = transform.InverseTransformPoint(target);
        float steer = Mathf.Clamp((localTarget.x / Mathf.Max(4f, Mathf.Abs(localTarget.z))) * steeringGain, -1f, 1f);
        car.SetSteering(steer);

        Vector3 toTarget = (target - transform.position).normalized;
        Vector3 toNext = (path[nextIndex] - target).normalized;
        float cornerAngle = Vector3.Angle(toTarget, toNext);
        float targetSpeed = Mathf.Lerp(straightLineTargetKph, minimumCornerSpeedKph, Mathf.InverseLerp(8f, 82f, cornerAngle));
        float speed = car.SpeedKph;
        float throttle = speed < targetSpeed - 5f ? Mathf.Clamp01((targetSpeed - speed) / 45f + 0.25f) : 0f;
        float brake = speed > targetSpeed + brakingMarginKph ? Mathf.Clamp01((speed - targetSpeed) / 55f) : 0f;
        car.SetThrottle(throttle);
        car.SetBrake(brake);
    }

    private void OnDisable()
    {
        if (car == null) return;
        car.SetThrottle(0f);
        car.SetBrake(0f);
        car.SetSteering(0f);
    }
}
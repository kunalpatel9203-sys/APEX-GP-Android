using UnityEngine;

/// <summary>
/// Waypoint AI with speed planning and basic side-by-side avoidance/overtaking.
/// It uses overlap checks against other formula cars; this is a first-pass
/// racing behaviour model and still needs play-testing/tuning in Unity.
/// </summary>
[DisallowMultipleComponent]
public sealed class FormulaAIOpponent : MonoBehaviour
{
    [SerializeField] private FormulaCarController car;
    [SerializeField, Min(0f)] private float straightLineTargetKph = 205f;
    [SerializeField, Min(0f)] private float minimumCornerSpeedKph = 92f;
    [SerializeField, Min(1f)] private float waypointReachDistance = 5.5f;
    [SerializeField, Min(1)] private int lookAheadWaypoints = 3;
    [SerializeField, Range(0.1f, 2f)] private float steeringGain = 0.9f;
    [SerializeField, Min(0f)] private float brakingMarginKph = 9f;
    [Header("Overtaking")]
    [SerializeField, Min(1f)] private float detectionRadius = 12f;
    [SerializeField, Min(0.5f)] private float sideStep = 2.2f;
    [SerializeField, Min(0f)] private float avoidanceStrength = 1.2f;

    private Vector3[] path;
    private int waypointIndex;
    private float preferredPassingSide;

    public void Configure(FormulaCarController controller, Vector3[] racingLine, int startIndex)
    {
        car = controller;
        path = racingLine;
        waypointIndex = path == null || path.Length == 0 ? 0 : (startIndex % path.Length + path.Length) % path.Length;
        preferredPassingSide = (GetInstanceID() & 1) == 0 ? -1f : 1f;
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
        Vector3 pathDirection = (path[(targetIndex + 1) % path.Length] - path[targetIndex]).normalized;
        target += CalculatePassingOffset(pathDirection);

        Vector3 localTarget = transform.InverseTransformPoint(target);
        float steer = Mathf.Clamp((localTarget.x / Mathf.Max(4f, Mathf.Abs(localTarget.z))) * steeringGain, -1f, 1f);
        car.SetSteering(steer);

        Vector3 toTarget = (path[targetIndex] - transform.position).normalized;
        Vector3 toNext = (path[nextIndex] - path[targetIndex]).normalized;
        float cornerAngle = Vector3.Angle(toTarget, toNext);
        float targetSpeed = Mathf.Lerp(straightLineTargetKph, minimumCornerSpeedKph, Mathf.InverseLerp(8f, 82f, cornerAngle));
        float speed = car.SpeedKph;
        float throttle = speed < targetSpeed - 5f ? Mathf.Clamp01((targetSpeed - speed) / 45f + 0.25f) : 0f;
        float brake = speed > targetSpeed + brakingMarginKph ? Mathf.Clamp01((speed - targetSpeed) / 55f) : 0f;
        car.SetThrottle(throttle);
        car.SetBrake(brake);
    }

    private Vector3 CalculatePassingOffset(Vector3 pathDirection)
    {
        Collider[] nearby = Physics.OverlapSphere(transform.position + transform.forward * 4f, detectionRadius);
        float chosenSide = 0f;
        float closestAhead = float.MaxValue;
        Vector3 origin = transform.position;

        foreach (Collider candidate in nearby)
        {
            if (candidate == null || candidate.transform.root == transform.root) continue;
            FormulaCarController other = candidate.GetComponentInParent<FormulaCarController>();
            if (other == null) continue;

            Vector3 delta = other.transform.position - origin;
            float ahead = Vector3.Dot(delta, transform.forward);
            float lateral = Vector3.Dot(delta, transform.right);
            if (ahead < 0f || ahead > detectionRadius * 1.5f || Mathf.Abs(lateral) > 4.5f) continue;
            if (ahead < closestAhead)
            {
                closestAhead = ahead;
                chosenSide = Mathf.Abs(lateral) > 0.8f ? -Mathf.Sign(lateral) : preferredPassingSide;
            }
        }

        if (chosenSide == 0f) return Vector3.zero;
        Vector3 lateralDirection = Vector3.Cross(Vector3.up, pathDirection).normalized;
        return lateralDirection * chosenSide * sideStep * avoidanceStrength;
    }

    private void OnDisable()
    {
        if (car == null) return;
        car.SetThrottle(0f);
        car.SetBrake(0f);
        car.SetSteering(0f);
    }
}
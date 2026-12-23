using UnityEngine;

/// <summary>
/// First APEX GP Unity driving prototype.
/// Requires four WheelCollider references and matching wheel visual transforms.
/// Tune values per car; this is a starting point, not a finished simulator.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class FormulaCarController : MonoBehaviour
{
    [Header("Wheel colliders")]
    [SerializeField] private WheelCollider frontLeft;
    [SerializeField] private WheelCollider frontRight;
    [SerializeField] private WheelCollider rearLeft;
    [SerializeField] private WheelCollider rearRight;

    [Header("Wheel visuals")]
    [SerializeField] private Transform frontLeftVisual;
    [SerializeField] private Transform frontRightVisual;
    [SerializeField] private Transform rearLeftVisual;
    [SerializeField] private Transform rearRightVisual;

    [Header("Driving")]
    [SerializeField, Min(0f)] private float maxMotorTorque = 900f;
    [SerializeField, Min(0f)] private float maxBrakeTorque = 2600f;
    [SerializeField, Range(10f, 40f)] private float maxSteerAngle = 24f;
    [SerializeField, Min(0f)] private float highSpeedSteerReduction = 0.55f;
    [SerializeField, Min(0f)] private float downforce = 28f;
    [SerializeField, Min(0f)] private float lateralGripAssist = 3.5f;
    [SerializeField, Min(0f)] private float antiRollForce = 6500f;

    [Header("Balance")]
    [SerializeField, Range(0f, 1f)] private float brakeBalanceFront = 0.58f;
    [SerializeField, Range(0f, 1f)] private float driveToRear = 1f;

    private Rigidbody body;
    private float throttleInput;
    private float brakeInput;
    private float steerInput;

    public float SpeedKph => body == null ? 0f : body.velocity.magnitude * 3.6f;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.mass = Mathf.Max(body.mass, 780f);
        body.centerOfMass = new Vector3(0f, -0.32f, 0.05f);
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    /// <summary>Connect mobile UI buttons/joystick to these three methods.</summary>
    public void SetThrottle(float value) => throttleInput = Mathf.Clamp01(value);
    public void SetBrake(float value) => brakeInput = Mathf.Clamp01(value);
    public void SetSteering(float value) => steerInput = Mathf.Clamp(value, -1f, 1f);

    private void FixedUpdate()
    {
        if (!WheelsReady()) return;

        float speedFactor = Mathf.Clamp01(body.velocity.magnitude / 65f);
        float steeringLimit = maxSteerAngle * (1f - highSpeedSteerReduction * speedFactor);
        float steering = steerInput * steeringLimit;
        frontLeft.steerAngle = steering;
        frontRight.steerAngle = steering;

        float torque = throttleInput * maxMotorTorque;
        rearLeft.motorTorque = torque * driveToRear;
        rearRight.motorTorque = torque * driveToRear;
        frontLeft.motorTorque = torque * (1f - driveToRear);
        frontRight.motorTorque = torque * (1f - driveToRear);

        float totalBrake = brakeInput * maxBrakeTorque;
        frontLeft.brakeTorque = totalBrake * brakeBalanceFront;
        frontRight.brakeTorque = totalBrake * brakeBalanceFront;
        rearLeft.brakeTorque = totalBrake * (1f - brakeBalanceFront);
        rearRight.brakeTorque = totalBrake * (1f - brakeBalanceFront);

        body.AddForce(-transform.up * downforce * body.velocity.sqrMagnitude, ForceMode.Force);

        // Mild low-speed lateral damping helps the first prototype remain controllable.
        Vector3 localVelocity = transform.InverseTransformDirection(body.velocity);
        Vector3 gripForce = -transform.right * localVelocity.x * lateralGripAssist * body.mass;
        body.AddForce(gripForce, ForceMode.Force);

        ApplyAntiRoll(frontLeft, frontRight);
        ApplyAntiRoll(rearLeft, rearRight);
        UpdateWheel(frontLeft, frontLeftVisual);
        UpdateWheel(frontRight, frontRightVisual);
        UpdateWheel(rearLeft, rearLeftVisual);
        UpdateWheel(rearRight, rearRightVisual);
    }

    private bool WheelsReady() =>
        frontLeft != null && frontRight != null && rearLeft != null && rearRight != null;

    private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
    {
        float leftTravel = SuspensionTravel(left);
        float rightTravel = SuspensionTravel(right);
        float force = (leftTravel - rightTravel) * antiRollForce;
        if (left.GetGroundHit(out WheelHit leftHit))
            body.AddForceAtPosition(left.transform.up * -force, leftHit.point);
        if (right.GetGroundHit(out WheelHit rightHit))
            body.AddForceAtPosition(right.transform.up * force, rightHit.point);
    }

    private static float SuspensionTravel(WheelCollider wheel)
    {
        if (!wheel.GetGroundHit(out WheelHit hit)) return 1f;
        Vector3 local = wheel.transform.InverseTransformPoint(hit.point);
        return (-local.y - wheel.radius) / Mathf.Max(wheel.suspensionDistance, 0.001f);
    }

    private static void UpdateWheel(WheelCollider collider, Transform visual)
    {
        if (visual == null) return;
        collider.GetWorldPose(out Vector3 position, out Quaternion rotation);
        visual.SetPositionAndRotation(position, rotation);
    }

    private void OnDisable()
    {
        throttleInput = 0f;
        brakeInput = 0f;
        steerInput = 0f;
    }
}

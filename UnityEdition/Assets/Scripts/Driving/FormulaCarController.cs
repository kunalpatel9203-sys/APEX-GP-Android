using UnityEngine;

/// <summary>
/// APEX GP formula-car driving core. Uses WheelColliders, slip-aware assists,
/// a simple automatic gearbox, tyre wear/temperature and aerodynamic load.
/// This is a tuning prototype: validate and tune it in the Unity physics scene.
/// Vehicle forward is local +Z.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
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

    [Header("Power unit")]
    [SerializeField, Min(100f)] private float peakMotorTorque = 1150f;
    [SerializeField, Min(1000f)] private float engineRedlineRpm = 15000f;
    [SerializeField, Min(500f)] private float engineIdleRpm = 4500f;
    [SerializeField, Min(0f)] private float finalDrive = 3.8f;
    [SerializeField] private float[] gearRatios = { 3.1f, 2.35f, 1.88f, 1.56f, 1.34f, 1.18f, 1.05f, 0.94f };
    [SerializeField, Range(0f, 1f)] private float driveToRear = 1f;
    [SerializeField, Min(0f)] private float engineBraking = 180f;
    [SerializeField] private bool automaticGearbox = true;

    [Header("Steering and chassis")]
    [SerializeField, Range(5f, 35f)] private float lowSpeedSteerAngle = 25f;
    [SerializeField, Range(2f, 25f)] private float highSpeedSteerAngle = 7.5f;
    [SerializeField, Min(0f)] private float steeringResponse = 8f;
    [SerializeField, Range(0.7f, 2.2f)] private float steeringCurveExponent = 1.35f;
    [SerializeField, Range(0f, 0.6f)] private float highSpeedSteeringReduction = 0.22f;
    [SerializeField, Min(0f)] private float frontAntiRollForce = 7600f;
    [SerializeField, Min(0f)] private float rearAntiRollForce = 6800f;
    [SerializeField] private Vector3 centerOfMass = new Vector3(0f, -0.38f, 0.08f);
    [SerializeField, Min(0f)] private float pitchDamping = 1.8f;
    [SerializeField, Min(0f)] private float rollDamping = 2.4f;
    [SerializeField, Min(0f)] private float yawDamping = 0.35f;
    [SerializeField, Range(0f, 0.12f)] private float brakeLoadTransfer = 0.045f;
    [SerializeField, Range(0.48f, 0.72f)] private float maximumDynamicFrontBrakeBias = 0.66f;

    [Header("Brakes and assists")]
    [SerializeField, Min(0f)] private float maxBrakeTorque = 3600f;
    [SerializeField, Range(0f, 1f)] private float brakeBalanceFront = 0.57f;
    [SerializeField, Range(0f, 1f)] private float tractionControl = 0.35f;
    [SerializeField, Range(0f, 1f)] private float absStrength = 0.55f;
    [SerializeField, Min(0f)] private float engineCutAtSlip = 0.42f;

    [Header("Aerodynamics")]
    [SerializeField, Min(0f)] private float downforceCoefficient = 2.4f;
    [SerializeField, Min(0f)] private float aerodynamicDrag = 0.42f;
    [SerializeField, Min(0f)] private float lateralStability = 0.12f;

    [Header("Tyres")]
    [SerializeField, Range(0.5f, 2f)] private float baseTyreGrip = 1.15f;
    [SerializeField, Range(0f, 1f)] private float tyreWearRate = 0.000012f;
    [SerializeField, Range(0f, 1f)] private float tyreCoolingRate = 0.025f;
    [SerializeField, Range(20f, 130f)] private float idealTyreTemperature = 88f;
    [SerializeField, Range(5f, 45f)] private float tyreTemperatureWindow = 24f;
    [SerializeField, Min(100f)] private float referenceWheelLoad = 1900f;
    [SerializeField, Range(0f, 0.5f)] private float tyreLoadSensitivity = 0.12f;
    [SerializeField, Range(0.75f, 1.25f)] private float frontLateralGrip = 1.0f;
    [SerializeField, Range(0.75f, 1.25f)] private float rearLateralGrip = 1.04f;
    [SerializeField, Min(0f)] private float slipHeatingRate = 10f;
    [SerializeField, Min(0f)] private float brakeHeatingRate = 0.0008f;
    [SerializeField, Range(0f, 100f)] private float ambientTyreTemperature = 25f;

    private Rigidbody body;
    private WheelCollider[] wheels;
    private WheelFrictionCurve[] baseForwardFriction;
    private WheelFrictionCurve[] baseSidewaysFriction;
    private float[] tyreWear = { 0f, 0f, 0f, 0f };
    private float[] tyreTemperature = { 70f, 70f, 70f, 70f };
    private float throttleInput;
    private float brakeInput;
    private float steerInput;
    private float filteredSteer;
    private int currentGear = 1;
    private float engineRpm = 4500f;
    private float shiftTimer;
    private bool visualsBound;
    private float engineHealth = 1f;
    private float aeroHealth = 1f;
    private float steeringDamage;
    private float damageRecoveryTimer;
    private Vector3 previousVelocity;
    private float dynamicBrakeBias = 0.57f;
    private float longitudinalDecelerationG;

    public float FrontBrakeBiasPercent => dynamicBrakeBias * 100f;
    public float LongitudinalDecelerationG => longitudinalDecelerationG;
    public float SteeringAngleDegrees => CalculateSteeringAngleDegrees();

    public float EngineHealthPercent => engineHealth * 100f;
    public float AeroHealthPercent => aeroHealth * 100f;
    public float DamagePercent => Mathf.Max(1f - engineHealth, Mathf.Max(1f - aeroHealth, steeringDamage)) * 100f;
    public float SteeringHealthPercent => (1f - steeringDamage) * 100f;

    public float SpeedKph => body == null ? 0f : body.velocity.magnitude * 3.6f;
    public int CurrentGear => currentGear;
    public float EngineRpm => engineRpm;
    public float AverageTyreWear => (tyreWear[0] + tyreWear[1] + tyreWear[2] + tyreWear[3]) * 0.25f;
    public float AverageTyreTemperature => (tyreTemperature[0] + tyreTemperature[1] + tyreTemperature[2] + tyreTemperature[3]) * 0.25f;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.mass = Mathf.Max(body.mass, 780f);
        body.centerOfMass = centerOfMass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        previousVelocity = body.velocity;
        dynamicBrakeBias = brakeBalanceFront;
        wheels = new[] { frontLeft, frontRight, rearLeft, rearRight };
        TryBindWheelVisuals();
        baseForwardFriction = new WheelFrictionCurve[4];
        baseSidewaysFriction = new WheelFrictionCurve[4];
        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] == null) continue;
            baseForwardFriction[i] = wheels[i].forwardFriction;
            baseSidewaysFriction[i] = wheels[i].sidewaysFriction;
        }
    }

    /// <summary>Runtime scene bootstrap hook; also refreshes captured tyre curves.</summary>
    public void ConfigureWheelColliders(WheelCollider fl, WheelCollider fr, WheelCollider rl, WheelCollider rr)
    {
        frontLeft = fl; frontRight = fr; rearLeft = rl; rearRight = rr;
        wheels = new[] { frontLeft, frontRight, rearLeft, rearRight };
        baseForwardFriction = new WheelFrictionCurve[4];
        baseSidewaysFriction = new WheelFrictionCurve[4];
        for (int i = 0; i < 4; i++)
        {
            if (wheels[i] == null) continue;
            baseForwardFriction[i] = wheels[i].forwardFriction;
            baseSidewaysFriction[i] = wheels[i].sidewaysFriction;
        }
    }

    // Connect mobile UI controls or a steering wheel to these methods.
    public void SetThrottle(float value) => throttleInput = Mathf.Clamp01(value);
    public void SetBrake(float value) => brakeInput = Mathf.Clamp01(value);
    public void SetSteering(float value) => steerInput = Mathf.Clamp(value, -1f, 1f);
    public void ShiftUp() => ChangeGear(Mathf.Min(CurrentGear + 1, GearCount));
    public void ShiftDown() => ChangeGear(Mathf.Max(CurrentGear - 1, 1));

    private int GearCount => gearRatios == null ? 0 : gearRatios.Length;

    private void FixedUpdate()
    {
        if (!WheelsReady()) return;
        float dt = Time.fixedDeltaTime;
        shiftTimer = Mathf.Max(0f, shiftTimer - dt);
        damageRecoveryTimer = Mathf.Max(0f, damageRecoveryTimer - dt);
        UpdateEngineAndGearbox(dt);
        UpdateSteering(dt);
        UpdateLoadTransfer(dt);
        UpdateTyres(dt);
        ApplyDriveAndBrakes();
        ApplyAerodynamics();
        ApplyChassisDamping();
        ApplyAntiRoll(frontLeft, frontRight, frontAntiRollForce);
        ApplyAntiRoll(rearLeft, rearRight, rearAntiRollForce);
        TryBindWheelVisuals();
        UpdateWheel(frontLeft, frontLeftVisual);
        UpdateWheel(frontRight, frontRightVisual);
        UpdateWheel(rearLeft, rearLeftVisual);
        UpdateWheel(rearRight, rearRightVisual);
    }

    private void UpdateLoadTransfer(float dt)
    {
        if (dt <= 0f) return;
        Vector3 acceleration = (body.velocity - previousVelocity) / dt;
        previousVelocity = body.velocity;
        Vector3 localAcceleration = transform.InverseTransformDirection(acceleration);

        // Positive value means the car is slowing down in its forward direction.
        longitudinalDecelerationG = Mathf.Max(0f, -localAcceleration.z / 9.81f);
        // Never reduce a user-set base bias when it is already above the
        // configured dynamic ceiling; the ceiling only limits added transfer.
        float maximumBias = Mathf.Max(brakeBalanceFront, maximumDynamicFrontBrakeBias);
        float transfer = Mathf.Clamp(longitudinalDecelerationG * brakeLoadTransfer, 0f,
            maximumBias - brakeBalanceFront);
        dynamicBrakeBias = Mathf.Clamp(brakeBalanceFront + transfer, 0.48f, maximumBias);
    }

    private void UpdateEngineAndGearbox(float dt)
    {
        float frontAxleRpm = (Mathf.Abs(frontLeft.rpm) + Mathf.Abs(frontRight.rpm)) * 0.5f;
        float rearAxleRpm = (Mathf.Abs(rearLeft.rpm) + Mathf.Abs(rearRight.rpm)) * 0.5f;
        float wheelRpm = Mathf.Lerp(frontAxleRpm, rearAxleRpm, driveToRear);
        float ratio = GearCount > 0 ? gearRatios[Mathf.Clamp(currentGear - 1, 0, GearCount - 1)] : 1f;
        float coupledRpm = wheelRpm * Mathf.Abs(ratio) * finalDrive;
        engineRpm = Mathf.Clamp(Mathf.Max(engineIdleRpm, coupledRpm), engineIdleRpm, engineRedlineRpm);
        if (!automaticGearbox || shiftTimer > 0f || GearCount == 0) return;

        if (engineRpm > engineRedlineRpm * 0.94f && currentGear < GearCount)
            ChangeGear(currentGear + 1);
        else if (engineRpm < engineRedlineRpm * 0.42f && currentGear > 1 && throttleInput < 0.92f)
            ChangeGear(currentGear - 1);
    }

    private void ChangeGear(int gear)
    {
        if (GearCount == 0) return;
        currentGear = Mathf.Clamp(gear, 1, GearCount);
        shiftTimer = 0.22f;
    }

    private void UpdateSteering(float dt)
    {
        filteredSteer = Mathf.MoveTowards(filteredSteer, steerInput, steeringResponse * dt);
        float angle = CalculateSteeringAngleDegrees();
        // Ackermann approximation: inner wheel turns slightly more than outer.
        float wheelbase = 3.6f;
        float track = 1.6f;
        float turnRadius = Mathf.Abs(angle) < 0.1f ? 100000f : wheelbase / Mathf.Tan(Mathf.Abs(angle) * Mathf.Deg2Rad);
        float inner = Mathf.Atan(wheelbase / Mathf.Max(0.1f, turnRadius - track * 0.5f)) * Mathf.Rad2Deg;
        float outer = Mathf.Atan(wheelbase / (turnRadius + track * 0.5f)) * Mathf.Rad2Deg;
        if (angle >= 0f) { frontLeft.steerAngle = outer; frontRight.steerAngle = inner; }
        else { frontLeft.steerAngle = -inner; frontRight.steerAngle = -outer; }
    }

    private float CalculateSteeringAngleDegrees()
    {
        float speed01 = Mathf.Clamp01(SpeedKph / 300f);
        float steerAngle = Mathf.Lerp(lowSpeedSteerAngle, highSpeedSteerAngle, speed01);
        steerAngle *= 1f - highSpeedSteeringReduction * speed01;
        float shapedInput = Mathf.Sign(filteredSteer) * Mathf.Pow(Mathf.Abs(filteredSteer), steeringCurveExponent);
        return shapedInput * steerAngle * (1f - steeringDamage * 0.45f);
    }

    private void ApplyDriveAndBrakes()
    {
        float ratio = GearCount > 0 ? gearRatios[Mathf.Clamp(currentGear - 1, 0, GearCount - 1)] : 1f;
        float rpm01 = Mathf.Clamp01(engineRpm / engineRedlineRpm);
        float torqueCurve = Mathf.Lerp(0.72f, 1f, Mathf.Sin(rpm01 * Mathf.PI * 0.82f));
        float shiftCut = shiftTimer > 0f ? 0.25f : 1f;
        float driveTorque = throttleInput * peakMotorTorque * torqueCurve * Mathf.Abs(ratio) * finalDrive * shiftCut * engineHealth;

        float frontTorque = driveTorque * (1f - driveToRear) * 0.5f;
        float rearTorque = driveTorque * driveToRear * 0.5f;
        frontLeft.motorTorque = ApplyTractionControl(frontLeft, frontTorque);
        frontRight.motorTorque = ApplyTractionControl(frontRight, frontTorque);
        rearLeft.motorTorque = ApplyTractionControl(rearLeft, rearTorque);
        rearRight.motorTorque = ApplyTractionControl(rearRight, rearTorque);

        float totalBrake = brakeInput * maxBrakeTorque;
        ApplyWheelBrake(frontLeft, totalBrake * dynamicBrakeBias * 0.5f, absStrength);
        ApplyWheelBrake(frontRight, totalBrake * dynamicBrakeBias * 0.5f, absStrength);
        ApplyWheelBrake(rearLeft, totalBrake * (1f - dynamicBrakeBias) * 0.5f, absStrength);
        ApplyWheelBrake(rearRight, totalBrake * (1f - dynamicBrakeBias) * 0.5f, absStrength);

        float engineBrake = throttleInput < 0.02f ? engineBraking * Mathf.Clamp01(SpeedKph / 80f) : 0f;
        if (engineBrake > 0f)
        {
            rearLeft.brakeTorque += engineBrake * 0.5f;
            rearRight.brakeTorque += engineBrake * 0.5f;
        }
    }

    private float ApplyTractionControl(WheelCollider wheel, float requestedTorque)
    {
        if (tractionControl <= 0f || requestedTorque <= 0f) return requestedTorque;
        float drivenSlip = 0f;
        if (wheel.GetGroundHit(out WheelHit hit))
            drivenSlip = Mathf.Abs(hit.forwardSlip);

        float slipAmount = Mathf.Clamp01((drivenSlip - 0.12f) / Mathf.Max(0.05f, engineCutAtSlip));
        float torqueScale = Mathf.Lerp(1f, 1f - tractionControl, slipAmount);
        return requestedTorque * torqueScale;
    }

    private static void ApplyWheelBrake(WheelCollider wheel, float requested, float abs)
    {
        float slip = 0f;
        if (wheel.GetGroundHit(out WheelHit hit)) slip = Mathf.Abs(hit.forwardSlip);
        float lockup = Mathf.Clamp01((slip - 0.28f) / 0.55f);
        wheel.brakeTorque = requested * (1f - lockup * abs);
    }

    private void ApplyAerodynamics()
    {
        Vector3 velocity = body.velocity;
        float speedSquared = velocity.sqrMagnitude;
        body.AddForce(-transform.up * downforceCoefficient * speedSquared * aeroHealth, ForceMode.Force);
        if (speedSquared > 0.1f)
            body.AddForce(-velocity.normalized * aerodynamicDrag * speedSquared, ForceMode.Force);

        Vector3 local = transform.InverseTransformDirection(velocity);
        Vector3 lateralForce = -transform.right * local.x * lateralStability * body.mass;
        body.AddForce(lateralForce, ForceMode.Force);
    }

    private void UpdateTyres(float dt)
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            WheelCollider wheel = wheels[i];
            if (wheel == null) continue;
            float loadFactor = 1f;
            if (wheel.GetGroundHit(out WheelHit hit))
            {
                float longitudinalSlip = Mathf.Abs(hit.forwardSlip);
                float lateralSlip = Mathf.Abs(hit.sidewaysSlip);
                float slipEnergy = longitudinalSlip + lateralSlip;
                tyreWear[i] = Mathf.Clamp01(tyreWear[i] + slipEnergy * tyreWearRate * dt * 60f);

                // Slip and braking warm the carcass; cooling moves it toward ambient.
                float brakeHeat = wheel.brakeTorque * brakeHeatingRate;
                tyreTemperature[i] += (slipEnergy * slipHeatingRate + brakeHeat) * dt;

                // Tyres become less efficient as vertical load rises, approximating
                // the load-sensitivity seen in real racing tyres.
                float normalizedLoad = Mathf.Max(0.15f, hit.force / Mathf.Max(100f, referenceWheelLoad));
                loadFactor = 1f / (1f + tyreLoadSensitivity * Mathf.Max(0f, normalizedLoad - 1f));
            }

            tyreTemperature[i] = Mathf.MoveTowards(
                tyreTemperature[i], ambientTyreTemperature, tyreCoolingRate * dt * 60f);

            float tempDelta = Mathf.Abs(tyreTemperature[i] - idealTyreTemperature);
            float temperatureGrip = 1f - 0.22f * Mathf.Clamp01(tempDelta / Mathf.Max(1f, tyreTemperatureWindow));
            float wearGrip = 1f - tyreWear[i] * 0.28f;
            float grip = baseTyreGrip * temperatureGrip * wearGrip * loadFactor;

            WheelFrictionCurve forward = baseForwardFriction[i];
            WheelFrictionCurve sideways = baseSidewaysFriction[i];
            forward.stiffness = Mathf.Max(0.1f, baseForwardFriction[i].stiffness * grip);
            float axleGrip = i < 2 ? frontLateralGrip : rearLateralGrip;
            sideways.stiffness = Mathf.Max(0.1f, baseSidewaysFriction[i].stiffness * grip * axleGrip);
            wheel.forwardFriction = forward;
            wheel.sidewaysFriction = sideways;
        }
    }

    private static float GetAbsSlip(WheelCollider wheel)
    {
        if (!wheel.GetGroundHit(out WheelHit hit)) return 0f;
        return Mathf.Abs(hit.forwardSlip) + Mathf.Abs(hit.sidewaysSlip) * 0.7f;
    }

    private void ApplyChassisDamping()
    {
        Vector3 localAngularVelocity = transform.InverseTransformDirection(body.angularVelocity);
        Vector3 dampingTorque = new Vector3(
            -localAngularVelocity.x * pitchDamping,
            -localAngularVelocity.y * yawDamping,
            -localAngularVelocity.z * rollDamping);
        body.AddRelativeTorque(dampingTorque, ForceMode.Acceleration);
    }

    private void ApplyAntiRoll(WheelCollider left, WheelCollider right, float stiffness)
    {
        float leftTravel = SuspensionTravel(left);
        float rightTravel = SuspensionTravel(right);
        float force = (leftTravel - rightTravel) * stiffness;
        if (left.GetGroundHit(out WheelHit leftHit))
            body.AddForceAtPosition(left.transform.up * -force, leftHit.point);
        if (right.GetGroundHit(out WheelHit rightHit))
            body.AddForceAtPosition(right.transform.up * force, rightHit.point);
    }

    private static float SuspensionTravel(WheelCollider wheel)
    {
        if (!wheel.GetGroundHit(out WheelHit hit)) return 1f;
        Vector3 local = wheel.transform.InverseTransformPoint(hit.point);
        return Mathf.Clamp01((-local.y - wheel.radius) / Mathf.Max(wheel.suspensionDistance, 0.001f));
    }

    private void TryBindWheelVisuals()
    {
        if (visualsBound) return;
        Transform visualRoot = transform.Find("APEX_FormulaCar_Visual");
        if (visualRoot == null) return;
        if (frontLeftVisual == null) frontLeftVisual = visualRoot.Find("FrontLeft_WheelVisual");
        if (frontRightVisual == null) frontRightVisual = visualRoot.Find("FrontRight_WheelVisual");
        if (rearLeftVisual == null) rearLeftVisual = visualRoot.Find("RearLeft_WheelVisual");
        if (rearRightVisual == null) rearRightVisual = visualRoot.Find("RearRight_WheelVisual");
        visualsBound = frontLeftVisual != null && frontRightVisual != null && rearLeftVisual != null && rearRightVisual != null;
    }

    private bool WheelsReady() =>
        frontLeft != null && frontRight != null && rearLeft != null && rearRight != null;

    private static void UpdateWheel(WheelCollider collider, Transform visual)
    {
        if (visual == null) return;
        collider.GetWorldPose(out Vector3 position, out Quaternion rotation);
        visual.SetPositionAndRotation(position, rotation);
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < 5.5f || damageRecoveryTimer > 0f) return;

        float severity = Mathf.Clamp01((impactSpeed - 5.5f) / 22f);
        float damage = severity * 0.24f;
        Vector3 contactPoint = collision.contactCount > 0
            ? collision.GetContact(0).point : transform.position;
        Vector3 localContact = transform.InverseTransformPoint(contactPoint);

        // Classify impact by where the other object contacts the chassis.
        // Nose impacts damage aero; rear impacts affect the power unit;
        // side impacts introduce steering pull. Damage remains for the session.
        if (localContact.z > 0.55f)
            aeroHealth = Mathf.Clamp01(aeroHealth - damage * 1.25f);
        else if (localContact.z < -0.75f)
            engineHealth = Mathf.Clamp01(engineHealth - damage);
        else
            steeringDamage = Mathf.Clamp01(steeringDamage + damage * 0.8f);

        if (collision.impulse.magnitude > body.mass * 5f)
            aeroHealth = Mathf.Clamp01(aeroHealth - damage * 0.25f);

        damageRecoveryTimer = 0.35f;
    }

    public void RepairForNewSession()
    {
        engineHealth = 1f;
        aeroHealth = 1f;
        steeringDamage = 0f;
        damageRecoveryTimer = 0f;
        for (int i = 0; i < tyreWear.Length; i++)
        {
            tyreWear[i] = 0f;
            tyreTemperature[i] = 70f;
        }
    }

    private void OnDisable()
    {
        throttleInput = brakeInput = steerInput = filteredSteer = 0f;
        if (wheels == null) return;
        foreach (WheelCollider wheel in wheels)
            if (wheel != null) { wheel.motorTorque = 0f; wheel.brakeTorque = 0f; }
    }
}

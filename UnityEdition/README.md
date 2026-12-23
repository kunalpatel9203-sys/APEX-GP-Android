# APEX GP — Unity Edition (Driving Foundation)

This is the Unity/C# source track alongside the existing browser prototype in `docs/`. The Unity source has not yet been compiled or play-tested in the Unity Editor. GitHub Pages does not run Unity C#.

## Driving systems implemented

- `Assets/Scripts/Driving/FormulaCarController.cs`
  - Four-wheel `WheelCollider` drivetrain with adjustable front/rear torque split.
  - Speed-sensitive progressive steering with a simple Ackermann angle approximation, adjustable steering response and separate front/rear lateral-grip balance for understeer/oversteer tuning.
  - Automatic gearbox, RPM estimate, shift cut and engine braking.
  - Brake balance with deceleration-based front load transfer, slip-triggered ABS and per-driven-wheel traction control; dynamic bias preserves the configured base setting.
  - Chassis pitch/roll/yaw damping and independently tunable front/rear anti-roll stiffness for balance adjustment.
  - Live telemetry for dynamic front brake bias and longitudinal deceleration.
  - Downforce, aerodynamic drag, lateral stability and anti-roll force.
  - Per-wheel tyre wear, carcass heating/cooling, temperature-window grip and vertical-load sensitivity.
  - Public telemetry properties: speed, gear, RPM, average tyre wear and temperature.
- `Assets/Scripts/Driving/MobileDriveButton.cs`
  - Touch-and-hold accelerator/brake/steering buttons.
  - One-tap shift-up and shift-down buttons.
- `Assets/Scripts/Driving/MobileSteeringPad.cs`
  - Analogue touch steering: drag left/right and release to centre.
- `Assets/Scripts/Driving/FormulaTelemetryHUD.cs`
  - Optional live speed, gear, RPM, tyre temperature/wear, brake bias, deceleration, steering angle, damage, lap count and lap-time readout using standard Unity UI Text fields.
- `Assets/Scripts/Vehicle/FormulaCarVisualBuilder.cs`
  - Original procedural open-wheel placeholder model. It is not a finished production vehicle mesh.

## Unity scene setup

Recommended baseline: Unity 2022.3 LTS or newer, 3D project.

1. Copy this folder's `Assets` directory into a Unity project.
2. Create a car root with a Rigidbody and `FormulaCarController`.
3. Add four WheelColliders, positioned at the wheel hubs. Assign front-left, front-right, rear-left and rear-right fields.
4. Set the WheelCollider radius to match the tyre mesh. A reasonable starting point is suspension distance 0.10–0.16 m, spring 35,000–55,000 N/m and damper 4,000–7,000 N·s/m. Tune to the car mass and scene scale.
5. Assign wheel visual transforms. The procedural visual builder's wheels are placeholders; for correct animated wheel rotation, use separate wheel mesh transforms aligned with each WheelCollider.
6. Add a track with colliders and a Rigidbody-safe ground surface. Ensure the car's local forward direction is +Z.
7. Add an EventSystem and Canvas. For simple buttons, attach `MobileDriveButton` and assign its Input Kind. For a steering pad, add `MobileSteeringPad` to a UI Image/Panel and assign the car.
8. Start with automatic gearbox enabled. Tune tyre friction curves on the WheelColliders, then tune controller torque, downforce, brake balance and assists in the Inspector.

## Android-only build limitation

These are source files, not an APK. A Unity Editor/build environment is still required to create and validate an Android build. GitHub Pages cannot compile Unity projects, and no cloud build pipeline is configured in this repository. Do not treat an untested source commit as a playable Unity build.

## Scope and legal note

This is an original implementation using Unity physics and original procedural placeholder geometry. It does not contain Monoposto source code, assets or proprietary files, and is not affiliated with Monoposto, Formula One or the FIA.

## Runtime driving sandbox

New integration scripts:
- `Assets/Scripts/Driving/APEXDrivingSceneBootstrap.cs` — add this to an empty GameObject in a blank 3D scene. It creates a simple oval asphalt test track with a collider, player formula car, WheelColliders, chase camera, EventSystem, touch steering/throttle/brake/gear controls and telemetry HUD.
- `Assets/Scripts/Driving/FormulaChaseCamera.cs` — smoothed third-person chase camera.
- `Assets/Scripts/Driving/FormulaAIOpponent.cs` — waypoint-following opponent with speed-adaptive racing-line preview, corner-speed preview, smoothed throttle/brake inputs, non-allocating nearby-car detection and passing-line selection. The sandbox spawns four AI cars.
- `Assets/Scripts/Driving/FormulaRaceProgress.cs` — start/finish plane crossing, lap count and lap timing for player and AI.
- Collision impacts reduce engine, aerodynamic or steering performance; the HUD reports damage percentage.

The bootstrap is a first integration sandbox, not a recreation of a real Grand Prix circuit. It generates a simple oval and primitive barriers at runtime. It uses Unity's legacy UI Text and StandaloneInputModule for broad compatibility. For the first test, use the built-in Input Manager/legacy UI input handling. If the project is configured exclusively for the new Input System, enable the old Input Manager as well or replace the EventSystem input module.

To try it in Unity, create a blank 3D scene, add an empty GameObject, attach `APEXDrivingSceneBootstrap`, and press Play. This scene-generation workflow has not yet been compiled or run in Unity; treat it as integration code awaiting editor validation.

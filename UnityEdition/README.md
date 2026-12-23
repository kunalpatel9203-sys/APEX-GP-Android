# APEX GP — Unity Edition (Driving Prototype)

This is a separate Unity source starter alongside the existing browser/Three.js game in `docs/`. The current GitHub Pages build remains unchanged.

## Current milestone: first driving controller

Files:
- `Assets/Scripts/Driving/FormulaCarController.cs` — WheelCollider-based car controller, mobile input API, speed-sensitive steering, braking balance, downforce, lateral damping and basic anti-roll.
- `Assets/Scripts/Driving/MobileDriveButton.cs` — pointer-down/up bridge for mobile UI buttons.

## Unity setup required

1. Create/open a Unity 3D project (Unity 2022.3 LTS or newer recommended).
2. Copy the `Assets` folder from this directory into the Unity project.
3. Create a car root GameObject with a Rigidbody and this controller.
4. Add four WheelColliders and assign them in the Inspector; assign matching wheel mesh transforms.
5. Add a ground collider and a simple test track with colliders.
6. Create four Canvas UI buttons (accelerator, brake, left, right), attach `MobileDriveButton` to each, assign the car and choose its Input Kind.
7. Tune WheelCollider suspension, friction curves, torque, brake balance and downforce for the chosen car.

## Android-only constraint

GitHub Pages cannot compile a Unity Android APK. This repository currently has a browser game, not a configured Unity cloud-build pipeline. Building an APK requires a Unity build environment (local editor or a compatible remote build service/account). These source files are the first implementation step; they are not yet an installable APK or a complete Monoposto-like game.

## Important scope

The controller is an initial playable physics foundation, not a validated motorsport simulation. No Monoposto code, assets or proprietary files are used.

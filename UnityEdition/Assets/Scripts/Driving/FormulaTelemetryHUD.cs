using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight HUD bridge for the driving prototype. Assign standard Unity UI Text
/// fields in the Inspector; all fields are optional.
/// </summary>
[DisallowMultipleComponent]
public sealed class FormulaTelemetryHUD : MonoBehaviour
{
    [SerializeField] private FormulaCarController car;
    [SerializeField] private Text speedText;
    [SerializeField] private Text gearText;
    [SerializeField] private Text rpmText;
    [SerializeField] private Text tyreText;
    [SerializeField] private FormulaRaceProgress raceProgress;
    [SerializeField, Min(0.03f)] private float refreshInterval = 0.1f;

    private float refreshTimer;

    public void Configure(FormulaCarController controller, Text speedReadout)
    {
        car = controller;
        speedText = speedReadout;
        raceProgress = controller != null ? controller.GetComponent<FormulaRaceProgress>() : null;
    }

    private static string FormatLapTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float remainder = seconds - minutes * 60f;
        return minutes.ToString("00") + ":" + remainder.ToString("00.000");
    }

    private void Update()
    {
        if (car == null) return;
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = refreshInterval;

        string speed = Mathf.RoundToInt(car.SpeedKph) + " km/h";
        string gear = "GEAR " + car.CurrentGear;
        string rpm = Mathf.RoundToInt(car.EngineRpm).ToString("N0") + " rpm";
        string tyre = "TYRE " + Mathf.RoundToInt(car.AverageTyreTemperature) + "°C | "
            + Mathf.RoundToInt(car.AverageTyreWear * 100f) + "% wear";
        string damage = "DAMAGE " + Mathf.RoundToInt(car.DamagePercent) + "%";
        string brake = "BRAKE BIAS " + Mathf.RoundToInt(car.FrontBrakeBiasPercent) + "% F";
        string decel = "DECEL " + car.LongitudinalDecelerationG.ToString("0.0") + " G";
        string steering = "STEER " + car.SteeringAngleDegrees.ToString("0.0") + "°";
        string lap = raceProgress == null ? "LAP --/--" : raceProgress.IsFinished
            ? "FINISHED" : raceProgress.RaceStarted ? "LAP " + raceProgress.CurrentLap + "/" + raceProgress.TotalLaps : "WAITING FOR LINE";
        string lapTime = raceProgress == null || !raceProgress.RaceStarted
            ? "--:--.---" : FormatLapTime(raceProgress.CurrentLapTime);
        if (speedText != null) speedText.text = gearText == null && rpmText == null && tyreText == null
            ? speed + "     " + gear + "     " + rpm + "\n" + tyre + "     " + brake + "     " + decel
                + "\n" + damage + "     " + steering + "\n" + lap + "     " + lapTime : speed;
        if (gearText != null) gearText.text = gear;
        if (rpmText != null) rpmText.text = rpm;
        if (tyreText != null) tyreText.text = tyre;
    }
}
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
    [SerializeField, Min(0.03f)] private float refreshInterval = 0.1f;

    private float refreshTimer;

    public void Configure(FormulaCarController controller, Text speedReadout)
    {
        car = controller;
        speedText = speedReadout;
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
        if (speedText != null) speedText.text = gearText == null && rpmText == null && tyreText == null
            ? speed + "     " + gear + "     " + rpm + "     " + tyre + "     " + damage : speed;
        if (gearText != null) gearText.text = gear;
        if (rpmText != null) rpmText.text = rpm;
        if (tyreText != null) tyreText.text = tyre;
    }
}
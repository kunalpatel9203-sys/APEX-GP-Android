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

        if (speedText != null) speedText.text = Mathf.RoundToInt(car.SpeedKph) + " km/h";
        if (gearText != null) gearText.text = "GEAR  " + car.CurrentGear;
        if (rpmText != null) rpmText.text = Mathf.RoundToInt(car.EngineRpm).ToString("N0") + " rpm";
        if (tyreText != null)
            tyreText.text = "TYRE  " + Mathf.RoundToInt(car.AverageTyreTemperature) + "°C  |  "
                + Mathf.RoundToInt(car.AverageTyreWear * 100f) + "% wear";
    }
}
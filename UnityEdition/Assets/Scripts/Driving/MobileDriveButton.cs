using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Optional pointer bridge for on-screen mobile buttons.
/// Add to a UI button and set Input Kind in the Inspector.
/// </summary>
public sealed class MobileDriveButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum InputKind { Throttle, Brake, SteerLeft, SteerRight }

    [SerializeField] private FormulaCarController car;
    [SerializeField] private InputKind inputKind;

    public void OnPointerDown(PointerEventData eventData) => Apply(true);
    public void OnPointerUp(PointerEventData eventData) => Apply(false);
    public void OnPointerExit(PointerEventData eventData) => Apply(false);

    private void Apply(bool pressed)
    {
        if (car == null) return;
        float value = pressed ? 1f : 0f;
        switch (inputKind)
        {
            case InputKind.Throttle: car.SetThrottle(value); break;
            case InputKind.Brake: car.SetBrake(value); break;
            case InputKind.SteerLeft: car.SetSteering(pressed ? -1f : 0f); break;
            case InputKind.SteerRight: car.SetSteering(pressed ? 1f : 0f); break;
        }
    }
}

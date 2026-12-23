using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Pointer bridge for throttle, brake and one-tap gear buttons.</summary>
public sealed class MobileDriveButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public enum InputKind { Throttle, Brake, SteerLeft, SteerRight, ShiftUp, ShiftDown }

    [SerializeField] private FormulaCarController car;
    [SerializeField] private InputKind inputKind;

    public void Configure(FormulaCarController controller, InputKind kind)
    {
        car = controller;
        inputKind = kind;
    }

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
            case InputKind.ShiftUp: if (pressed) car.ShiftUp(); break;
            case InputKind.ShiftDown: if (pressed) car.ShiftDown(); break;
        }
    }
}
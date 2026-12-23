using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Analogue touch steering pad. Add to a UI Image/Panel with a RectTransform,
/// then assign the car controller. Drag left/right to steer; release to centre.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public sealed class MobileSteeringPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private FormulaCarController car;
    [SerializeField, Range(0.2f, 1f)] private float usableWidth = 0.85f;
    [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.06f;

    private RectTransform rectTransform;
    private Canvas parentCanvas;

    public void Configure(FormulaCarController controller) => car = controller;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
    }

    public void OnPointerDown(PointerEventData eventData) => UpdateSteering(eventData);
    public void OnDrag(PointerEventData eventData) => UpdateSteering(eventData);
    public void OnPointerUp(PointerEventData eventData) => Centre();
    public void OnPointerExit(PointerEventData eventData) => Centre();

    private void UpdateSteering(PointerEventData eventData)
    {
        if (car == null || rectTransform == null) return;
        Camera eventCamera = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? parentCanvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventCamera, out Vector2 local))
            return;

        float halfWidth = rectTransform.rect.width * 0.5f * usableWidth;
        float axis = Mathf.Clamp(local.x / Mathf.Max(1f, halfWidth), -1f, 1f);
        if (Mathf.Abs(axis) < deadZone) axis = 0f;
        car.SetSteering(axis);
    }

    private void Centre()
    {
        if (car != null) car.SetSteering(0f);
    }

    private void OnDisable() => Centre();
}
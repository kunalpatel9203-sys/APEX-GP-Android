using UnityEngine;

/// <summary>Mobile-friendly chase camera with smoothed position and look-ahead.</summary>
public sealed class FormulaChaseCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(2f)] private float distance = 8.5f;
    [SerializeField, Min(1f)] private float height = 3.4f;
    [SerializeField, Min(0.1f)] private float positionSmooth = 5f;
    [SerializeField, Min(0.1f)] private float rotationSmooth = 7f;
    [SerializeField, Min(0f)] private float lookAhead = 5f;

    public void SetTarget(Transform value) => target = value;

    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 desired = target.position - target.forward * distance + Vector3.up * height;
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-positionSmooth * Time.deltaTime));
        Vector3 lookPoint = target.position + target.forward * lookAhead + Vector3.up * 0.8f;
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, 1f - Mathf.Exp(-rotationSmooth * Time.deltaTime));
    }
}
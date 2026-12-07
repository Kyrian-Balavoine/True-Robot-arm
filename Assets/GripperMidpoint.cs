using UnityEngine;

[ExecuteAlways]
public class GripperMidpoint : MonoBehaviour
{
    [Header("Claw references")]
    public Transform leftClaw;
    public Transform rightClaw;

    [Header("Offset")]
    [Range(3.20f, 3.50f)] public float heightOffset = 3.35f;
    public Vector3 localOffset = Vector3.zero;

    public Transform Point => transform;

    public Vector3 WorldPosition { get; private set; }

    void LateUpdate()
    {
        if (leftClaw == null || rightClaw == null) return;

        Vector3 mid = (leftClaw.position + rightClaw.position) * 0.5f;

        if (transform.parent != null)
        {
            Vector3 dir = (mid - transform.parent.position).normalized;
            mid += dir * heightOffset;
            mid += transform.parent.TransformVector(localOffset);
        }
        else
        {
            mid += Vector3.up * heightOffset;
            mid += localOffset;
        }

        transform.position = mid;
        WorldPosition = mid;
    }
}

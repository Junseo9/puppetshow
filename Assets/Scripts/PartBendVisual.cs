using UnityEngine;

public class PartBendVisual : MonoBehaviour
{
    public Rigidbody2D rb;
    public Transform boneMid;
    public float speedDeadzone = 2.5f; // 살살 움직일 땐 안 휘어짐
    public float bendStrength = 0.08f;
    public float maxBend = 0.45f;

    private Vector3 initialMidLocalPos;
    private Vector3 currentOffset;

    void Start()
    {
        if (boneMid != null) initialMidLocalPos = boneMid.localPosition;
    }

    void LateUpdate()
    {
        if (rb == null || boneMid == null) return;

        // 파츠의 로컬 가로(법선) 방향 속도 계산
        Vector2 localVel = transform.InverseTransformDirection(rb.linearVelocity);
        float perp = localVel.x;
        float absPerp = Mathf.Abs(perp);

        float effective = absPerp > speedDeadzone
            ? Mathf.Sign(perp) * (absPerp - speedDeadzone)
            : 0f;

        float targetX = Mathf.Clamp(-effective * bendStrength, -maxBend, maxBend);
        Vector3 targetOffset = new Vector3(targetX, 0f, 0f);

        currentOffset = Vector3.Lerp(currentOffset, targetOffset, Time.deltaTime * 18f);
        boneMid.localPosition = initialMidLocalPos + currentOffset;
    }
}

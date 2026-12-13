using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 1) Physics(TargetJoint2D + 감쇠)로 자연스럽게 이동한 뒤
/// 2) 마지막 구간에서 SmoothStep Kinematic 보간으로 꼬임 없이 목표 위치/포즈에 안착시키고
/// 3) 속도를 완전히 0으로 제거해 정지 상태를 유지하는 하이브리드 이동/복구 컨트롤러.
/// </summary>
public class MarionetteSmoothMover : MonoBehaviour
{
    [Header("References")]
    public MarionetteController controller;
    public DialogueEventBus dialogueEventBus;
    public Rigidbody2D headBody;
    public Rigidbody2D controlBar;

    [Header("Hybrid Motion Tuning")]
    public float physicsPullDuration = 0.14f; // 1단계: 물리로 자연스럽게 끌려가는 시간
    public float settleDuration = 0.08f;      // 2단계: 꼬임 없이 목표 포즈로 안착하는 시간
    public float pullMaxForce = 1200f;
    public float pullFrequency = 18f;
    public float pullDampingRatio = 0.85f;
    public float brakeLinearDamping = 12f;    // 도착 직전 흔들림 억제 감쇠
    public float brakeAngularDamping = 16f;

    [Header("Test Shortcuts (Play Mode)")]
    public bool enableTestKeys = true;
    public Vector2 testTargetHeadPos = new Vector2(2.5f, 1.65f);

    private struct PartSnapshot
    {
        public Rigidbody2D rb;
        public Vector2 offsetFromHead;
        public float initialRotation;
        public float baseLinearDamping;
        public float baseAngularDamping;
        public bool hadString;
        public float stringDistance;
    }

    private readonly List<PartSnapshot> parts = new();
    private Vector2 initialHeadPos;
    private Coroutine moveRoutine;

    public bool IsMoving { get; private set; }

    void Awake()
    {
        if (controller == null) controller = GetComponent<MarionetteController>();
        if (dialogueEventBus == null) dialogueEventBus = FindFirstObjectByType<DialogueEventBus>();

        if (dialogueEventBus != null)
        {
            dialogueEventBus.Register("ResetPuppet", _ => MoveAndStopRoutine(initialHeadPos));
            dialogueEventBus.Register("MovePuppetTo", HandleMoveToEvent);
        }
    }

    void Start()
    {
        if (headBody == null && controller != null) headBody = controller.headBody;
        if (controlBar == null && controller != null) controlBar = controller.controlBar;

        CaptureInitialPose();
    }

    void Update()
    {
        if (!enableTestKeys || Keyboard.current == null || IsMoving) return;

        // R키: 초기 위치로 자연스럽게 복구 후 정지
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            ReturnToInitialPose();
        }
        // T키: 특정 목표 위치(testTargetHeadPos)로 자연스럽게 이동 후 정지
        else if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            MoveAndStop(testTargetHeadPos);
        }
    }

    public void CaptureInitialPose()
    {
        parts.Clear();
        if (headBody == null) return;

        initialHeadPos = headBody.position;

        foreach (var rb in FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None))
        {
            if (rb.bodyType != RigidbodyType2D.Dynamic) continue;

            var dj = rb.GetComponent<DistanceJoint2D>();
            parts.Add(new PartSnapshot
            {
                rb = rb,
                offsetFromHead = rb.position - initialHeadPos,
                initialRotation = rb.rotation,
                baseLinearDamping = rb.linearDamping,
                baseAngularDamping = rb.angularDamping,
                hadString = dj != null && dj.enabled,
                stringDistance = dj != null ? dj.distance : 0f
            });
        }
    }

    public void ReturnToInitialPose()
    {
        MoveAndStop(initialHeadPos);
    }

    public void MoveAndStop(Vector2 targetHeadWorldPos)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveAndStopRoutine(targetHeadWorldPos));
    }

    private IEnumerator HandleMoveToEvent(string[] args)
    {
        Vector2 dest = initialHeadPos;
        if (args != null && args.Length >= 2)
        {
            float.TryParse(args[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out dest.x);
            float.TryParse(args[1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out dest.y);
        }
        yield return StartCoroutine(MoveAndStopRoutine(dest));
    }

    public IEnumerator MoveAndStopRoutine(Vector2 targetHeadPos)
    {
        if (headBody == null || parts.Count == 0) yield break;

        IsMoving = true;
        if (controller != null) controller.SetInputLocked(true);

        // 0. 팔·다리 실은 잠시 해제해서 이동 중 걸리지 않게 함 (머리 실은 유지하되 anchor 이동)
        foreach (var p in parts)
        {
            var dj = p.rb.GetComponent<DistanceJoint2D>();
            if (dj != null && p.rb != headBody)
            {
                dj.enabled = false;
            }
        }

        var headString = headBody.GetComponent<DistanceJoint2D>();
        if (headString != null)
        {
            headString.autoConfigureConnectedAnchor = false;
            headString.autoConfigureDistance = false;
        }

        // -------------------------------------------------------------
        // 1단계: 물리 기반 자연스러운 견인 (TargetJoint2D + 점진적 감쇠)
        // -------------------------------------------------------------
        var pullJoint = headBody.gameObject.AddComponent<TargetJoint2D>();
        pullJoint.anchor = Vector2.zero;
        pullJoint.maxForce = pullMaxForce;
        pullJoint.frequency = pullFrequency;
        pullJoint.dampingRatio = pullDampingRatio;

        Vector2 startHeadPos = headBody.position;
        float elapsed = 0f;

        while (elapsed < physicsPullDuration)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, physicsPullDuration));
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector2 curTarget = Vector2.Lerp(startHeadPos, targetHeadPos, smoothT);
            pullJoint.target = curTarget;

            // 머리 실의 위쪽 고정점과 길이를 함께 맞춰 실이 걸리지 않게 함
            if (headString != null && controlBar != null)
            {
                float barHalf = controller != null ? controller.barHalfWidth : 3.5f;
                float localX = Mathf.Clamp(controlBar.transform.InverseTransformPoint(curTarget).x, -barHalf, barHalf);
                headString.connectedAnchor = new Vector2(localX, 0f);
                Vector2 worldAnchor = controlBar.transform.TransformPoint(headString.connectedAnchor);
                headString.distance = Mathf.Max(0.4f, Vector2.Distance(worldAnchor, curTarget));
            }

            // 후반부로 갈수록 감쇠를 높여 출렁임을 자연스럽게 줄임
            float brakeT = Mathf.InverseLerp(0.4f, 1f, t);
            foreach (var p in parts)
            {
                p.rb.linearDamping = Mathf.Lerp(p.baseLinearDamping, brakeLinearDamping, brakeT);
                p.rb.angularDamping = Mathf.Lerp(p.baseAngularDamping, brakeAngularDamping, brakeT);
            }

            yield return new WaitForFixedUpdate();
        }

        Destroy(pullJoint);

        // -------------------------------------------------------------
        // 2단계: SmoothStep 안착 (회전/위치 꼬임 제거 + 목표 좌표 정확히 일치)
        // -------------------------------------------------------------
        var fromPos = new Vector2[parts.Count];
        var fromRot = new float[parts.Count];

        for (int i = 0; i < parts.Count; i++)
        {
            var rb = parts[i].rb;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;

            fromPos[i] = rb.position;
            fromRot[i] = rb.rotation;
        }

        elapsed = 0f;
        while (elapsed < settleDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, settleDuration)));

            for (int i = 0; i < parts.Count; i++)
            {
                Vector2 dstPos = targetHeadPos + parts[i].offsetFromHead;
                float dstRot = parts[i].initialRotation;

                Vector2 p = Vector2.Lerp(fromPos[i], dstPos, t);
                float r = Mathf.LerpAngle(fromRot[i], dstRot, t);

                parts[i].rb.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, r));
            }
            yield return null;
        }

        // -------------------------------------------------------------
        // 3단계: 최종 위치 확정 + 속도 완전 0 + 정지 상태(Sleep) 진입
        // -------------------------------------------------------------
        for (int i = 0; i < parts.Count; i++)
        {
            var snap = parts[i];
            var rb = snap.rb;

            Vector2 dstPos = targetHeadPos + snap.offsetFromHead;
            rb.transform.SetPositionAndRotation(dstPos, Quaternion.Euler(0f, 0f, snap.initialRotation));
            rb.position = dstPos;
            rb.rotation = snap.initialRotation;

            rb.linearDamping = snap.baseLinearDamping;
            rb.angularDamping = snap.baseAngularDamping;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (headString != null && controlBar != null)
        {
            float barHalf = controller != null ? controller.barHalfWidth : 3.5f;
            float localX = Mathf.Clamp(controlBar.transform.InverseTransformPoint(targetHeadPos).x, -barHalf, barHalf);
            headString.connectedAnchor = new Vector2(localX, 0f);
            Vector2 worldAnchor = controlBar.transform.TransformPoint(headString.connectedAnchor);
            headString.distance = Mathf.Max(0.4f, Vector2.Distance(worldAnchor, targetHeadPos));
            headString.enabled = true;
        }

        Physics2D.SyncTransforms();

        // 모든 파츠를 즉시 속도 0 + Sleep 상태로 전환 (클릭/외력 전까지 완전히 정지 유지)
        foreach (var p in parts)
        {
            p.rb.linearVelocity = Vector2.zero;
            p.rb.angularVelocity = 0f;
            p.rb.Sleep();
        }

        if (controller != null) controller.SetInputLocked(false);
        IsMoving = false;
        moveRoutine = null;
    }

    void OnGUI()
    {
        if (!enableTestKeys) return;
        GUI.Label(new Rect(14f, 14f, 360f, 24f), "[R] 원래 위치로 복귀 정지  |  [T] 목표 위치로 이동 정지");
    }
}

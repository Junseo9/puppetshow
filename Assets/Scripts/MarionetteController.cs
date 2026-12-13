using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class MarionetteController : MonoBehaviour
{
    [Header("References")]
    public Rigidbody2D controlBar;
    public Rigidbody2D headBody; // 우클릭 실 끊기에서 보호할 기본 머리
    public Material stringMaterial;
    public ExaggerationGauge gauge;
    public DialogueEventBus dialogueEventBus;

    [Header("Control State")]
    public bool inputLocked;

    [Header("Tuning")]
    public float dragMaxForce = 90f;   // 관절이 안 찢어지도록 당기는 힘 제한
    public float barHalfWidth = 3.5f;  // 조종대 좌우 폭 절반
    public float stringWidth = 0.03f;

    [Header("Control Scoring")]
    public float dragSpeedDeadzone = 2.0f;
    public float dragScoreRate = 8.0f;
    public float commitPoseBonus = 6.0f;
    public float cutStringBonus = 4.0f;

    private TargetJoint2D dragJoint;
    private Rigidbody2D draggedRb;
    private Vector2 prevMousePos;

    // 각 파츠에 연결된 실 시각화용 LineRenderer 관리
    private readonly Dictionary<Rigidbody2D, LineRenderer> stringLines = new();

    void Awake()
    {
        if (gauge == null) gauge = GetComponent<ExaggerationGauge>();
        if (dialogueEventBus == null) dialogueEventBus = FindFirstObjectByType<DialogueEventBus>();

        if (dialogueEventBus != null)
        {
            dialogueEventBus.Register("LockPuppetControl", _ => SetInputLocked(true));
            dialogueEventBus.Register("UnlockPuppetControl", _ => SetInputLocked(false));
            dialogueEventBus.Register("CutString", HandleCutStringEvent);
            dialogueEventBus.Register("ImpulsePart", HandleImpulsePartEvent);
        }
    }

    void Start()
    {
        // 초기 머리 실 시각화 등록
        if (headBody != null && headBody.GetComponent<DistanceJoint2D>() != null)
        {
            EnsureLineRenderer(headBody);
        }
    }

    public void SetInputLocked(bool locked)
    {
        inputLocked = locked;
        if (locked && dragJoint != null)
        {
            Destroy(dragJoint);
            dragJoint = null;
            draggedRb = null;
        }
    }

    void HandleCutStringEvent(string[] args)
    {
        if (args == null || args.Length == 0) return;
        var go = GameObject.Find(args[0]);
        if (go == null) return;
        var str = go.GetComponent<DistanceJoint2D>();
        if (str != null) str.enabled = false;
    }

    void HandleImpulsePartEvent(string[] args)
    {
        if (args == null || args.Length < 3) return;
        var go = GameObject.Find(args[0]);
        if (go == null) return;
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb == null) return;

        float.TryParse(args[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fx);
        float.TryParse(args[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fy);
        rb.AddForce(new Vector2(fx, fy), ForceMode2D.Impulse);
    }

    void Update()
    {
        if (Camera.main == null || Mouse.current == null) return;
        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(screenPos);

        if (!inputLocked)
        {
            HandleInput(mousePos);
        }
        UpdateStringVisuals();
    }

    void HandleInput(Vector2 mousePos)
    {
        var mouse = Mouse.current;

        // 1) 좌클릭: 파츠 잡기
        if (mouse.leftButton.wasPressedThisFrame)
        {
            Collider2D hit = Physics2D.OverlapPoint(mousePos);
            if (hit != null && hit.attachedRigidbody != null && hit.attachedRigidbody != controlBar)
            {
                draggedRb = hit.attachedRigidbody;

                // 드래그하는 동안 기존 실은 잠시 비활성화
                var existingStr = draggedRb.GetComponent<DistanceJoint2D>();
                if (existingStr != null) existingStr.enabled = false;

                dragJoint = draggedRb.gameObject.AddComponent<TargetJoint2D>();
                // What about normalizing anchor?
                dragJoint.anchor = draggedRb.transform.InverseTransformPoint(mousePos);
                dragJoint.maxForce = dragMaxForce;
                dragJoint.frequency = 6f;
                dragJoint.dampingRatio = 0.85f;
                prevMousePos = mousePos;
            }
        }

        // 2) 드래그 중: 커서 쪽으로 당기기 + 컨트롤 속도 점수 부여
        if (dragJoint != null)
        {
            dragJoint.target = mousePos;

            float mouseSpeed = Vector2.Distance(mousePos, prevMousePos) / Mathf.Max(Time.deltaTime, 0.0001f);
            if (mouseSpeed > dragSpeedDeadzone && gauge != null)
            {
                gauge.AddControlScore((mouseSpeed - dragSpeedDeadzone) * dragScoreRate * Time.deltaTime);
            }
            prevMousePos = mousePos;
        }

        // 3) 좌클릭 놓기: 놓은 높이에 맞춰 실 자동 걸기 & 감기!
        if (mouse.leftButton.wasReleasedThisFrame && draggedRb != null)
        {
            Destroy(dragJoint);
            CommitString(draggedRb);
            if (gauge != null && draggedRb.position.y > headBody.position.y - 0.5f)
            {
                gauge.AddControlScore(commitPoseBonus);
            }
            draggedRb = null;
        }

        // 4) 우클릭: 실 끊기 (머리 실은 유지, 팔다리만 중력으로 툭 떨어짐)
        if (mouse.rightButton.wasPressedThisFrame)
        {
            Collider2D hit = Physics2D.OverlapPoint(mousePos);
            if (hit != null && hit.attachedRigidbody != null && hit.attachedRigidbody != headBody)
            {
                var str = hit.attachedRigidbody.GetComponent<DistanceJoint2D>();
                if (str != null && str.enabled)
                {
                    str.enabled = false;
                    gauge?.AddControlScore(cutStringBonus);
                }
            }
        }
    }

    void CommitString(Rigidbody2D rb)
    {
        var str = rb.GetComponent<DistanceJoint2D>();
        if (str == null) str = rb.gameObject.AddComponent<DistanceJoint2D>();

        str.connectedBody = controlBar;
        str.autoConfigureConnectedAnchor = false;
        str.autoConfigureDistance = false;
        str.maxDistanceOnly = true; // 단방향 장력 (핵심!)

        float localX = controlBar.transform.InverseTransformPoint(rb.position).x;
        str.connectedAnchor = new Vector2(Mathf.Clamp(localX, -barHalfWidth, barHalfWidth), 0f);

        Vector2 worldAnchor = controlBar.transform.TransformPoint(str.connectedAnchor);
        str.distance = Mathf.Max(0.4f, Vector2.Distance(worldAnchor, rb.position));
        str.enabled = true;

        EnsureLineRenderer(rb);
    }

    void EnsureLineRenderer(Rigidbody2D rb)
    {
        if (stringLines.ContainsKey(rb)) return;

        var go = new GameObject($"String_{rb.name}");
        go.transform.SetParent(transform);
        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 12; // 곡선(느슨함) 표현용 분할 수
        lr.startWidth = stringWidth;
        lr.endWidth = stringWidth;
        lr.material = stringMaterial != null ? stringMaterial : new Material(Shader.Find("Sprites/Default"));
        lr.sortingOrder = 10;
        stringLines[rb] = lr;
    }

    void UpdateStringVisuals()
    {
        foreach (var kv in stringLines)
        {
            Rigidbody2D rb = kv.Key;
            LineRenderer lr = kv.Value;
            var str = rb.GetComponent<DistanceJoint2D>();

            if (str == null || !str.enabled)
            {
                lr.enabled = false;
                continue;
            }

            lr.enabled = true;
            Vector2 p0 = controlBar.transform.TransformPoint(str.connectedAnchor);
            Vector2 p2 = rb.transform.TransformPoint(str.anchor);
            float dist = Vector2.Distance(p0, p2);
            float slack = Mathf.Max(0f, str.distance - dist);

            // 느슨할수록 중간점이 아래로 곡선 처짐, 팽팽하면 직선
            Vector2 mid = (p0 + p2) * 0.5f + Vector2.down * (slack * 0.6f);
            Color col = slack < 0.05f ? new Color(1f, 0.95f, 0.7f, 0.9f) : new Color(0.8f, 0.85f, 0.9f, 0.35f);
            lr.startColor = col;
            lr.endColor = col;

            int count = lr.positionCount;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float u = 1f - t;
                Vector2 pt = u * u * p0 + 2f * u * t * mid + t * t * p2;
                lr.SetPosition(i, pt);
            }
        }
    }
}

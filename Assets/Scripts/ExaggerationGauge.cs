using UnityEngine;
using UnityEngine.Events;

public class ExaggerationGauge : MonoBehaviour
{
    [Header("Gauge Settings")]
    public float targetGauge = 100f;
    public float currentGauge = 0f;
    public int currentStage = 1;

    [Header("Control Scoring Tuning")]
    public float decayRate = 2.5f; // 조작하지 않을 때 게이지 감소 속도
    public bool isPaused;

    [Header("Dialogue Integration")]
    public DialogueEventBus dialogueEventBus;

    [Header("Events")]
    public UnityEvent onStageCleared;

    private bool stageCleared;
    private float clearTimer;

    void Awake()
    {
        if (dialogueEventBus == null) dialogueEventBus = FindFirstObjectByType<DialogueEventBus>();
        if (dialogueEventBus != null)
        {
            dialogueEventBus.Register("PauseGauge", _ => isPaused = true);
            dialogueEventBus.Register("ResumeGauge", _ => isPaused = false);
        }
    }

    void Update()
    {
        if (stageCleared)
        {
            clearTimer -= Time.deltaTime;
            if (clearTimer <= 0f)
            {
                AdvanceStage();
            }
            return;
        }

        if (!isPaused)
        {
            currentGauge = Mathf.Max(0f, currentGauge - decayRate * Time.deltaTime);
        }
    }

    public void AddControlScore(float amount)
    {
        if (stageCleared || amount <= 0f) return;

        currentGauge = Mathf.Min(targetGauge, currentGauge + amount);

        if (currentGauge >= targetGauge)
        {
            stageCleared = true;
            clearTimer = 1.5f;
            onStageCleared?.Invoke();
            Debug.Log($"Stage {currentStage} Clear!");
        }
    }

    void AdvanceStage()
    {
        currentStage++;
        currentGauge = 0f;
        targetGauge *= 1.25f;
        stageCleared = false;
    }

    void OnGUI()
    {
        float barWidth = 320f;
        float barHeight = 26f;
        float x = (Screen.width - barWidth) * 0.5f;
        float y = 20f;

        GUI.Box(new Rect(x - 6f, y - 6f, barWidth + 12f, barHeight + 36f), "");

        float ratio = targetGauge > 0f ? Mathf.Clamp01(currentGauge / targetGauge) : 0f;
        GUI.color = Color.Lerp(new Color(0.3f, 0.8f, 1f), new Color(1f, 0.35f, 0.6f), ratio);
        GUI.Box(new Rect(x, y, barWidth * ratio, barHeight), "");
        GUI.color = Color.white;

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = 14
        };
        GUI.Label(new Rect(x, y, barWidth, barHeight),
            $"STAGE {currentStage}  |  {currentGauge:F0} / {targetGauge:F0}", style);

        if (stageCleared)
        {
            var clearStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 28
            };
            GUI.color = Color.yellow;
            GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 50f),
                $"STAGE {currentStage} CLEAR!", clearStyle);
            GUI.color = Color.white;
        }
    }
}

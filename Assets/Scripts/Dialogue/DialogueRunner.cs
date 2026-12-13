using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class DialogueRunner : MonoBehaviour
{
    [Header("References")]
    public DialogueEventBus eventBus;
    public TextAsset initialDialogue;
    public string initialResourcePath;

    [Header("Display Settings")]
    public bool useBuiltInGui = true;
    public float charactersPerSecond = 40f;

    [Header("Events")]
    public UnityEvent onDialogueStarted;
    public UnityEvent<DialogueLine> onLineShown;
    public UnityEvent onDialogueEnded;

    public bool IsPlaying { get; private set; }

    private Coroutine runningCoroutine;
    private DialogueLine currentLine;
    private string visibleText = string.Empty;
    private bool isTyping;
    private bool skipTypingRequested;

    void Awake()
    {
        if (eventBus == null) eventBus = GetComponent<DialogueEventBus>();
    }

    void Start()
    {
        if (initialDialogue != null)
        {
            StartDialogue(initialDialogue);
        }
        else if (!string.IsNullOrEmpty(initialResourcePath))
        {
            var asset = Resources.Load<TextAsset>(initialResourcePath);
            if (asset != null) StartDialogue(asset);
        }
    }

    public void StartDialogue(TextAsset jsonAsset)
    {
        if (jsonAsset == null)
        {
            Debug.LogWarning("[DialogueRunner] jsonAsset이 비어 있습니다.");
            return;
        }
        StartDialogueFromJson(jsonAsset.text);
    }

    public void StartDialogueFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;

        DialogueSequence sequence = JsonUtility.FromJson<DialogueSequence>(json);
        if (sequence == null || sequence.lines == null || sequence.lines.Length == 0)
        {
            Debug.LogWarning("[DialogueRunner] 유효한 대화 데이터를 파싱하지 못했습니다.");
            return;
        }

        if (runningCoroutine != null)
        {
            StopCoroutine(runningCoroutine);
        }
        runningCoroutine = StartCoroutine(RunSequence(sequence));
    }

    private IEnumerator RunSequence(DialogueSequence sequence)
    {
        IsPlaying = true;
        currentLine = null;
        visibleText = string.Empty;
        onDialogueStarted?.Invoke();

        // 시작 프레임 입력과 겹치지 않도록 한 프레임 대기
        yield return null;

        foreach (var line in sequence.lines)
        {
            if (line == null) continue;

            // 1. 대화 시작 전 인게임 이벤트 실행
            if (eventBus != null && line.beforeEvents != null && line.beforeEvents.Length > 0)
            {
                yield return StartCoroutine(eventBus.ExecuteEvents(line.beforeEvents));
            }

            // 2. 현재 대사 표시 및 타자기 연출
            currentLine = line;
            onLineShown?.Invoke(line);
            yield return StartCoroutine(TypeTextRoutine(line.text ?? string.Empty));

            // 3. 플레이어의 다음 진행 입력 대기
            yield return StartCoroutine(WaitForAdvanceInput());

            // 4. 대화 종료 후 인게임 이벤트 실행
            if (eventBus != null && line.afterEvents != null && line.afterEvents.Length > 0)
            {
                yield return StartCoroutine(eventBus.ExecuteEvents(line.afterEvents));
            }
        }

        currentLine = null;
        visibleText = string.Empty;
        IsPlaying = false;
        runningCoroutine = null;
        onDialogueEnded?.Invoke();
    }

    private IEnumerator TypeTextRoutine(string fullText)
    {
        isTyping = true;
        skipTypingRequested = false;

        if (charactersPerSecond <= 0f || string.IsNullOrEmpty(fullText))
        {
            visibleText = fullText;
            isTyping = false;
            yield break;
        }

        float elapsed = 0f;
        int totalChars = fullText.Length;

        while (true)
        {
            if (WasAdvancePressedThisFrame() || skipTypingRequested)
            {
                visibleText = fullText;
                break;
            }

            elapsed += Time.deltaTime;
            int charCount = Mathf.Clamp(Mathf.FloorToInt(elapsed * charactersPerSecond), 0, totalChars);
            visibleText = fullText.Substring(0, charCount);

            if (charCount >= totalChars) break;
            yield return null;
        }

        isTyping = false;
        // 타이핑 스킵에 쓰인 입력이 곧바로 다음 대사로 넘어가지 않도록 한 프레임 대기
        yield return null;
    }

    private IEnumerator WaitForAdvanceInput()
    {
        while (!WasAdvancePressedThisFrame())
        {
            yield return null;
        }
    }

    private bool WasAdvancePressedThisFrame()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        if (Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            return true;

        return false;
    }

    void OnGUI()
    {
        if (!useBuiltInGui || !IsPlaying || currentLine == null) return;

        float boxWidth = Mathf.Min(760f, Screen.width - 80f);
        float boxHeight = 130f;
        float x = (Screen.width - boxWidth) * 0.5f;
        float y = Screen.height - boxHeight - 28f;

        GUI.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        GUI.Box(new Rect(x, y, boxWidth, boxHeight), "");
        GUI.color = Color.white;

        if (!currentLine.isNarration && !string.IsNullOrEmpty(currentLine.speakerName))
        {
            float nameWidth = 200f;
            float nameHeight = 32f;
            GUI.color = new Color(0.18f, 0.22f, 0.32f, 0.95f);
            GUI.Box(new Rect(x + 12f, y - nameHeight + 4f, nameWidth, nameHeight), "");
            GUI.color = Color.white;

            var nameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 15
            };
            GUI.Label(new Rect(x + 12f, y - nameHeight + 4f, nameWidth, nameHeight), currentLine.speakerName, nameStyle);
        }

        var textStyle = new GUIStyle(GUI.skin.label)
        {
            wordWrap = true,
            fontSize = 18,
            alignment = currentLine.isNarration ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft,
            fontStyle = currentLine.isNarration ? FontStyle.Italic : FontStyle.Normal
        };
        GUI.color = currentLine.isNarration ? new Color(0.88f, 0.9f, 0.95f) : Color.white;
        GUI.Label(new Rect(x + 22f, y + 18f, boxWidth - 44f, boxHeight - 44f), visibleText, textStyle);

        if (!isTyping)
        {
            var hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.LowerRight,
                fontSize = 12
            };
            GUI.color = new Color(1f, 0.9f, 0.5f, 0.9f);
            GUI.Label(new Rect(x + 16f, y + boxHeight - 28f, boxWidth - 32f, 20f), "▼ 클릭 / Space", hintStyle);
        }
        GUI.color = Color.white;
    }
}

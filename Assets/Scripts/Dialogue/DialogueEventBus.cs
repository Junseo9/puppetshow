using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class DialogueEventBus : MonoBehaviour
{
    [Serializable]
    public class NamedUnityEvent
    {
        public string eventId;
        public UnityEvent<string> onInvoke;
    }

    [Header("Optional Inspector Event Bindings")]
    public List<NamedUnityEvent> inspectorEvents = new();

    private readonly Dictionary<string, Func<string[], IEnumerator>> asyncHandlers = new();
    private readonly Dictionary<string, Action<string[]>> syncHandlers = new();

    void Awake()
    {
        Register("Wait", WaitRoutine);
        Register("Log", args =>
        {
            string msg = args != null && args.Length > 0 ? string.Join(" ", args) : "(empty)";
            Debug.Log($"[DialogueEvent] {msg}");
        });
    }

    public void Register(string id, Action<string[]> handler)
    {
        if (string.IsNullOrEmpty(id) || handler == null) return;
        syncHandlers[id] = handler;
    }

    public void Register(string id, Func<string[], IEnumerator> routineHandler)
    {
        if (string.IsNullOrEmpty(id) || routineHandler == null) return;
        asyncHandlers[id] = routineHandler;
    }

    public void Unregister(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        syncHandlers.Remove(id);
        asyncHandlers.Remove(id);
    }

    public IEnumerator ExecuteEvents(DialogueEventData[] events)
    {
        if (events == null || events.Length == 0) yield break;

        foreach (var evt in events)
        {
            if (evt == null || string.IsNullOrEmpty(evt.id)) continue;

            if (asyncHandlers.TryGetValue(evt.id, out var routine))
            {
                IEnumerator enumerator = routine.Invoke(evt.args);
                if (enumerator != null)
                {
                    if (evt.wait)
                    {
                        yield return StartCoroutine(enumerator);
                    }
                    else
                    {
                        StartCoroutine(enumerator);
                    }
                }
                continue;
            }

            if (syncHandlers.TryGetValue(evt.id, out var action))
            {
                action.Invoke(evt.args);
                continue;
            }

            bool matchedInspector = false;
            string firstArg = evt.args != null && evt.args.Length > 0 ? evt.args[0] : string.Empty;
            foreach (var binding in inspectorEvents)
            {
                if (binding.eventId == evt.id)
                {
                    binding.onInvoke?.Invoke(firstArg);
                    matchedInspector = true;
                }
            }

            if (!matchedInspector)
            {
                Debug.LogWarning($"[DialogueEventBus] 등록되지 않은 이벤트 ID: {evt.id}");
            }
        }
    }

    private IEnumerator WaitRoutine(string[] args)
    {
        float seconds = 1f;
        if (args != null && args.Length > 0)
        {
            float.TryParse(args[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out seconds);
        }
        yield return new WaitForSeconds(Mathf.Max(0f, seconds));
    }
}

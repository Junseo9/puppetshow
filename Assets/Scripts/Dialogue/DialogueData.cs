    using System;

    [Serializable]
    public class DialogueSequence
    {
        public string dialogueId;
        public DialogueLine[] lines;
    }

    [Serializable]
    public class DialogueLine
    {
        public string speakerId;
        public string speakerName;
        public bool isNarration;
        public string text;
        public DialogueEventData[] beforeEvents;
        public DialogueEventData[] afterEvents;
    }

    [Serializable]
    public class DialogueEventData
    {
        public string id;
        public string[] args;
        public bool wait;
    }

using System;
using System.Collections.Generic;
using UnityEngine;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.Dialogue
{
    public enum DialogueSpeakerType
    {
        Npc = 0,
        MainPlayer = 1
    }

    [Serializable]
    public struct DialogueLine
    {
        public DialogueSpeakerType speakerType;
        public string speakerNameOverride;
        [TextArea(2, 5)] public string text;
        [Tooltip("Optional Animator trigger played on the NPC during this line (e.g. Talk, TalkGestures, Point, Wave, Bow).")]
        public string npcAnimationTrigger;
        [Tooltip("Optional voice-over audio key under Resources/ElJemAudio/Voices/ played with this line.")]
        public string voiceClipKey;
        [Tooltip("If true, concludes a historical flashback after this dialogue finishes.")]
        public bool concludesFlashback;
    }

    /// <summary>
    /// Reusable ScriptableObject holding structured dialogue lines for NPCs.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "El Jem/Dialogue/Dialogue Sequence")]
    public class DialogueData : ScriptableObject
    {
        public string dialogueId;
        public HistoricalPeriod period = HistoricalPeriod.Modern2026;
        public List<DialogueLine> lines = new List<DialogueLine>();
        public string repeatGreetingLine = "May the stones of Thysdrus speak clearly to you.";
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

public enum DialogueSide { Left, Right }

[Serializable]
public class DialogueLine
{
    [Tooltip("Which side of the screen is talking. The bubble, portrait highlight and audio pan all follow this.")]
    public DialogueSide speaker;
    [TextArea(2, 6)] public string text;
    [Tooltip("Voice clip. The bubble stays active for as long as the clip plays.")]
    public AudioClip clip;
    [Tooltip("Silent beat before this line starts (seconds).")]
    public float delayBefore = 0f;
    [Tooltip("0 = use the clip's length (or estimate from the text if there is no clip).")]
    public float durationOverride = 0f;
}

[CreateAssetMenu(menuName = "Rumble/Conversation", fileName = "NewConversation")]
public class ConversationData : ScriptableObject
{
    public string title = "New Conversation";

    [Header("Cast")]
    public PlayerData leftCharacter;
    public PlayerData rightCharacter;

    [Header("Presentation")]
    [Tooltip("Optional. Replaces the Background image while this conversation plays.")]
    public Sprite background;
    [Tooltip("Pause between one line ending and the next starting.")]
    public float lineGap = 0.35f;

    [Header("Script")]
    public List<DialogueLine> lines = new List<DialogueLine>();

    public float GetLineDuration(DialogueLine line, float fallbackCharsPerSecond, float minDuration)
    {
        if (line.durationOverride > 0f) return line.durationOverride;
        if (line.clip != null) return line.clip.length;
        return Mathf.Max(minDuration, line.text.Length / Mathf.Max(1f, fallbackCharsPerSecond));
    }
}

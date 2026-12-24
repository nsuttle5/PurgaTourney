using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ConversationPlayer : MonoBehaviour
{
    [Header("Conversation")]
    public ConversationData conversation;
    [Tooltip("Remove the bubbles when you press Stop.")]
    public bool clearOnStop = true;

    [Header("Characters")]
    public Image leftImage;
    public Image rightImage;
    [Tooltip("Optional name labels under each portrait.")]
    public TMP_Text leftNameLabel;
    public TMP_Text rightNameLabel;
    [Tooltip("Optional. Swapped for the conversation's background sprite if it has one.")]
    public Image backgroundImage;
    [Range(0.2f, 1f)] public float inactiveCharacterBrightness = 0.6f;
    public float speakerScale = 1.05f;

    [Header("Dialogue Area")]
    [Tooltip("The empty rect in the middle of the screen. Bubbles are created inside it.")]
    public RectTransform dialogueBox;
    public SpeechBubble bubblePrefab;
    [Range(0.4f, 1f)] public float maxBubbleWidthFraction = 0.8f;
    public float sideInset = 10f;
    public float bottomInset = 10f;
    public float bubbleSpacing = 12f;
    [Range(0f, 1f)] public float inactiveBubbleAlpha = 0.35f;

    [Header("Controls")]
    public Button playButton;
    public TMP_Text playButtonLabel;
    public string playText = "Play";
    public string stopText = "Stop";

    [Header("Audio")]
    [Tooltip("Created automatically if empty.")]
    public AudioSource audioSource;
    [Tooltip("How far left/right the voices are panned (0 = centre).")]
    [Range(0f, 1f)] public float stereoPan = 0.35f;

    [Header("Timing")]
    [Tooltip("Used only for lines that have no voice clip.")]
    public float fallbackCharsPerSecond = 15f;
    public float minLineDuration = 1.2f;
    public bool typewriter = true;
    [Tooltip("The text is fully revealed at this fraction of the line's duration.")]
    [Range(0.3f, 1f)] public float typewriterFraction = 0.85f;

    [Header("Events")]
    public UnityEvent onStarted;
    public UnityEvent onFinished;

    public bool IsPlaying { get; private set; }

    readonly List<SpeechBubble> bubbles = new List<SpeechBubble>();
    SpeechBubble current;
    Coroutine routine;
    int speaking = -1; // -1 none, 0 left, 1 right
    Color leftBase = Color.white, rightBase = Color.white;

    void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (leftImage != null) leftBase = leftImage.color;
        if (rightImage != null) rightBase = rightImage.color;
        if (playButton != null) playButton.onClick.AddListener(Toggle);
    }

    void Start()
    {
        ApplyConversationVisuals();
        UpdateButton();
    }

    void OnDisable() { if (IsPlaying) Stop(); }


    public void Toggle()
    {
        if (IsPlaying) Stop();
        else Play();
    }

    public void SetConversation(ConversationData data)
    {
        if (IsPlaying) Stop();
        conversation = data;
        ClearBubbles();
        ApplyConversationVisuals();
    }

    public void Play()
    {
        if (conversation == null || bubblePrefab == null || dialogueBox == null)
        {
            Debug.LogWarning("ConversationPlayer: assign a Conversation, Bubble Prefab and Dialogue Box.", this);
            return;
        }
        if (IsPlaying) Stop();

        ApplyConversationVisuals();
        ClearBubbles();
        routine = StartCoroutine(Run());
    }

    public void Stop()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        IsPlaying = false;
        speaking = -1;
        if (audioSource != null) audioSource.Stop();

        if (clearOnStop) ClearBubbles();
        else if (current != null) current.SetHighlighted(false, inactiveBubbleAlpha);

        UpdateButton();
    }

    IEnumerator Run()
    {
        IsPlaying = true;
        UpdateButton();
        onStarted?.Invoke();

        foreach (DialogueLine line in conversation.lines)
        {
            if (line.delayBefore > 0f) yield return new WaitForSecondsRealtime(line.delayBefore);

            float duration = conversation.GetLineDuration(line, fallbackCharsPerSecond, minLineDuration);
            BeginLine(line, duration);

            yield return new WaitForSecondsRealtime(duration + conversation.lineGap);
        }

        // Finished: dim the last bubble and reset
        if (current != null) current.SetHighlighted(false, inactiveBubbleAlpha);
        speaking = -1;
        IsPlaying = false;
        routine = null;
        UpdateButton();
        onFinished?.Invoke();
    }

    void BeginLine(DialogueLine line, float duration)
    {
        bool right = line.speaker == DialogueSide.Right;
        speaking = right ? 1 : 0;
        PlayerData who = right ? conversation.rightCharacter : conversation.leftCharacter;

        if (current != null) current.SetHighlighted(false, inactiveBubbleAlpha);

        SpeechBubble bubble = Instantiate(bubblePrefab, dialogueBox);
        Color bubbleColor = who != null ? who.bubbleColor : new Color(0.12f, 0.15f, 0.16f, 0.9f);
        Color textColor = who != null ? who.bubbleTextColor : Color.white;
        bubble.Setup(line.text, bubbleColor, textColor, dialogueBox.rect.width * maxBubbleWidthFraction, right, sideInset, typewriter);

        bubbles.Add(bubble);
        current = bubble;
        Relayout();

        if (typewriter) bubble.StartReveal(duration * typewriterFraction);

        // Voice: the bubble stays active for exactly the clip's length (see GetLineDuration)
        audioSource.Stop();
        if (line.clip != null)
        {
            audioSource.clip = line.clip;
            audioSource.panStereo = right ? stereoPan : -stereoPan;
            audioSource.Play();
        }
    }

    void Relayout()
    {
        float boxHeight = dialogueBox.rect.height;
        float y = bottomInset;

        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            SpeechBubble b = bubbles[i];
            if (b == null) { bubbles.RemoveAt(i); continue; }

            bool isNewest = i == bubbles.Count - 1;
            if (!isNewest && y + b.Height > boxHeight)
            {
                // This bubble and everything older no longer fits: let them float up and fade out
                for (int j = i; j >= 0; j--)
                {
                    if (bubbles[j] == null) continue;
                    bubbles[j].SetTargetY(y);
                    bubbles[j].Dismiss();
                }
                bubbles.RemoveRange(0, i + 1);
                break;
            }

            b.SetTargetY(y);
            y += b.Height + bubbleSpacing;
        }
    }

    void ClearBubbles()
    {
        foreach (var b in bubbles) if (b != null) Destroy(b.gameObject);
        bubbles.Clear();
        current = null;
    }


    void ApplyConversationVisuals()
    {
        if (conversation == null) return;
        ApplyCharacter(leftImage, leftNameLabel, conversation.leftCharacter);
        ApplyCharacter(rightImage, rightNameLabel, conversation.rightCharacter);
        if (backgroundImage != null && conversation.background != null) backgroundImage.sprite = conversation.background;
    }

    void ApplyCharacter(Image image, TMP_Text nameLabel, PlayerData data)
    {
        if (image != null)
        {
            image.gameObject.SetActive(data != null);
            if (data != null && data.portrait != null)
            {
                image.sprite = data.portrait;
                image.preserveAspect = true;
            }
        }
        if (nameLabel != null) nameLabel.text = data != null ? data.displayName : "";
    }

    void UpdateButton()
    {
        if (playButtonLabel != null) playButtonLabel.text = IsPlaying ? stopText : playText;
    }

    void Update()
    {
        AnimateCharacter(leftImage, leftBase, speaking == 0);
        AnimateCharacter(rightImage, rightBase, speaking == 1);
    }

    // The speaker is full brightness and slightly larger; the listener dims while a conversation plays
    void AnimateCharacter(Image image, Color baseColor, bool isSpeaking)
    {
        if (image == null) return;

        bool dim = IsPlaying && !isSpeaking;
        Color target = dim ? baseColor * inactiveCharacterBrightness : baseColor;
        target.a = baseColor.a;
        float scaleTarget = (IsPlaying && isSpeaking) ? speakerScale : 1f;

        float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
        image.color = Color.Lerp(image.color, target, k);
        float s = Mathf.Lerp(image.rectTransform.localScale.x, scaleTarget, k);
        image.rectTransform.localScale = new Vector3(s, s, 1f);
    }
}

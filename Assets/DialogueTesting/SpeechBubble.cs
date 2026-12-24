using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class SpeechBubble : MonoBehaviour
{
    public RectTransform bubbleRect;
    public Image background;
    public TMP_Text label;
    public CanvasGroup group;

    [Header("Look")]
    [Tooltip("Space between the bubble edge and the text (x = left/right, y = top/bottom).")]
    public Vector2 padding = new Vector2(16f, 10f);
    [Tooltip("1 = rectangular bubble. About 1.35 for an oval, so the corners of the text stay inside the curve.")]
    [Range(1f, 1.6f)] public float shapeFit = 1f;
    [Tooltip("Height of the speech tail at the bottom of your sprite. Adds space below the text so it sits in the round part.")]
    public float tailHeight = 0f;
    [Tooltip("Mirror the bubble for right-side speakers so the tail points at them. Needs the Background Image to be a CHILD of this object.")]
    public bool mirrorForRightSide = true;
    public float fadeSpeed = 6f;
    public float moveSpeed = 10f;

    float targetAlpha = 1f;
    Vector2 targetPos;
    bool dismissed;
    Coroutine reveal;

    public float Height => bubbleRect.sizeDelta.y;

    void Awake() => AutoAssign();
    void Reset() => AutoAssign();

    void AutoAssign()
    {
        if (bubbleRect == null) bubbleRect = (RectTransform)transform;
        if (background == null) background = GetComponent<Image>();
        if (background == null) background = GetComponentInChildren<Image>();
        if (group == null) group = GetComponent<CanvasGroup>();
        if (label == null) label = GetComponentInChildren<TMP_Text>();
    }

    public void Setup(string text, Color bubbleColor, Color textColor, float maxWidth, bool rightSide, float sideInset, bool hideForTypewriter)
    {
        AutoAssign();
        background.color = bubbleColor;
        label.color = textColor;
        label.text = text;

        label.enableAutoSizing = false;
        label.maxVisibleCharacters = 99999;   // measure with everything visible

        // Measure the text as TextMeshPro actually draws it (more reliable than predicting it), using the full text,
        // so the bubble is the right size from the first frame and never resizes while typing
        float maxTextWidth = Mathf.Max(20f, (maxWidth - padding.x * 2f) / shapeFit);
        var labelRect = label.rectTransform;
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0.5f, 0.5f);

        labelRect.sizeDelta = new Vector2(maxTextWidth, 2000f);          // tall, so nothing is clipped while measuring
        label.ForceMeshUpdate();
        float textWidth = Mathf.Min(Mathf.Ceil(label.GetRenderedValues(false).x) + 6f, maxTextWidth);

        labelRect.sizeDelta = new Vector2(textWidth, 2000f);             // re-measure the height at the final width
        label.ForceMeshUpdate();
        float textHeight = Mathf.Ceil(label.GetRenderedValues(false).y);

        labelRect.sizeDelta = new Vector2(textWidth, textHeight);
        labelRect.anchoredPosition = new Vector2(0f, tailHeight * 0.5f); // keep the text above the tail

        bubbleRect.sizeDelta = new Vector2(textWidth * shapeFit + padding.x * 2f,
                                           textHeight * shapeFit + padding.y * 2f + tailHeight);

        if (hideForTypewriter) label.maxVisibleCharacters = 0;

        // Point the tail at the speaker
        if (background.rectTransform != bubbleRect)
            background.rectTransform.localScale = new Vector3(mirrorForRightSide && rightSide ? -1f : 1f, 1f, 1f);

        // Hug the left or right edge of the dialogue box, bottom-anchored so bubbles stack upward
        Vector2 anchor = new Vector2(rightSide ? 1f : 0f, 0f);
        bubbleRect.anchorMin = bubbleRect.anchorMax = bubbleRect.pivot = anchor;
        float x = rightSide ? -sideInset : sideInset;

        // Start just below the box and glide up; pop in from slightly small
        bubbleRect.anchoredPosition = new Vector2(x, -bubbleRect.sizeDelta.y - 20f);
        targetPos = bubbleRect.anchoredPosition;
        bubbleRect.localScale = Vector3.one * 0.85f;
        group.alpha = 0f;
        targetAlpha = 1f;
        SetSideX(x);
    }

    float sideX;
    void SetSideX(float x) => sideX = x;

    public void SetTargetY(float y) => targetPos = new Vector2(sideX, y);

    public void SetHighlighted(bool active, float inactiveAlpha)
    {
        if (!dismissed) targetAlpha = active ? 1f : inactiveAlpha;
    }

    public void Dismiss()
    {
        dismissed = true;
        targetAlpha = 0f;
    }


    public void StartReveal(float seconds)
    {
        if (reveal != null) StopCoroutine(reveal);
        reveal = StartCoroutine(RevealRoutine(Mathf.Max(0.05f, seconds)));
    }

    IEnumerator RevealRoutine(float seconds)
    {
        label.ForceMeshUpdate();
        int total = label.textInfo.characterCount;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            label.maxVisibleCharacters = Mathf.CeilToInt(total * Mathf.Clamp01(t / seconds));
            yield return null;
        }
        label.maxVisibleCharacters = 99999;
        reveal = null;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeSpeed * dt);
        bubbleRect.anchoredPosition = Vector2.Lerp(bubbleRect.anchoredPosition, targetPos, 1f - Mathf.Exp(-moveSpeed * dt));

        float s = Mathf.Lerp(bubbleRect.localScale.x, 1f, 1f - Mathf.Exp(-14f * dt));
        bubbleRect.localScale = new Vector3(s, s, 1f);

        if (dismissed && group.alpha <= 0.01f) Destroy(gameObject);
    }
}
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpeechBubble : MonoBehaviour
{
    public RectTransform bubbleRect;
    public Image background;
    public TMP_Text label;
    public CanvasGroup group;

    [Header("Look")]
    [Tooltip("Space between the bubble edge and the text (x = left/right, y = top/bottom).")]
    public Vector2 padding = new Vector2(20f, 12f);
    public float fadeSpeed = 6f;
    public float moveSpeed = 10f;

    LayoutElement labelLayout;
    float targetAlpha = 1f;
    Vector2 targetPos;
    float sideX;
    bool dismissed;
    Coroutine reveal;

    public float Height => bubbleRect.rect.height;

    void Awake() => AutoAssign();
    void Reset() => AutoAssign();

    void AutoAssign()
    {
        if (bubbleRect == null) bubbleRect = (RectTransform)transform;
        if (background == null) background = GetComponent<Image>();
        if (background == null) background = GetComponentInChildren<Image>();
        if (group == null) group = GetComponent<CanvasGroup>();
        if (label == null) label = GetComponentInChildren<TMP_Text>();

        // The bubble grows to fit whatever is inside it
        var layout = GetOrAdd<VerticalLayoutGroup>(gameObject);
        layout.padding = new RectOffset(Mathf.RoundToInt(padding.x), Mathf.RoundToInt(padding.x),
                                        Mathf.RoundToInt(padding.y), Mathf.RoundToInt(padding.y));
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = GetOrAdd<ContentSizeFitter>(gameObject);
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        labelLayout = GetOrAdd<LayoutElement>(label.gameObject);
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.Center;

        // If the background sprite lives on a child, keep the layout from squashing it
        if (background != null && background.transform != transform)
        {
            GetOrAdd<LayoutElement>(background.gameObject).ignoreLayout = true;
            var r = background.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    public void Setup(string text, Color bubbleColor, Color textColor, float maxWidth, bool rightSide, float sideInset, bool hideForTypewriter)
    {
        AutoAssign();
        background.color = bubbleColor;
        label.color = textColor;
        label.text = text;
        label.maxVisibleCharacters = 99999;   // lay out with the FULL text, so the bubble never resizes while typing

        // As wide as the text wants, but never wider than the space allowed (then it wraps onto more lines)
        float maxTextWidth = Mathf.Max(20f, maxWidth - padding.x * 2f);
        float wanted = label.GetPreferredValues(text, 100000f, 0f).x;
        labelLayout.preferredWidth = Mathf.Min(Mathf.Ceil(wanted) + 4f, maxTextWidth);
        labelLayout.flexibleWidth = 0f;

        // Hug the left or right edge of the dialogue box, bottom-anchored so bubbles stack upward
        Vector2 anchor = new Vector2(rightSide ? 1f : 0f, 0f);
        bubbleRect.anchorMin = bubbleRect.anchorMax = bubbleRect.pivot = anchor;
        sideX = rightSide ? -sideInset : sideInset;

        LayoutRebuilder.ForceRebuildLayoutImmediate(bubbleRect);

        if (hideForTypewriter) label.maxVisibleCharacters = 0;

        // Start just below the box and glide up; pop in from slightly small
        bubbleRect.anchoredPosition = new Vector2(sideX, -Height - 20f);
        targetPos = bubbleRect.anchoredPosition;
        bubbleRect.localScale = Vector3.one * 0.85f;
        group.alpha = 0f;
        targetAlpha = 1f;
    }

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
using System;
using System.Collections;
using UnityEngine;

public class SoulDissolve : MonoBehaviour
{
    public Renderer[] renderers;          // Auto-filled from children if empty
    public float duration = 1f;

    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
    MaterialPropertyBlock block;

    void Awake()
    {
        if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    public void DissolveOut(Action onDone = null) { StopAllCoroutines(); StartCoroutine(Run(0f, 1f, onDone)); }
    public void FormIn(Action onDone = null)      { StopAllCoroutines(); StartCoroutine(Run(1f, 0f, onDone)); }

    IEnumerator Run(float from, float to, Action onDone)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            Apply(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        Apply(to);
        onDone?.Invoke();
    }

    void Apply(float value)
    {
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetFloat(DissolveId, value);
            r.SetPropertyBlock(block);
        }
    }
}

using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Short on-screen message that fades out. Call Show("text").</summary>
public class Toast : MonoBehaviour
{
    public CanvasGroup group;
    public TMP_Text text;
    [Min(0.1f)] public float duration = 2.5f;

    private Coroutine routine;

    private void Awake()
    {
        if (group != null) group.alpha = 0f;
    }

    public void Show(string message)
    {
        if (text == null || group == null) return;
        text.text = message;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        group.alpha = 1f;
        yield return new WaitForSecondsRealtime(duration);
        for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / 0.4f;
            yield return null;
        }
        group.alpha = 0f;
    }
}

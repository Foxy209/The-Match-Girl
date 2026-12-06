using System.Collections;
using TMPro;
using UnityEngine;


[ExecuteAlways]
[RequireComponent(typeof(CanvasGroup))]
public class SubtitleUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private float fadeSpeed = 10f;   

    private CanvasGroup group;
    private float targetAlpha;
    private Coroutine timedRoutine;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (Application.isPlaying)
        {
            group.alpha = 0f;
            targetAlpha = 0f;
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || group == null) return;
        group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
    }

    
    public void Show(string text)
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (label != null && label.text != text) label.text = text;
        targetAlpha = 1f;
        if (!Application.isPlaying) group.alpha = 1f;   
    }

    
    public void Hide()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        targetAlpha = 0f;
        if (!Application.isPlaying) group.alpha = 0f;
    }

    
    public void ShowFor(string text, float seconds)
    {
        if (timedRoutine != null) StopCoroutine(timedRoutine);
        timedRoutine = StartCoroutine(ShowRoutine(text, seconds));
    }

    private IEnumerator ShowRoutine(string text, float seconds)
    {
        Show(text);
        yield return new WaitForSecondsRealtime(seconds);
        Hide();
        timedRoutine = null;
    }
}

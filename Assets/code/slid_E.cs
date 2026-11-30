using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class slide_E : MonoBehaviour
{
    [SerializeField] private float fadeTime = 0.15f;
    private CanvasGroup group;
    private float t;

    private void Awake() { group = GetComponent<CanvasGroup>(); }

    private void OnEnable()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        t = 0f;
        group.alpha = 0f;
    }

    private void Update()
    {
        if (t >= 1f) return;
        t += Time.unscaledDeltaTime / fadeTime;
        group.alpha = Mathf.Clamp01(t);
    }
}
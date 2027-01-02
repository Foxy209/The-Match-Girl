using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


[RequireComponent(typeof(Button))]
public class UIButtonFx : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [Header("Что красить")]
    [SerializeField] private Graphic background;
    [SerializeField] private TMP_Text label;

    [Header("Цвета (ледяной стиль)")]
    [SerializeField] private Color normalColor = new Color(0.75f, 0.89f, 0.95f, 1f);    // #BFE3F2
    [SerializeField] private Color hoverColor = new Color(0.92f, 0.97f, 1f, 1f);        // #EBF8FF
    [SerializeField] private Color pressedColor = new Color(0.56f, 0.77f, 0.86f, 1f);   // #8FC4DB
    [SerializeField] private Color disabledColor = new Color(0.45f, 0.55f, 0.6f, 0.6f);
    [SerializeField] private Color labelNormal = new Color(0.04f, 0.10f, 0.14f, 1f);
    [SerializeField] private Color labelHover = Color.black;

    [Header("Движение")]
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float pressedScale = 0.96f;
    [SerializeField] private float speed = 14f;

    [Header("Звуки")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private Button button;
    private bool hovering;
    private bool pressed;
    private Vector3 baseScale = Vector3.one;   

    private void Awake()
    {
        button = GetComponent<Button>();
        if (background == null) background = GetComponent<Graphic>();

        baseScale = transform.localScale;   

        if (audioSource != null) audioSource.ignoreListenerPause = true;   
    }

    private void OnEnable()
    {
        hovering = false;
        pressed = false;
        transform.localScale = baseScale;
        ApplyColors(1f);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        float factor = 1f;
        if (button.interactable) factor = pressed ? pressedScale : (hovering ? hoverScale : 1f);

        
        Vector3 target = baseScale * factor;
        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-speed * dt));

        ApplyColors(1f - Mathf.Exp(-speed * dt));
    }

    private void ApplyColors(float blend)
    {
        Color bgTarget;
        Color labelTarget;

        if (!button.interactable)
        {
            bgTarget = disabledColor;
            labelTarget = labelNormal;
        }
        else if (pressed)
        {
            bgTarget = pressedColor;
            labelTarget = labelHover;
        }
        else if (hovering)
        {
            bgTarget = hoverColor;
            labelTarget = labelHover;
        }
        else
        {
            bgTarget = normalColor;
            labelTarget = labelNormal;
        }

        if (background != null) background.color = Color.Lerp(background.color, bgTarget, blend);
        if (label != null) label.color = Color.Lerp(label.color, labelTarget, blend);
    }

   

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable) return;
        hovering = true;
        Play(hoverClip);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;
        pressed = true;
        Play(clickClip);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
    }

    
    public void OnSelect(BaseEventData eventData)
    {
        hovering = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        hovering = false;
    }

    private void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
    }
}

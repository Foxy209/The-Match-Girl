using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Универсальная зона. Заменяет TriggerEnter и TriggerUsing_on_E.
/// Режим OnEnter: срабатывает, когда игрок вошёл в зону.
/// Режим OnKeyPress: показывает подсказку и срабатывает по кнопке (по умолчанию E).
/// Что именно происходит, настраивается в списке On Activated прямо в Inspector.
/// На объекте должен быть Collider с галочкой Is Trigger.
/// </summary>
[RequireComponent(typeof(Collider))]
public class TriggerZone : MonoBehaviour
{
    public enum Mode { OnEnter, OnKeyPress }

    [Header("Условие")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Mode mode = Mode.OnKeyPress;
    [SerializeField] private KeyCode key = KeyCode.E;
    [SerializeField] private bool oneShot = true;

    [Header("Подсказка (для режима нажатия)")]
    [SerializeField] private GameObject promptUI;     // общий объект подсказки на Canvas
    [SerializeField] private TMP_Text promptText;     // необязательно: текст внутри подсказки
    [SerializeField] private string promptMessage = "Use";

    [Header("Звук (необязательно)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clip;          // если пусто, играет клип из самого AudioSource

    [Header("Что произойдёт")]
    [SerializeField] private UnityEvent onActivated;

    private int insideCount;    // игрок может состоять из нескольких коллайдеров
    private bool used;

    private bool Inside => insideCount > 0;

    private void Update()
    {
        if (mode == Mode.OnKeyPress && Inside && !used && Input.GetKeyDown(key))
            Activate();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag(playerTag)) return;

        insideCount++;
        if (insideCount != 1) return;

        if (mode == Mode.OnEnter) Activate();
        else ShowPrompt(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        insideCount = Mathf.Max(0, insideCount - 1);
        if (insideCount == 0) ShowPrompt(false);
    }

    private void OnDisable()
    {
        if (Inside) ShowPrompt(false);
        insideCount = 0;
    }

    private void Activate()
    {
        if (used) return;

        ShowPrompt(false);
        PlaySound();
        onActivated.Invoke();

        if (oneShot)
        {
            used = true;
            // выключаем только зону, сам объект и его звук остаются
            foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
            insideCount = 0;
        }
    }

    private void PlaySound()
    {
        if (audioSource == null) return;

        if (clip != null) audioSource.PlayOneShot(clip);
        else audioSource.Play();
    }

    private void ShowPrompt(bool show)
    {
        if (promptUI == null) return;

        if (show && promptText != null && !string.IsNullOrEmpty(promptMessage))
            promptText.text = promptMessage;

        promptUI.SetActive(show);
    }
}

using System.Collections;
using UnityEngine;

/// <summary>
/// Набор реплик с субтитрами и голосом. Вызывается из TriggerZone (список On Activated),
/// из кнопок UI и из любых других UnityEvent. Методы без параметров, поэтому видны в Inspector.
///   Play()       - проиграть все реплики по порядку
///   PlayRandom() - проиграть одну случайную (не ту же, что в прошлый раз)
///   Stop()       - прервать
/// Вешать на объект, который не выключается (например, пустой объект Dialogue_...).
/// </summary>
public class DialogueSequence : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        [TextArea(1, 3)] public string text;
        public AudioClip voice;
        [Tooltip("Сколько секунд держать субтитр, если голосового клипа нет")]
        public float duration = 2.5f;
        [Tooltip("Пауза после реплики")]
        public float pauseAfter = 0.3f;
    }

    [SerializeField] private SubtitleUI subtitles;
    [SerializeField] private AudioSource voiceSource;   // Output -> группа Voice в миксере
    [SerializeField] private Line[] lines;
    [Tooltip("Если включено, новый вызов обрывает текущую реплику. Если выключено, пока что-то говорится, новый вызов игнорируется.")]
    [SerializeField] private bool interruptCurrent = true;

    private Coroutine routine;
    private int lastRandomIndex = -1;

    public void Play()
    {
        if (lines == null || lines.Length == 0) return;
        Begin(PlayAll());
    }

    public void PlayRandom()
    {
        if (lines == null || lines.Length == 0) return;

        int index = Random.Range(0, lines.Length);
        if (lines.Length > 1 && index == lastRandomIndex)
            index = (index + 1) % lines.Length;
        lastRandomIndex = index;

        Begin(PlayOne(lines[index]));
    }

    public void Stop()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (voiceSource != null) voiceSource.Stop();
        if (subtitles != null) subtitles.Hide();
    }

    private void Begin(IEnumerator coroutine)
    {
        if (routine != null)
        {
            if (!interruptCurrent) return;
            Stop();
        }
        routine = StartCoroutine(Wrap(coroutine));
    }

    private IEnumerator Wrap(IEnumerator inner)
    {
        yield return inner;
        routine = null;
    }

    private IEnumerator PlayAll()
    {
        foreach (Line line in lines)
            yield return PlayOne(line);
    }

    private IEnumerator PlayOne(Line line)
    {
        if (subtitles != null && !string.IsNullOrEmpty(line.text))
            subtitles.Show(line.text);

        float time = line.duration;
        if (line.voice != null && voiceSource != null)
        {
            voiceSource.clip = line.voice;
            voiceSource.Play();
            time = line.voice.length;
        }

        yield return new WaitForSeconds(time);

        if (subtitles != null) subtitles.Hide();
        if (line.pauseAfter > 0f) yield return new WaitForSeconds(line.pauseAfter);
    }
}

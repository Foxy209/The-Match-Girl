using System.Collections;
using UnityEngine;
using UnityEngine.Events;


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

        [Space]
        [Tooltip("Срабатывает в момент, когда реплика начинается")]
        public UnityEvent onLineStart;
        [Tooltip("Срабатывает, когда реплика закончилась")]
        public UnityEvent onLineEnd;
    }

    [SerializeField] private SubtitleUI subtitles;
    [SerializeField] private AudioSource voiceSource;   
    [SerializeField] private Line[] lines;
    [Tooltip("Если включено, новый вызов обрывает текущую реплику. Если выключено, пока что-то говорится, новый вызов игнорируется.")]
    [SerializeField] private bool interruptCurrent = true;

    [Space]
    [Tooltip("Срабатывает после последней реплики при вызове Play()")]
    [SerializeField] private UnityEvent onSequenceFinished;

    private Coroutine routine;
    private int lastRandomIndex = -1;

    public void Play()
    {
        if (lines == null || lines.Length == 0) return;
        Begin(PlayAll(), true);
    }

    public void PlayRandom()
    {
        if (lines == null || lines.Length == 0) return;

        int index = Random.Range(0, lines.Length);
        if (lines.Length > 1 && index == lastRandomIndex)
            index = (index + 1) % lines.Length;
        lastRandomIndex = index;

        Begin(PlayOne(lines[index]), false);
    }

    public void Stop()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (voiceSource != null) voiceSource.Stop();
        if (subtitles != null) subtitles.Hide();
    }

    private void Begin(IEnumerator coroutine, bool fireFinished)
    {
        if (routine != null)
        {
            if (!interruptCurrent) return;
            Stop();
        }
        routine = StartCoroutine(Wrap(coroutine, fireFinished));
    }

    private IEnumerator Wrap(IEnumerator inner, bool fireFinished)
    {
        yield return inner;
        routine = null;
        if (fireFinished) onSequenceFinished.Invoke();
    }

    private IEnumerator PlayAll()
    {
        foreach (Line line in lines)
            yield return PlayOne(line);
    }

    private IEnumerator PlayOne(Line line)
    {
        line.onLineStart.Invoke();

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
        line.onLineEnd.Invoke();

        if (line.pauseAfter > 0f) yield return new WaitForSeconds(line.pauseAfter);
    }
}

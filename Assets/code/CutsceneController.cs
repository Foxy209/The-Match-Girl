using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using EvolveGames;

/// <summary>
/// Один скрипт для любой кат-сцены на Timeline.
/// Вешается на объект с PlayableDirector (или рядом). Умеет:
///   - заморозить игрока на время сцены и вернуть управление в конце;
///   - включить/выключить наборы объектов в начале и в конце сцены;
///   - переключать именованные группы объектов по сигналу (свет, дома, двери и т.д.);
///   - телепортировать игрока в точку (в конце сцены или по сигналу);
///   - вызвать любые события в начале и в конце.
/// Методы подобраны так, чтобы их можно было вызывать из Signal Receiver (0 или 1 параметр).
/// </summary>
public class CutsceneController : MonoBehaviour
{
    [System.Serializable]
    public class ObjectGroup
    {
        public string name = "group";
        public GameObject[] objects;
    }

    [Header("Основное")]
    [SerializeField] private PlayableDirector director;
    [SerializeField] private bool playOnStart = false;
    [Tooltip("Когда Timeline дошёл до конца, автоматически вызвать EndCutscene()")]
    [SerializeField] private bool endWhenTimelineStops = true;

    [Header("Игрок")]
    [SerializeField] private PlayerController player;
    [Tooltip("Запретить движение игрока, пока идёт сцена")]
    [SerializeField] private bool freezePlayerDuringCutscene = true;
    [Tooltip("Куда переместить игрока в конце сцены (необязательно)")]
    [SerializeField] private Transform endPoint;

    [Header("Начало сцены")]
    [SerializeField] private GameObject[] showOnStart;
    [SerializeField] private GameObject[] hideOnStart;

    [Header("Конец сцены")]
    [SerializeField] private GameObject[] showOnEnd;
    [SerializeField] private GameObject[] hideOnEnd;      // сюда, например, корневой объект кат-сцены

    [Header("Группы объектов (для сигналов)")]
    [SerializeField] private ObjectGroup[] groups;

    [Header("События")]
    [SerializeField] private UnityEvent onStarted;
    [SerializeField] private UnityEvent onFinished;

    private bool running;

    private void Awake()
    {
        if (director == null) director = GetComponent<PlayableDirector>();
    }

    private void OnEnable()
    {
        if (director != null) director.stopped += OnDirectorStopped;
    }

    private void OnDisable()
    {
        if (director != null) director.stopped -= OnDirectorStopped;
    }

    private void Start()
    {
        if (playOnStart) Play();
    }

    private void OnDirectorStopped(PlayableDirector d)
    {
        if (endWhenTimelineStops && running) EndCutscene();
    }

    // ---------- Запуск и конец ----------

    /// <summary>Запустить сцену: применить настройки начала и проиграть Timeline.</summary>
    public void Play()
    {
        BeginCutscene();
        if (director != null) director.Play();
    }

    /// <summary>Только применить настройки начала (если Timeline запускается иначе).</summary>
    public void BeginCutscene()
    {
        if (running) return;
        running = true;

        if (player != null && freezePlayerDuringCutscene) player.canMove = false;

        SetActive(showOnStart, true);
        SetActive(hideOnStart, false);
        onStarted.Invoke();
    }

    /// <summary>Закончить сцену: вернуть управление, переместить игрока, показать/скрыть объекты.</summary>
    public void EndCutscene()
    {
        running = false;

        if (player != null)
        {
            player.gameObject.SetActive(true);
            if (endPoint != null) TeleportPlayerTo(endPoint);
            player.canMove = true;
        }

        SetActive(showOnEnd, true);
        SetActive(hideOnEnd, false);
        onFinished.Invoke();
    }

    // ---------- Для сигналов Timeline ----------

    /// <summary>Переключить группу: включённые объекты выключаются, выключенные включаются.</summary>
    public void ToggleGroup(string groupName)
    {
        ObjectGroup g = Find(groupName);
        if (g == null || g.objects == null) return;

        foreach (GameObject obj in g.objects)
            if (obj != null) obj.SetActive(!obj.activeSelf);
    }

    public void ShowGroup(string groupName)
    {
        ObjectGroup g = Find(groupName);
        if (g != null) SetActive(g.objects, true);
    }

    public void HideGroup(string groupName)
    {
        ObjectGroup g = Find(groupName);
        if (g != null) SetActive(g.objects, false);
    }

    /// <summary>Переместить игрока в точку. Точка передаётся прямо в реакции сигнала.</summary>
    public void TeleportPlayerTo(Transform point)
    {
        if (player == null || point == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.transform.SetPositionAndRotation(point.position, point.rotation);
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }

    /// <summary>Включить/выключить управление игроком посреди сцены.</summary>
    public void SetPlayerControl(bool value)
    {
        if (player != null) player.canMove = value;
    }

    // ---------- Служебное ----------

    private ObjectGroup Find(string groupName)
    {
        if (groups == null) return null;

        foreach (ObjectGroup g in groups)
            if (g != null && g.name == groupName) return g;

        Debug.LogWarning("CutsceneController: нет группы с именем \"" + groupName + "\"", this);
        return null;
    }

    private static void SetActive(GameObject[] objects, bool value)
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
            if (obj != null) obj.SetActive(value);
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using EvolveGames;


public class PauseMenu : MonoBehaviour
{
    [Header("Панели")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private SettingsMenu settings;

    [Header("Игрок")]
    [SerializeField] private PlayerController player;

    [Header("Настройки")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
    [SerializeField] private bool canPause = true;
    [SerializeField] private string mainMenuScene = "";

    private bool playerCanMoveBefore = true;

    public bool IsPaused { get; private set; }

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settings != null) settings.Close();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(pauseKey)) return;

        if (IsPaused)
        {
            if (settings != null && settings.IsOpen) CloseSettings();
            else Resume();
        }
        else if (canPause)
        {
            Pause();
        }
    }

    private void OnDisable()
    {
        if (IsPaused) ResumeInternal();
    }
    

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;

        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (player != null)
        {
            playerCanMoveBefore = player.canMove;
            player.canMove = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        ResumeInternal();
    }

    private void ResumeInternal()
    {
        IsPaused = false;

        if (settings != null) settings.Close();
        if (pausePanel != null) pausePanel.SetActive(false);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (player != null) player.canMove = playerCanMoveBefore;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    

    public void OpenSettings()
    {
        if (settings == null) return;
        if (pausePanel != null) pausePanel.SetActive(false);
        settings.Open();
    }

    public void CloseSettings()
    {
        if (settings == null) return;
        settings.Close();
        if (pausePanel != null && IsPaused) pausePanel.SetActive(true);
    }
    

    public void QuitToMainMenu()
    {
        if (string.IsNullOrEmpty(mainMenuScene)) return;

        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsPaused = false;

        SceneManager.LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    

    public void SetCanPause(bool value)
    {
        canPause = value;
    }
}

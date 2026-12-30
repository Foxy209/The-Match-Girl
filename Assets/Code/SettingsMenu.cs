using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;


public class SettingsMenu : MonoBehaviour
{
    [System.Serializable]
    public class VolumeSetting
    {
        public string label = "Master";
        public Slider slider;
        public string exposedParameter = "MasterVol";
        [Range(0.0001f, 1f)] public float defaultValue = 1f;
    }

    [Header("Панель настроек")]
    [SerializeField] private GameObject panel;

    [Header("Звук")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private VolumeSetting[] volumes;

    [Header("Экран")]
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private string fullscreenLabel = "Полный экран";
    [SerializeField] private string windowedLabel = "Оконный";
    [SerializeField] private FullScreenMode fullscreenMode = FullScreenMode.FullScreenWindow;

    private const string FullscreenKey = "set_fullscreen";
    private const string ResWidthKey = "set_res_w";
    private const string ResHeightKey = "set_res_h";
    private const string VolumePrefix = "set_vol_";

    private readonly List<Resolution> resolutions = new List<Resolution>();
    private bool initialized;

    public bool IsOpen => panel != null && panel.activeSelf;

    private void Start()
    {
        SetupVolumes();
        SetupDisplay();
        initialized = true;
    }
    

    public void Open()
    {
        if (panel != null) panel.SetActive(true);
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }
    

    private void SetupVolumes()
    {
        if (volumes == null) return;

        foreach (VolumeSetting v in volumes)
        {
            if (v == null || v.slider == null) continue;

            v.slider.minValue = 0.0001f;
            v.slider.maxValue = 1f;
            v.slider.wholeNumbers = false;

            float saved = PlayerPrefs.GetFloat(VolumePrefix + v.exposedParameter, v.defaultValue);
            v.slider.SetValueWithoutNotify(saved);
            ApplyVolume(v, saved, false);

            VolumeSetting captured = v;
            v.slider.onValueChanged.AddListener(value => ApplyVolume(captured, value, true));
        }
    }

    private void ApplyVolume(VolumeSetting v, float value, bool save)
    {
        value = Mathf.Clamp(value, 0.0001f, 1f);
        
        if (mixer != null) mixer.SetFloat(v.exposedParameter, Mathf.Log10(value) * 20f);
        if (save) PlayerPrefs.SetFloat(VolumePrefix + v.exposedParameter, value);
    }
    

    private void SetupDisplay()
    {
        BuildResolutionList();

        if (displayModeDropdown != null)
        {
            displayModeDropdown.ClearOptions();
            displayModeDropdown.AddOptions(new List<string> { fullscreenLabel, windowedLabel });
        }
        
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
        int savedW = PlayerPrefs.GetInt(ResWidthKey, Display.main.systemWidth);
        int savedH = PlayerPrefs.GetInt(ResHeightKey, Display.main.systemHeight);

        int resIndex = FindResolutionIndex(savedW, savedH);

        if (displayModeDropdown != null) displayModeDropdown.SetValueWithoutNotify(fullscreen ? 0 : 1);
        if (resolutionDropdown != null)
        {
            resolutionDropdown.SetValueWithoutNotify(resIndex);
            resolutionDropdown.RefreshShownValue();
        }

        ApplyDisplay(false);

        if (displayModeDropdown != null) displayModeDropdown.onValueChanged.AddListener(_ => ApplyDisplay(true));
        if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(_ => ApplyDisplay(true));
    }

    private void BuildResolutionList()
    {
        resolutions.Clear();
        
        foreach (Resolution r in Screen.resolutions)
        {
            int index = resolutions.FindIndex(x => x.width == r.width && x.height == r.height);
            if (index < 0) resolutions.Add(r);
            else if (r.refreshRateRatio.value > resolutions[index].refreshRateRatio.value) resolutions[index] = r;
        }

        if (resolutionDropdown == null) return;

        List<string> options = new List<string>();
        foreach (Resolution r in resolutions) options.Add(r.width + " x " + r.height);

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
    }

    private int FindResolutionIndex(int width, int height)
    {
        for (int i = 0; i < resolutions.Count; i++)
            if (resolutions[i].width == width && resolutions[i].height == height) return i;

        return Mathf.Max(0, resolutions.Count - 1);   
    }

    private void ApplyDisplay(bool save)
    {
        if (resolutions.Count == 0) return;

        bool fullscreen = displayModeDropdown == null || displayModeDropdown.value == 0;
        int resIndex = resolutionDropdown != null ? Mathf.Clamp(resolutionDropdown.value, 0, resolutions.Count - 1) : resolutions.Count - 1;
        Resolution chosen = resolutions[resIndex];

        if (fullscreen)
        {
            if (fullscreenMode == FullScreenMode.ExclusiveFullScreen)
            {
                Screen.SetResolution(chosen.width, chosen.height, FullScreenMode.ExclusiveFullScreen, chosen.refreshRateRatio);
            }
            else
            {
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, fullscreenMode);
            }
        }
        else
        {
            Screen.SetResolution(chosen.width, chosen.height, FullScreenMode.Windowed, chosen.refreshRateRatio);
        }
        
        if (resolutionDropdown != null)
            resolutionDropdown.interactable = !fullscreen || fullscreenMode == FullScreenMode.ExclusiveFullScreen;

        if (save && initialized)
        {
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(ResWidthKey, chosen.width);
            PlayerPrefs.SetInt(ResHeightKey, chosen.height);
        }
    }
}

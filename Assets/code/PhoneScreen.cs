using UnityEngine;

public class PhoneScreen : MonoBehaviour
{
    [Header("Экран")]
    [SerializeField] private Renderer phoneRenderer;           
    [SerializeField] private int screenMaterialIndex = 1;      
    [SerializeField] private Texture2D[] screens;
    [SerializeField] private float interval = 1.5f;
    [SerializeField] private bool autoPlay = true;
    [SerializeField, ColorUsage(false, true)] private Color emissionColor = Color.white;
    [SerializeField, Range(0f, 1f)] private float dimmedBrightness = 0.25f;

    [Header("Свет телефона")]
    [SerializeField] private Light screenGlow;                 
    [SerializeField] private Light flashlight;                  

    [Header("Блэкаут (переключается одним сигналом)")]
    [Tooltip("Включённые объекты выключаются, выключенные включаются. " +
             "Сюда: группа света (выключить) и дом без окон (включить) / дом с горящими окнами (выключить). " +
             "Сам телефон и его Screen Glow в этот список класть нельзя.")]
    [SerializeField] private GameObject[] toggleObjects;

    [Header("Конец кат-сцены")]
    [SerializeField] private GameObject player;                 
    [SerializeField] private GameObject cutsceneRoot;           

    private Material mat;
    private int index;
    private float timer;
    private float glowBaseIntensity;

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (phoneRenderer == null)
        {
            Debug.LogError("PhoneScreen: не назначен Phone Renderer (нужен PhoneBody).", this);
            return;
        }

        Material[] mats = phoneRenderer.materials;   
        if (screenMaterialIndex < 0 || screenMaterialIndex >= mats.Length)
        {
            Debug.LogError("PhoneScreen: Screen Material Index выходит за пределы. " +
                           "У этого Renderer материалов: " + mats.Length, this);
            return;
        }

        mat = mats[screenMaterialIndex];
        mat.EnableKeyword("_EMISSION");

        if (screenGlow) glowBaseIntensity = screenGlow.intensity;
        if (flashlight) flashlight.enabled = false;

        if (screens != null && screens.Length > 0) Show(0);
    }

    private void Update()
    {
        if (mat == null || !autoPlay || screens == null || screens.Length < 2) return;

        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer = 0f;
            Show((index + 1) % screens.Length);
        }
    }

    private void Show(int i)
    {
        index = i;
        mat.SetTexture(BaseMap, screens[i]);
        mat.SetTexture(EmissionMap, screens[i]);
        SetBrightness(1f);
    }

    private void SetBrightness(float k)
    {
        if (mat != null) mat.SetColor(EmissionColor, emissionColor * k);

        if (screenGlow)
        {
            screenGlow.enabled = k > 0.001f;
            screenGlow.intensity = glowBaseIntensity * k;
        }
    }

  

    public void StartScrolling() { autoPlay = true; }
    public void StopScrolling()  { autoPlay = false; }                       
    public void DimScreen()      { autoPlay = false; SetBrightness(dimmedBrightness); }
    public void ScreenOff()      { autoPlay = false; SetBrightness(0f); }
    public void FlashlightOn()   { if (flashlight) flashlight.enabled = true; }
    public void FlashlightOff()  { if (flashlight) flashlight.enabled = false; }

    
    public void ToggleObjects()
    {
        if (toggleObjects == null) return;

        foreach (GameObject obj in toggleObjects)
        {
            if (obj != null) obj.SetActive(!obj.activeSelf);
        }
    }

    
    public void StartGameplay()
    {
        if (player != null) player.SetActive(true);
        if (cutsceneRoot != null) cutsceneRoot.SetActive(false);
    }
}
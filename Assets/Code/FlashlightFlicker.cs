using System.Collections;
using UnityEngine;


public class FlashlightFlicker : MonoBehaviour
{
    [Header("Что мигает")]
    [SerializeField] private Light flashlight;
    [SerializeField] private Renderer screenRenderer;
    [SerializeField] private int screenMaterialIndex = 1;
    [SerializeField, ColorUsage(false, true)] private Color fallbackEmission = Color.white;
    [SerializeField, Range(0f, 1f)] private float dimBrightness = 0.05f;

    [Header("Как мигает (секунды)")]
    [SerializeField] private Vector2 steadyTime = new Vector2(1.0f, 3.0f);
    [SerializeField] private Vector2Int blinksPerBurst = new Vector2Int(1, 3);
    [SerializeField] private Vector2 offTimeRange = new Vector2(0.05f, 0.2f);
    [SerializeField] private Vector2 blinkOnTime = new Vector2(0.05f, 0.2f);

    [Header("Запуск")]
    [SerializeField] private bool flickerOnStart = false;

    private Material screenMaterial;
    private Color litEmission;
    private Coroutine routine;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        if (flashlight == null) flashlight = GetComponentInChildren<Light>();

        if (screenRenderer != null)
        {
            Material[] mats = screenRenderer.materials;  
            if (screenMaterialIndex >= 0 && screenMaterialIndex < mats.Length)
            {
                screenMaterial = mats[screenMaterialIndex];
                screenMaterial.EnableKeyword("_EMISSION");

                Color current = screenMaterial.HasProperty(EmissionColor)
                    ? screenMaterial.GetColor(EmissionColor)
                    : Color.black;

                
                bool isBlack = current.maxColorComponent < 0.01f;
                litEmission = isBlack ? fallbackEmission : current;
            }
            else
            {
                Debug.LogWarning("FlashlightFlicker: Screen Material Index выходит за пределы списка материалов.", this);
            }
        }
    }

    private void Start()
    {
        if (flickerOnStart) StartFlicker();
    }

    private void OnDisable()
    {
        StopRoutine();
    }

    

    public void StartFlicker()
    {
        StopRoutine();
        routine = StartCoroutine(FlickerRoutine());
    }

    
    public void StopFlicker()
    {
        StopRoutine();
        SetState(true);
    }

    public void TurnOn()
    {
        StopRoutine();
        SetState(true);
    }

    public void TurnOff()
    {
        StopRoutine();
        SetState(false);
    }

    

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            
            SetState(true);
            yield return new WaitForSeconds(RandomIn(steadyTime));

            
            int blinks = Random.Range(blinksPerBurst.x, blinksPerBurst.y + 1);
            for (int i = 0; i < blinks; i++)
            {
                SetState(false);
                yield return new WaitForSeconds(RandomIn(offTimeRange));

                SetState(true);
                yield return new WaitForSeconds(RandomIn(blinkOnTime));
            }
        }
    }

    private void SetState(bool on)
    {
        if (flashlight != null) flashlight.enabled = on;

        if (screenMaterial != null)
            screenMaterial.SetColor(EmissionColor, on ? litEmission : litEmission * dimBrightness);
    }

    private void StopRoutine()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }

    private static float RandomIn(Vector2 range)
    {
        float min = Mathf.Min(range.x, range.y);
        float max = Mathf.Max(range.x, range.y);
        return Random.Range(min, max);
    }
}

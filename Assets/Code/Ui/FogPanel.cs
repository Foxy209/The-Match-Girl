using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


[RequireComponent(typeof(RectTransform))]
public class FogPanel : MonoBehaviour
{
    [Header("Фон панели")]
    [Tooltip("Необязательно: Image самой панели (тёмная подложка). Его прозрачность тоже проявляется.")]
    [SerializeField] private Image background;
    [SerializeField, Range(0f, 1f)] private float backgroundAlpha = 0.85f;

    [Header("Содержимое (кнопки, ползунки)")]
    [Tooltip("Необязательно: CanvasGroup на объекте, в котором лежат кнопки. Появляется после тумана.")]
    [SerializeField] private CanvasGroup content;
    [SerializeField] private float contentDelay = 0.45f;
    [SerializeField] private float contentFadeTime = 0.35f;

    [Header("Туман")]
    [SerializeField] private Color fogColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private int wispCount = 16;
    [Tooltip("Размер клочка (от и до), в пикселях Canvas")]
    [SerializeField] private Vector2 wispSize = new Vector2(280f, 560f);
    [Tooltip("Откуда слетаются клочья: расстояние от своего места")]
    [SerializeField] private float spreadDistance = 700f;
    [SerializeField] private float gatherTime = 1f;
    [Tooltip("Разброс времени: клочья стартуют не одновременно")]
    [SerializeField] private float startDelayRandom = 0.25f;

    [Header("Покой (туман слегка дышит)")]
    [SerializeField] private float idleDrift = 25f;
    [SerializeField] private float idleSpeed = 0.25f;

    private class Wisp
    {
        public RectTransform rect;
        public Image image;
        public Vector2 rest;
        public Vector2 start;
        public float size;
        public float delay;
        public float seed;
    }

    private static Sprite softSprite;

    private readonly List<Wisp> wisps = new List<Wisp>();
    private RectTransform panelRect;
    private float startTime;

    private void Awake()
    {
        panelRect = (RectTransform)transform;
    }

    private void OnEnable()
    {
        if (panelRect == null) panelRect = (RectTransform)transform;

        EnsureWisps();
        Reroll();
        startTime = Time.unscaledTime;

        if (content != null)
        {
            content.alpha = 0f;
            content.interactable = false;
        }
        if (background != null)
        {
            Color c = background.color;
            c.a = 0f;
            background.color = c;
        }

        Tick();   
    }

    private void Update()
    {
        Tick();
    }

    

    private void Tick()
    {
        float elapsed = Time.unscaledTime - startTime;
        float time = Time.unscaledTime;

        foreach (Wisp w in wisps)
        {
            float t = Mathf.Clamp01((elapsed - w.delay) / Mathf.Max(0.01f, gatherTime));
            float eased = 1f - Mathf.Pow(1f - t, 3f);           


            Vector2 drift = new Vector2(
                Mathf.PerlinNoise(w.seed, time * idleSpeed) - 0.5f,
                Mathf.PerlinNoise(w.seed + 17f, time * idleSpeed) - 0.5f) * 2f * idleDrift * eased;

            w.rect.anchoredPosition = Vector2.Lerp(w.start, w.rest, eased) + drift;
            w.rect.sizeDelta = Vector2.one * w.size * Mathf.Lerp(1.6f, 1f, eased);

            Color c = fogColor;
            c.a = fogColor.a * Mathf.Clamp01(t * 2f);
            w.image.color = c;
        }

       
        if (background != null)
        {
            Color c = background.color;
            c.a = backgroundAlpha * Mathf.Clamp01(elapsed / Mathf.Max(0.01f, gatherTime));
            background.color = c;
        }

        
        if (content != null)
        {
            float ct = Mathf.Clamp01((elapsed - contentDelay) / Mathf.Max(0.01f, contentFadeTime));
            content.alpha = ct;
            content.interactable = ct > 0.7f;
        }
    }

   

    private void EnsureWisps()
    {
        if (wisps.Count == wispCount && wisps.TrueForAll(w => w.rect != null)) return;

        foreach (Wisp w in wisps)
            if (w.rect != null) Destroy(w.rect.gameObject);
        wisps.Clear();

        Sprite sprite = GetSoftSprite();

        for (int i = 0; i < wispCount; i++)
        {
            GameObject go = new GameObject("FogWisp", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(panelRect, false);
            go.transform.SetAsFirstSibling();              

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;                    

            wisps.Add(new Wisp { rect = rt, image = img });
        }
    }

    
    private void Reroll()
    {
        Vector2 half = panelRect.rect.size * 0.5f;
        if (half.x < 1f || half.y < 1f) half = new Vector2(400f, 300f);   

        foreach (Wisp w in wisps)
        {
            w.rest = new Vector2(
                Random.Range(-half.x, half.x) * 0.95f,
                Random.Range(-half.y, half.y) * 0.95f);

            Vector2 dir = w.rest.sqrMagnitude > 1f ? w.rest.normalized : Random.insideUnitCircle.normalized;
            w.start = w.rest + dir * spreadDistance * Random.Range(0.6f, 1.2f);

            w.size = Random.Range(wispSize.x, wispSize.y);
            w.delay = Random.Range(0f, startDelayRandom);
            w.seed = Random.Range(0f, 100f);
        }
    }

    
    private static Sprite GetSoftSprite()
    {
        if (softSprite != null) return softSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(size - 1, size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);                 
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();

        softSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return softSprite;
    }
}

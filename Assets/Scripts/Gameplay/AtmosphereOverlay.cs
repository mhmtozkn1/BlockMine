using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Işık atmosferi: level derinleştikçe ekran kenarları kararır (vinyet) ve meşale gibi hafifçe titrer.
/// HUD Canvas'ında en arkadaki tam ekran Image'dir; Level 1'de görünmez.
/// </summary>
public class AtmosphereOverlay : MonoBehaviour
{
    public Image image;
    [Range(0f, 1f)] public float maxDarkness = 0.7f;
    public Color tint = new Color(0.02f, 0.01f, 0.06f, 1f);

    float target, current;

    void Awake()
    {
        if (image == null) image = GetComponent<Image>();
        image.sprite = MakeVignette();
        image.raycastTarget = false;
        image.color = new Color(tint.r, tint.g, tint.b, 0f);
    }

    /// <summary>index: 0 tabanlı level sırası. İlk level aydınlık, son level en karanlık.</summary>
    public void SetLevel(int index, int count)
    {
        target = count <= 1 ? 0f : Mathf.Clamp01(index / (float)(count - 1)) * maxDarkness;
    }

    void Update()
    {
        current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 0.4f);
        float flicker = (Mathf.PerlinNoise(Time.unscaledTime * 1.4f, 7.3f) - 0.5f) * 0.08f * Mathf.Clamp01(current * 3f);
        image.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(current + flicker));
    }

    // Ortası şeffaf, kenarları koyu radyal gradyan
    static Sprite MakeVignette()
    {
        const int n = 128;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 0.7071f;   // köşe = 1
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1f, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 1f, k)));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}

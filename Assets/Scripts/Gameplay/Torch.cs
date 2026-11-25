using UnityEngine;

/// <summary>Duvara asılı meşale: sprite + titreyen turuncu ışık halesi.</summary>
public class Torch : MonoBehaviour
{
    [SerializeField] SpriteRenderer glow;
    [SerializeField] float seed;
    static Sprite glowSprite;

    public const int FirstLevelIndex = 2;   // 3. level'dan (2. bölge) itibaren

    public static GameObject Create(Transform parent, Sprite sprite, Vector3 pos, bool flip, bool animate = true)
    {
        GameObject go = new GameObject("Meşale");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = flip;
        sr.sortingOrder = -4;
        go.transform.localScale = Vector3.one * (1.1f / Mathf.Max(0.01f, sprite.bounds.size.y));

        GameObject g = new GameObject("Işık");
        g.transform.SetParent(go.transform, false);
        // alev, sprite'ın üst-orta kısmında
        g.transform.localPosition = new Vector3(0f, sprite.bounds.size.y * 0.22f, 0f);
        float worldSize = 3.2f;
        g.transform.localScale = Vector3.one * (worldSize / go.transform.localScale.x);
        SpriteRenderer gr = g.AddComponent<SpriteRenderer>();
        gr.sprite = GlowSprite();
        gr.color = new Color(1f, 0.6f, 0.2f, 0.28f);
        gr.sortingOrder = -3;

        if (animate)
        {
            Torch t = go.AddComponent<Torch>();
            t.glow = gr;
            t.seed = Random.value * 100f;
        }
        return go;
    }

    void Update()
    {
        if (glow == null) return;
        float n = Mathf.PerlinNoise(seed, Time.time * 7f);
        float a = Mathf.Lerp(0.18f, 0.36f, n);
        glow.color = new Color(1f, Mathf.Lerp(0.5f, 0.7f, n), 0.2f, a);
        glow.transform.localScale = Vector3.one * (3.2f / transform.localScale.x) * Mathf.Lerp(0.9f, 1.1f, n);
    }

    static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);   // 1 birim
        return glowSprite;
    }
}

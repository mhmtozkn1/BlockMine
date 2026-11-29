using UnityEngine;

/// <summary>Level'ın arka plan görselini kurar (gökyüzü, yüzey, yeraltı). Oyunda ve Scene önizlemesinde aynı kod kullanılır.</summary>
public static class LevelBackdrop
{
    /// <param name="origin">Level'ın en üst noktası (ilk satırın üst kenarı) dünya konumu.</param>
    public static GameObject Create(Transform parent, LevelData lv, Vector3 origin)
    {
        if (lv == null || lv.backgroundSprite == null) return null;

        GameObject root = new GameObject("Arka Plan");
        root.transform.SetParent(parent, false);
        root.transform.position = origin;

        Sprite s = lv.backgroundSprite;
        bool surface = lv.backgroundSurface >= 0f;
        // Yüzeyli level'da genişliğe göre ölçeklenir; mağara level'larında görsel tam level yüksekliğine oturur
        // (üst/alt level'a taşmaz, boşluk kalmaz). Genişlik en-boy oranından gelir.
        float scale = surface ? lv.backgroundWidth / s.bounds.size.x : lv.rows / s.bounds.size.y;
        float h = s.bounds.size.y * scale;
        // Yüzey çizgisi origin'e oturur; yüzey yoksa görsel level'ın ortasına konur.
        float cy = surface ? -(0.5f - lv.backgroundSurface) * h : -lv.rows * 0.5f;

        GameObject img = new GameObject("Görsel");
        img.transform.SetParent(root.transform, false);
        img.transform.localPosition = new Vector3(0f, cy, 0f);
        img.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = img.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = -10;

        if (surface)
        {
            // Görselin altında kalan kısım düz yeraltı rengiyle dolar.
            GameObject fill = new GameObject("Yeraltı Dolgusu");
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(0f, cy - h / 2f - 20f, 0f);
            fill.transform.localScale = new Vector3(s.bounds.size.x * scale * 1.5f, 40f, 1f);
            SpriteRenderer fr = fill.AddComponent<SpriteRenderer>();
            fr.sprite = SpriteUtil.White;
            fr.color = lv.undergroundColor;
            fr.sortingOrder = -11;
        }
        return root;
    }
}

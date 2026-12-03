using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ana menü arka planı: yavaşça yaklaşıp kayan manzara görseli ve yukarıdan düşen kazma simgeleri.
/// Manzara (image) ve katman (fallLayer) Scene'de durur; düşen kazmalar çalışırken üretilir.
/// </summary>
public class MenuBackdrop : MonoBehaviour
{
    public RectTransform scenery;        // arka plan görselinin RectTransform'u (AspectRatioFitter ile ekranı kaplar)
    public RectTransform fallLayer;      // düşen kazmaların konulacağı katman
    public Sprite[] pickaxeSprites;
    public float spawnInterval = 1.1f;
    public Vector2 fallSpeed = new Vector2(140f, 260f);
    public float iconSize = 120f;

    class Item { public RectTransform rt; public float speed, spin; }
    readonly List<Item> items = new List<Item>();
    float timer;

    void Update()
    {
        float t = Time.unscaledTime;
        if (scenery != null)
        {
            float s = 1.08f + 0.04f * Mathf.Sin(t * 0.25f);
            scenery.localScale = new Vector3(s, s, 1f);
            scenery.anchoredPosition = new Vector2(Mathf.Sin(t * 0.17f) * 24f, 0f);
        }
        if (fallLayer == null || pickaxeSprites == null || pickaxeSprites.Length == 0) return;

        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f && items.Count < 14)
        {
            timer = spawnInterval * Random.Range(0.7f, 1.3f);
            Spawn();
        }

        float bottom = -fallLayer.rect.height * 0.5f - iconSize;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            Item it = items[i];
            Vector2 p = it.rt.anchoredPosition;
            p.y -= it.speed * Time.unscaledDeltaTime;
            it.rt.anchoredPosition = p;
            it.rt.Rotate(0f, 0f, it.spin * Time.unscaledDeltaTime);
            if (p.y < bottom) { Destroy(it.rt.gameObject); items.RemoveAt(i); }
        }
    }

    void Spawn()
    {
        Sprite sp = pickaxeSprites[Random.Range(0, pickaxeSprites.Length)];
        if (sp == null) return;
        GameObject go = new GameObject("Kazma", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(fallLayer, false);
        Image im = go.GetComponent<Image>();
        im.sprite = sp;
        im.preserveAspect = true;
        im.raycastTarget = false;
        im.color = new Color(1f, 1f, 1f, 0.85f);
        RectTransform rt = im.rectTransform;
        float size = iconSize * Random.Range(0.7f, 1.2f);
        rt.sizeDelta = new Vector2(size, size);
        float half = fallLayer.rect.width * 0.5f;
        rt.anchoredPosition = new Vector2(Random.Range(-half, half), fallLayer.rect.height * 0.5f + size);
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        items.Add(new Item { rt = rt, speed = Random.Range(fallSpeed.x, fallSpeed.y), spin = Random.Range(-60f, 60f) });
    }
}

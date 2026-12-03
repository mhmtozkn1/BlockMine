using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Editörde Canvas / Text / Button nesnelerini Scene'e gerçek GameObject olarak kuran yardımcılar.</summary>
public static class UiBuild
{
    public static Font font;
    public static readonly Color Gold = new Color(0.80f, 0.62f, 0.25f, 1f);
    public static readonly Color GoldDark = new Color(0.45f, 0.32f, 0.10f, 1f);

    public static Canvas MakeCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1080f, 1920f);
        s.matchWidthOrHeight = 0.5f;
        return c;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = oMin; rt.offsetMax = oMax;
        return rt;
    }

    /// <summary>Tüm üst nesneyi dolduran dikdörtgen.</summary>
    public static RectTransform Full(Transform parent, string name)
    {
        return Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }

    public static Image Img(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color col)
    {
        RectTransform rt = Rect(parent, name, aMin, aMax, oMin, oMax);
        Image im = rt.gameObject.AddComponent<Image>();
        im.color = col;
        im.raycastTarget = false;
        return im;
    }

    public static Text Txt(Transform parent, string name, string text, int size, TextAnchor anchor, Color col,
                           Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        RectTransform rt = Rect(parent, name, aMin, aMax, oMin, oMax);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = col;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Button Btn(Transform parent, string name, string label, int size,
                             Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color col, out Text labelText)
    {
        Image im = Img(parent, name, aMin, aMax, oMin, oMax, col);
        im.raycastTarget = true;
        Button b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
        b.colors = cb;
        labelText = Txt(im.transform, "Yazı", label, size, TextAnchor.MiddleCenter, Color.white,
                        Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
        return b;
    }

    /// <summary>Altın çerçeveli panel. İçerik alanını (content) döndürür.</summary>
    public static RectTransform Frame(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color inner)
    {
        Image outer = Img(parent, name, aMin, aMax, oMin, oMax, GoldDark);
        Image mid = Img(outer.transform, "Altın", Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f), Gold);
        Image inn = Img(mid.transform, "İç", Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), inner);
        return inn.rectTransform;
    }

    /// <summary>Dokunmatik uyumlu kaydırıcı (0..1).</summary>
    public static Slider MakeSlider(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        RectTransform root = Rect(parent, name, aMin, aMax, oMin, oMax);
        Slider s = root.gameObject.AddComponent<Slider>();
        Image bg = Img(root, "Zemin", V(0f, 0.3f), V(1f, 0.7f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.07f, 0.12f, 1f));
        bg.raycastTarget = true;
        RectTransform fillArea = Rect(root, "Dolgu Alanı", V(0f, 0.3f), V(1f, 0.7f), V(8f, 0f), V(-8f, 0f));
        Image fill = Img(fillArea, "Dolgu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Gold);
        RectTransform handleArea = Rect(root, "Tutamaç Alanı", Vector2.zero, Vector2.one, V(28f, 0f), V(-28f, 0f));
        Image handle = Img(handleArea, "Tutamaç", V(0f, 0f), V(0f, 1f), Vector2.zero, Vector2.zero, Color.white);
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(56f, 0f);
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f; s.value = 0.7f;
        return s;
    }

    public static Vector2 V(float x, float y) { return new Vector2(x, y); }
}

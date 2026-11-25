using UnityEngine;

/// <summary>Menü ve mağaza ekranları için ortak OnGUI yardımcıları (piksel font, altın çerçeve).</summary>
public class UiKit
{
    public static readonly Color Gold = new Color(0.80f, 0.62f, 0.25f, 1f);
    public static readonly Color GoldDark = new Color(0.45f, 0.32f, 0.10f, 1f);

    GUIStyle label, button;
    Font font;
    public float W, H;
    float s;
    Matrix4x4 old;

    public UiKit(Font f) { font = f; }

    /// <summary>OnGUI başında çağır: 1080 birimlik sanal ekran kurar.</summary>
    public void Begin()
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
            button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, wordWrap = true };
            if (font != null) { label.font = font; button.font = font; }
        }
        s = Mathf.Min(Screen.width, Screen.height) / 1080f;
        old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        W = Screen.width / s;
        H = Screen.height / s;
    }

    public void End() { GUI.matrix = old; }

    int Sz(int size) { return font != null ? Mathf.Max(8, Mathf.RoundToInt(size * 0.55f)) : size; }

    public void Text(Rect r, string text, int size, TextAnchor anchor, Color c)
    {
        label.fontSize = Sz(size);
        label.alignment = anchor;
        label.normal.textColor = new Color(0f, 0f, 0f, c.a);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, label);
        label.normal.textColor = c;
        GUI.Label(r, text, label);
    }

    public bool Button(Rect r, string text, int size = 40)
    {
        button.fontSize = Sz(size);
        return GUI.Button(r, text, button);
    }

    public void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public void Frame(Rect r, Color inner)
    {
        Fill(r, GoldDark);
        Fill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), Gold);
        Fill(new Rect(r.x + 7f, r.y + 7f, r.width - 14f, r.height - 14f), inner);
    }

    public static string Money(int v)
    {
        return v.ToString("N0", new System.Globalization.CultureInfo("tr-TR"));
    }
}

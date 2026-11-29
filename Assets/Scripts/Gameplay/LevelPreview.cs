using UnityEngine;

/// <summary>
/// Editörde Level önizlemesi için işaretleyici. Scene penceresinde level başlığını yazar.
/// Play'e basınca GameManager bu nesneleri siler, oyun kendi level'ını kurar.
/// </summary>
public class LevelPreview : MonoBehaviour
{
    public string title;
    [Tooltip("İşaretliyse Play'e basınca bu nesne silinir (ör. efekt örnekleri). Level'lar silinmez.")]
    public bool removeAtPlay;

#if UNITY_EDITOR
    static Texture2D boxTex;

    void OnDrawGizmos()
    {
        if (string.IsNullOrEmpty(title)) return;
        if (boxTex == null)
        {
            boxTex = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            boxTex.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.08f, 0.85f));
            boxTex.Apply();
        }
        GUIStyle style = new GUIStyle();
        style.fontSize = 14;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.normal.background = boxTex;
        style.padding = new RectOffset(8, 8, 5, 5);
        style.alignment = TextAnchor.UpperLeft;
        // Etiket level'ın sağ üstüne, arka plan görselinin üstünde okunur kutu olarak çizilir
        UnityEditor.Handles.Label(transform.position + new Vector3(GridManager.Columns * 0.5f + 0.4f, -0.2f, 0f), title, style);
    }
#endif
}

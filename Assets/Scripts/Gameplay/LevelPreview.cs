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
    void OnDrawGizmos()
    {
        if (string.IsNullOrEmpty(title)) return;
        GUIStyle style = new GUIStyle();
        style.fontSize = 16;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        UnityEditor.Handles.Label(transform.position + new Vector3(3.8f, -0.4f, 0f), title, style);
    }
#endif
}

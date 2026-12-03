using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Hazırlayanlar ekranı: ekip üyeleri, öğrenci numaraları ve kaynaklar yukarı doğru akar. Üyeler Inspector'dan düzenlenebilir.</summary>
public class CreditsPanel : MonoBehaviour
{
    [System.Serializable]
    public class Member
    {
        public string name, number, role;
    }

    public Member[] members;
    [TextArea(2, 8)] public string[] extraLines;
    public Text content;
    public RectTransform viewport;
    public Button closeButton;
    public float speed = 70f;

    float y, height;

    void Awake() { closeButton.onClick.AddListener(Close); }

    void OnEnable()
    {
        content.text = BuildText();
        Canvas.ForceUpdateCanvases();
        height = content.preferredHeight;
        y = -viewport.rect.height;
        Apply();
    }

    void Update()
    {
        y += speed * Time.unscaledDeltaTime;
        if (y > height + 40f) y = -viewport.rect.height;   // bitince baştan akar
        Apply();
    }

    void Apply() { content.rectTransform.anchoredPosition = new Vector2(0f, y); }

    string BuildText()
    {
        const string gold = "#E6C060";
        StringBuilder sb = new StringBuilder();
        sb.Append("<size=44><color=" + gold + ">BLOCKMINE</color></size>\n\n");
        sb.Append("Oyun Tasarımı ve Programlama\nDönem Projesi\nGrup 10\n\n\n");
        sb.Append("<size=34><color=" + gold + ">HAZIRLAYANLAR</color></size>\n\n");
        if (members != null)
        {
            foreach (Member m in members)
            {
                sb.Append("<size=30>" + m.name + "</size>\n");
                if (!string.IsNullOrEmpty(m.number)) sb.Append("No: " + m.number + "\n");
                if (!string.IsNullOrEmpty(m.role)) sb.Append("<color=" + gold + ">" + m.role + "</color>\n");
                sb.Append("\n");
            }
        }
        sb.Append("\n");
        if (extraLines != null)
            foreach (string line in extraLines) sb.Append(line + "\n\n");
        sb.Append("\n<size=34><color=" + gold + ">OYNADIĞIN İÇİN TEŞEKKÜRLER!</color></size>\n");
        return sb.ToString();
    }

    public void Open() { gameObject.SetActive(true); }
    public void Close() { gameObject.SetActive(false); }
}

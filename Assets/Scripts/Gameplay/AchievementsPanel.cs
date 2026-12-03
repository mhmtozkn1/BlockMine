using UnityEngine;
using UnityEngine.UI;

/// <summary>Başarımlar paneli (ana menü). Satırlar Scene'de hazır durur; bu script açık/kapalı durumunu ve istatistikleri yazar.</summary>
public class AchievementsPanel : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public Image bg;
        public Text mark, title, desc;
    }

    public Row[] rows;
    public Text statsText, headerText;
    public Button closeButton;

    void Awake()
    {
        closeButton.onClick.AddListener(Close);
    }

    void OnEnable() { Refresh(); }

    void Refresh()
    {
        Color gold = new Color(0.95f, 0.78f, 0.30f, 1f);
        Color grey = new Color(1f, 1f, 1f, 0.45f);
        headerText.text = "BAŞARIMLAR  " + Achievements.UnlockedCount + " / " + Achievements.All.Length;
        for (int i = 0; i < rows.Length && i < Achievements.All.Length; i++)
        {
            bool on = Achievements.IsUnlocked(i);
            rows[i].bg.color = on ? new Color(0.30f, 0.24f, 0.10f, 1f) : new Color(0.17f, 0.15f, 0.22f, 1f);
            rows[i].mark.text = on ? "OK" : "--";
            rows[i].mark.color = on ? gold : grey;
            rows[i].title.color = on ? gold : grey;
            rows[i].desc.color = on ? Color.white : grey;
        }
        statsText.text =
            "Toplam kazanç: " + UiKit.Money(GameStats.TotalEarned) + "\n" +
            "En yüksek bakiye: " + UiKit.Money(GameStats.MaxMoney) + "\n" +
            "Kırılan blok: " + UiKit.Money(GameStats.BlocksBroken) + "\n" +
            "Birleştirme: " + UiKit.Money(GameStats.Merges) + "\n" +
            "Bitirilen level: " + GameStats.LevelsCompleted;
    }

    public void Open() { gameObject.SetActive(true); }
    public void Close() { gameObject.SetActive(false); }
}

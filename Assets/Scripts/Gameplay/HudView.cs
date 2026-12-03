using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Maden sahnesindeki arayüzün (Canvas) bileşenlerini toplar. Hepsi Scene'de HUD nesnesinin altında durur,
/// Hierarchy'den seçip Inspector'dan düzenleyebilirsin. GameManager değerleri buraya yazar.
/// </summary>
public class HudView : MonoBehaviour
{
    [Header("Sol panel")]
    public Text moneyText;

    [Header("Orta panel")]
    public Text levelNameText;
    public Text levelCountText;
    public RectTransform progressFill;
    public Image[] pickaxeIcons;

    [Header("Sağ panel")]
    public Image shopBlockIcon;
    public Image shopPickaxeIcon;
    public Text depthText;

    [Header("Hazırlık aşaması")]
    public GameObject prepareGroup;
    public Button menuButton, shopButton, buyButton, dropButton;
    public Text buyLabel, hintText;

    [Header("Durum yazıları")]
    public Text statusText, bannerText;
    [Tooltip("Kenarda görünen 'Kazma Güç Bonusu' yazısı (araç sinerjisi)")]
    public Text synergyText;

    [Header("Level bitirme ekranı ve bildirim")]
    public GameObject levelCompleteGroup;
    public Text levelCompleteTitle, levelCompleteInfo;
    public Button levelCompleteNextButton;
    [Tooltip("Başarım kazanınca çıkan kısa bildirim")]
    public Text toastText;

    [Header("Oyun sonu")]
    public GameObject victoryGroup;
    public Button restartButton;
}

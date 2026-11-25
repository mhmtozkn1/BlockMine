using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Mağaza / Yükseltme sahnesi. Satırlar Scene'deki Canvas'ın altındadır.</summary>
public class ShopScreen : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public Text nameText, levelText, effectText, buyLabel;
        public Button buy;
    }

    public GameDatabase database;
    public Row[] rows;
    public Text moneyText;
    public Button backButton;

    int money;

    void Start()
    {
        money = SaveData.GetMoney(database != null ? database.startMoney : 0);
        backButton.onClick.AddListener(() => SceneManager.LoadScene(SaveData.ReturnScene));
        for (int i = 0; i < rows.Length; i++)
        {
            int id = i;
            rows[i].buy.onClick.AddListener(() => Buy(id));
        }
        Refresh();
    }

    void Buy(int id)
    {
        if (Upgrades.TryBuy(id, ref money)) SaveData.SetMoney(money);
        Refresh();
    }

    void Refresh()
    {
        moneyText.text = UiKit.Money(money);
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].nameText.text = Upgrades.Names[i];
            rows[i].levelText.text = "Seviye " + Upgrades.Level(i) + " / " + Upgrades.MaxLevel;
            rows[i].effectText.text = Upgrades.Effect(i);
            bool max = Upgrades.IsMax(i);
            rows[i].buyLabel.text = max ? "MAKS" : "YÜKSELT\n" + UiKit.Money(Upgrades.Cost(i));
            rows[i].buy.interactable = !max && money >= Upgrades.Cost(i);
        }
    }
}

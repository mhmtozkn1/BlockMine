using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Mağaza / Yükseltme sahnesi: Kazma Gücü, Kazı Hızı, Gelir Çarpanı.</summary>
public class ShopScreen : MonoBehaviour
{
    public GameDatabase database;
    UiKit ui;
    int money;
    bool loaded;

    void OnGUI()
    {
        if (ui == null) ui = new UiKit(database != null ? database.uiFont : null);
        if (!loaded) { money = SaveData.GetMoney(database != null ? database.startMoney : 0); loaded = true; }
        ui.Begin();

        ui.Text(new Rect(20f, 40f, ui.W - 40f, 100f), "MAĞAZA / YÜKSELTME", 64, TextAnchor.MiddleCenter, UiKit.Gold);

        Rect moneyBox = new Rect(ui.W / 2f - 260f, 150f, 520f, 90f);
        if (Event.current.type == EventType.Repaint) ui.Frame(moneyBox, new Color(0.30f, 0.23f, 0.06f, 1f));
        ui.Text(moneyBox, UiKit.Money(money), 44, TextAnchor.MiddleCenter, Color.white);

        float rowH = 190f, x = 40f, w = ui.W - 80f, y = 290f;
        for (int i = 0; i < Upgrades.Count; i++)
        {
            Rect r = new Rect(x, y + i * (rowH + 20f), w, rowH);
            if (Event.current.type == EventType.Repaint) ui.Frame(r, new Color(0.10f, 0.08f, 0.10f, 1f));

            ui.Text(new Rect(r.x + 30f, r.y + 22f, r.width * 0.55f, 50f), Upgrades.Names[i], 38, TextAnchor.MiddleLeft, UiKit.Gold);
            ui.Text(new Rect(r.x + 30f, r.y + 76f, r.width * 0.55f, 40f),
                    "Seviye " + Upgrades.Level(i) + " / " + Upgrades.MaxLevel, 28, TextAnchor.MiddleLeft, Color.white);
            ui.Text(new Rect(r.x + 30f, r.y + 120f, r.width * 0.55f, 40f), Upgrades.Effect(i), 28, TextAnchor.MiddleLeft, new Color(0.5f, 0.85f, 1f));

            Rect b = new Rect(r.xMax - 330f, r.y + 35f, 290f, rowH - 70f);
            GUI.enabled = !Upgrades.IsMax(i) && money >= Upgrades.Cost(i);
            string label = Upgrades.IsMax(i) ? "MAKS" : "YÜKSELT\n" + UiKit.Money(Upgrades.Cost(i));
            if (ui.Button(b, label, 30))
            {
                if (Upgrades.TryBuy(i, ref money)) SaveData.SetMoney(money);
            }
            GUI.enabled = true;
        }

        float by = y + Upgrades.Count * (rowH + 20f) + 20f;
        if (ui.Button(new Rect(ui.W / 2f - 220f, Mathf.Min(by, ui.H - 150f), 440f, 110f), "GERİ", 48))
            SceneManager.LoadScene(SaveData.ReturnScene);

        ui.End();
    }
}

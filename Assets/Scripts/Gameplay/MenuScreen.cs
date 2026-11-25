using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Ana Menü sahnesi: Oyna / Mağaza / Çıkış.</summary>
public class MenuScreen : MonoBehaviour
{
    public GameDatabase database;
    UiKit ui;

    void OnGUI()
    {
        if (ui == null) ui = new UiKit(database != null ? database.uiFont : null);
        ui.Begin();

        float cx = ui.W / 2f;
        ui.Text(new Rect(20f, ui.H * 0.14f, ui.W - 40f, 140f), "BLOCKMINE", 120, TextAnchor.MiddleCenter, UiKit.Gold);
        ui.Text(new Rect(20f, ui.H * 0.14f + 130f, ui.W - 40f, 60f), "Birleştir  -  Kaz  -  Zengin Ol", 34, TextAnchor.MiddleCenter, Color.white);

        float bw = 560f, bh = 120f, y = ui.H * 0.42f;
        if (ui.Button(new Rect(cx - bw / 2f, y, bw, bh), "OYNA", 54)) SceneManager.LoadScene(SaveData.MineScene);
        if (ui.Button(new Rect(cx - bw / 2f, y + bh + 30f, bw, bh), "MAĞAZA", 54))
        {
            SaveData.ReturnScene = SaveData.MenuScene;
            SceneManager.LoadScene(SaveData.ShopScene);
        }
        if (ui.Button(new Rect(cx - bw / 2f, y + 2f * (bh + 30f), bw, bh), "ÇIKIŞ", 54)) Application.Quit();

        int money = SaveData.GetMoney(database != null ? database.startMoney : 0);
        ui.Text(new Rect(20f, ui.H - 70f, ui.W - 40f, 50f), "Para: " + UiKit.Money(money), 30, TextAnchor.MiddleCenter, Color.white);
        ui.End();
    }
}

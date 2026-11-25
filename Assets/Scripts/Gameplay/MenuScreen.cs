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

        float bw = 560f, bh = 120f, gap = 30f, y = ui.H * 0.38f;
        int saved = SaveData.GetLevel();
        int levelCount = database != null ? database.levels.Length : 8;
        bool hasSave = saved > 0 && saved < levelCount;

        if (ui.Button(new Rect(cx - bw / 2f, y, bw, bh), hasSave ? "DEVAM ET\nLevel " + (saved + 1) : "OYNA", hasSave ? 40 : 54))
            SceneManager.LoadScene(SaveData.MineScene);
        y += bh + gap;

        if (hasSave)
        {
            if (ui.Button(new Rect(cx - bw / 2f, y, bw, bh), "YENİ OYUN", 54))
            {
                SaveData.SetLevel(0);   // para ve yükseltmeler korunur
                SceneManager.LoadScene(SaveData.MineScene);
            }
            y += bh + gap;
        }

        if (ui.Button(new Rect(cx - bw / 2f, y, bw, bh), "MAĞAZA", 54))
        {
            SaveData.ReturnScene = SaveData.MenuScene;
            SceneManager.LoadScene(SaveData.ShopScene);
        }
        y += bh + gap;
        if (ui.Button(new Rect(cx - bw / 2f, y, bw, bh), "ÇIKIŞ", 54)) Application.Quit();

        int money = SaveData.GetMoney(database != null ? database.startMoney : 0);
        ui.Text(new Rect(20f, ui.H - 70f, ui.W - 40f, 50f), "Para: " + UiKit.Money(money), 30, TextAnchor.MiddleCenter, Color.white);
        ui.End();
    }
}

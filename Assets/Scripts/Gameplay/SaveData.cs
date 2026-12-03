using UnityEngine;

/// <summary>Sahneler arası kalıcı veri: para ve yükseltme seviyeleri (PlayerPrefs).</summary>
public static class SaveData
{
    public const string MenuScene = "AnaMenu";
    public const string MineScene = "SampleScene";   // Maden Sahnesi
    public const string ShopScene = "Magaza";

    /// <summary>Mağazadan "Geri" denince dönülecek sahne.</summary>
    public static string ReturnScene = MenuScene;

    public static int GetMoney(int defaultValue)
    {
        return PlayerPrefs.HasKey("money") ? PlayerPrefs.GetInt("money") : defaultValue;
    }

    public static void SetMoney(int value)
    {
        PlayerPrefs.SetInt("money", Mathf.Max(0, value));
        PlayerPrefs.Save();
    }

    /// <summary>Kaldığın level (0 tabanlı). Oyun kapanınca buradan devam edilir.</summary>
    public static int GetLevel() { return PlayerPrefs.GetInt("level", 0); }

    public static void SetLevel(int index)
    {
        PlayerPrefs.SetInt("level", Mathf.Max(0, index));
        PlayerPrefs.Save();
    }

    /// <summary>Birleştirme tahtasındaki kazmalar: slot başına seviye, virgülle ayrılmış (0 = boş).</summary>
    public static string GetBoard() { return PlayerPrefs.GetString("board", ""); }
    public static void SetBoard(string value) { PlayerPrefs.SetString("board", value ?? ""); PlayerPrefs.Save(); }

    /// <summary>Mağazadan kaç kazma alındığı (kazma fiyatı artışı için).</summary>
    public static int GetPurchases() { return PlayerPrefs.GetInt("purchases", 0); }
    public static void SetPurchases(int n) { PlayerPrefs.SetInt("purchases", Mathf.Max(0, n)); PlayerPrefs.Save(); }

    public static int GetUpgrade(int id) { return PlayerPrefs.GetInt("up" + id, 0); }

    public static void SetUpgrade(int id, int level)
    {
        PlayerPrefs.SetInt("up" + id, level);
        PlayerPrefs.Save();
    }

    /// <summary>Para, level ve yükseltmeleri siler; ses/titreşim ayarları korunur.</summary>
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey("money");
        PlayerPrefs.DeleteKey("level");
        PlayerPrefs.DeleteKey("board");
        PlayerPrefs.DeleteKey("purchases");
        for (int i = 0; i < Upgrades.Count; i++) PlayerPrefs.DeleteKey("up" + i);
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}

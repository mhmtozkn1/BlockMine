using UnityEngine;

/// <summary>Sahneler arası kalıcı veri: para, level, yükseltmeler, tahtadaki kazmalar (PlayerPrefs). Sonsuz mod kendi kaydını ayrı tutar.</summary>
public static class SaveData
{
    public const string MenuScene = "AnaMenu";
    public const string MineScene = "SampleScene";   // Maden Sahnesi
    public const string EndlessScene = "Sonsuz";     // Sonsuz mod sahnesi
    public const string ShopScene = "Magaza";

    /// <summary>Mağazadan "Geri" denince dönülecek sahne.</summary>
    public static string ReturnScene = MenuScene;

    /// <summary>Sonsuz modda mı? Doğruysa tüm kayıtlar "e_" önekiyle ayrı tutulur (para, level, yükseltmeler, kazmalar).</summary>
    public static bool Endless;

    public static string CurrentMineScene { get { return Endless ? EndlessScene : MineScene; } }

    static string K(string key) { return Endless ? "e_" + key : key; }

    public static int GetMoney(int defaultValue)
    {
        return PlayerPrefs.HasKey(K("money")) ? PlayerPrefs.GetInt(K("money")) : defaultValue;
    }

    public static void SetMoney(int value)
    {
        PlayerPrefs.SetInt(K("money"), Mathf.Max(0, value));
        PlayerPrefs.Save();
    }

    /// <summary>Kaldığın level (0 tabanlı). Oyun kapanınca buradan devam edilir.</summary>
    public static int GetLevel() { return PlayerPrefs.GetInt(K("level"), 0); }

    /// <summary>Başka bir modun kayıtlı level'ına bakar (ana menüde göstermek için).</summary>
    public static int PeekLevel(bool endless)
    {
        bool old = Endless;
        Endless = endless;
        int v = GetLevel();
        Endless = old;
        return v;
    }

    public static void SetLevel(int index)
    {
        PlayerPrefs.SetInt(K("level"), Mathf.Max(0, index));
        PlayerPrefs.Save();
    }

    /// <summary>Birleştirme tahtasındaki kazmalar: slot başına seviye, virgülle ayrılmış (0 = boş).</summary>
    public static string GetBoard() { return PlayerPrefs.GetString(K("board"), ""); }
    public static void SetBoard(string value) { PlayerPrefs.SetString(K("board"), value ?? ""); PlayerPrefs.Save(); }

    /// <summary>Mağazadan kaç kazma alındığı (kazma fiyatı artışı için).</summary>
    public static int GetPurchases() { return PlayerPrefs.GetInt(K("purchases"), 0); }
    public static void SetPurchases(int n) { PlayerPrefs.SetInt(K("purchases"), Mathf.Max(0, n)); PlayerPrefs.Save(); }

    public static int GetUpgrade(int id) { return PlayerPrefs.GetInt(K("up" + id), 0); }

    public static void SetUpgrade(int id, int level)
    {
        PlayerPrefs.SetInt(K("up" + id), level);
        PlayerPrefs.Save();
    }

    /// <summary>Para, level, kazmalar ve yükseltmeleri (normal ve sonsuz mod) siler; ses/titreşim ayarları ve başarımlar korunur.</summary>
    public static void ResetProgress()
    {
        foreach (string prefix in new[] { "", "e_" })
        {
            PlayerPrefs.DeleteKey(prefix + "money");
            PlayerPrefs.DeleteKey(prefix + "level");
            PlayerPrefs.DeleteKey(prefix + "board");
            PlayerPrefs.DeleteKey(prefix + "purchases");
            for (int i = 0; i < Upgrades.Count; i++) PlayerPrefs.DeleteKey(prefix + "up" + i);
        }
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}

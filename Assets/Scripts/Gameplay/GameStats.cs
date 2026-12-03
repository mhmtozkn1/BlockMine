using UnityEngine;

/// <summary>Kalıcı oyun istatistikleri (başarımlar bunlara bakar). PlayerPrefs'te saklanır; "İlerlemeyi sıfırla" bunları silmez.</summary>
public static class GameStats
{
    static int Get(string k) { return PlayerPrefs.GetInt("st_" + k, 0); }
    static void Set(string k, int v) { PlayerPrefs.SetInt("st_" + k, v); }

    public static int TotalEarned { get { return Get("earned"); } }
    public static int MaxMoney { get { return Get("maxmoney"); } }
    public static int BlocksBroken { get { return Get("blocks"); } }
    public static int RubiesBroken { get { return Get("rubies"); } }
    public static int Merges { get { return Get("merges"); } }
    public static int LevelsCompleted { get { return Get("levels"); } }
    public static int EndlessLevels { get { return Get("elevels"); } }
    public static int HighestPickaxe { get { return Get("pick"); } }

    public static void AddBlock(bool chainBlock, int earned)
    {
        Set("blocks", BlocksBroken + 1);
        if (chainBlock) Set("rubies", RubiesBroken + 1);
        long total = (long)TotalEarned + earned;
        Set("earned", total > int.MaxValue ? int.MaxValue : (int)total);
    }

    public static void AddMerge() { Set("merges", Merges + 1); }
    public static void NoteMoney(int money) { if (money > MaxMoney) Set("maxmoney", money); }
    public static void NotePickaxe(int level) { if (level > HighestPickaxe) Set("pick", level); }
    public static void NoteLevelsCompleted(int count) { if (count > LevelsCompleted) Set("levels", count); }
    public static void NoteEndlessLevels(int count) { if (count > EndlessLevels) Set("elevels", count); }
    public static void Save() { PlayerPrefs.Save(); }
}

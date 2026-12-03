using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Başarım tanımı: kimlik, başlık, açıklama ve kazanma koşulu.</summary>
public class Achievement
{
    public string id, title, desc;
    public Func<bool> check;
    public Achievement(string id, string title, string desc, Func<bool> check)
    {
        this.id = id; this.title = title; this.desc = desc; this.check = check;
    }
}

/// <summary>Başarım listesi ve kilit durumu (PlayerPrefs). Yeni başarım eklemek için All dizisine bir satır eklemek yeter.</summary>
public static class Achievements
{
    public static readonly Achievement[] All =
    {
        new Achievement("ilk_kazi",   "İLK KAZI",           "İlk bloğunu kır.",               () => GameStats.BlocksBroken >= 1),
        new Achievement("madenci",    "MADENCİ",            "100 blok kır.",                  () => GameStats.BlocksBroken >= 100),
        new Achievement("usta",       "USTA MADENCİ",       "1000 blok kır.",                 () => GameStats.BlocksBroken >= 1000),
        new Achievement("ilk_birles", "İLK BİRLEŞTİRME",    "İki kazmayı birleştir.",         () => GameStats.Merges >= 1),
        new Achievement("birles_usta","BİRLEŞTİRME USTASI", "25 kez kazma birleştir.",        () => GameStats.Merges >= 25),
        new Achievement("zengin",     "ZENGİN",             "1.000 para biriktir.",           () => GameStats.MaxMoney >= 1000),
        new Achievement("altin_avci", "ALTIN AVCISI",       "10.000 para biriktir.",          () => GameStats.MaxMoney >= 10000),
        new Achievement("hazine",     "HAZİNE SAHİBİ",      "100.000 para biriktir.",         () => GameStats.MaxMoney >= 100000),
        new Achievement("ruby_avci",  "RUBY AVCISI",        "İlk ruby bloğunu kır.",          () => GameStats.RubiesBroken >= 1),
        new Achievement("zincir",     "ZİNCİR USTASI",      "20 ruby bloğu kır.",             () => GameStats.RubiesBroken >= 20),
        new Achievement("derin",      "DERİNLERE İNDİN",    "3 level bitir.",                 () => GameStats.LevelsCompleted >= 3),
        new Achievement("kral",       "MADEN KRALI",        "Tüm level'ları bitir.",          () => GameStats.LevelsCompleted >= 8),
        new Achievement("elmas_kazma","ELMAS KAZMA",        "Elmas kazma seviyesine ulaş.",   () => GameStats.HighestPickaxe >= 7),
        new Achievement("sonsuz25",   "SONSUZ 25",          "Sonsuz modda 25 level bitir.",   () => GameStats.EndlessLevels >= 25),
        new Achievement("sonsuz50",   "SONSUZ USTASI",      "Sonsuz modu bitir (50 level).",  () => GameStats.EndlessLevels >= 50),
        new Achievement("ruby_kazma", "RUBY KAZMA",         "En yüksek kazmaya ulaş.",        () => GameStats.HighestPickaxe >= 9),
    };

    public static bool IsUnlocked(int i) { return PlayerPrefs.GetInt("ach_" + All[i].id, 0) == 1; }

    public static int UnlockedCount
    {
        get { int n = 0; for (int i = 0; i < All.Length; i++) if (IsUnlocked(i)) n++; return n; }
    }

    /// <summary>Şartı sağlanan ama henüz kilidi açılmamış başarımları açar ve listeler.</summary>
    public static List<Achievement> CheckNew()
    {
        List<Achievement> fresh = new List<Achievement>();
        for (int i = 0; i < All.Length; i++)
        {
            if (IsUnlocked(i) || !All[i].check()) continue;
            PlayerPrefs.SetInt("ach_" + All[i].id, 1);
            fresh.Add(All[i]);
        }
        if (fresh.Count > 0) PlayerPrefs.Save();
        return fresh;
    }
}

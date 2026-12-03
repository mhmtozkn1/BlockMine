using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sonsuz mod level'ları: 50 level kodla üretilir. Derinleştikçe daha değerli bloklar çıkar (eski bloklarla karışık),
/// bloklar sağlamlaşır ve ödüller artar. Arka plan ve mağaza kazması normal level'lardan alınır.
/// </summary>
public static class EndlessLevels
{
    public const int Count = 50;

    static readonly List<LevelData> cache = new List<LevelData>();
    static GameDatabase cachedFor;

    public static LevelData Get(GameDatabase db, int n)
    {
        if (cachedFor != db) { cache.Clear(); cachedFor = db; }
        n = Mathf.Clamp(n, 0, Count - 1);
        while (cache.Count <= n) cache.Add(Make(db, cache.Count));
        return cache[n];
    }

    static LevelData Make(GameDatabase db, int n)
    {
        int last = db.levels.Length - 1;
        int tier = n == 0 ? 0 : Mathf.Min(last, 1 + (n - 1) / 7);   // her 7 level'da bir sonraki bölge
        LevelData b = db.levels[tier];

        LevelData lv = ScriptableObject.CreateInstance<LevelData>();
        lv.hideFlags = HideFlags.HideAndDontSave;
        lv.levelName = "Sonsuz " + (n + 1);   // bölge adı uzun olduğu için HUD'a sığsın diye yazılmaz
        lv.rows = 12;
        lv.shopPickaxeLevel = b.shopPickaxeLevel;
        lv.background = b.background;
        lv.backgroundSprite = b.backgroundSprite;
        lv.backgroundWidth = b.backgroundWidth;
        lv.backgroundSurface = b.backgroundSurface;
        lv.undergroundColor = b.undergroundColor;
        lv.topRowBlock = n == 0 ? b.topRowBlock : null;
        lv.seed = 5000 + n * 31;
        lv.healthMult = 1f + 0.06f * n;
        lv.rewardMult = 1f + 0.05f * n;
        lv.spawns = Mix(db, tier);
        return lv;
    }

    // Bu bölgenin ve önceki iki bölgenin bloklarını karıştırır; eski bloklar daha seyrek çıkar.
    static LevelData.SpawnEntry[] Mix(GameDatabase db, int tier)
    {
        List<LevelData.SpawnEntry> list = new List<LevelData.SpawnEntry>();
        for (int j = Mathf.Max(0, tier - 2); j <= tier; j++)
        {
            float f = j == tier ? 1f : (j == tier - 1 ? 0.6f : 0.3f);
            LevelData.SpawnEntry[] src = db.levels[j].spawns;
            if (src == null) continue;
            foreach (LevelData.SpawnEntry e in src)
            {
                if (e == null || e.block == null) continue;
                list.Add(new LevelData.SpawnEntry { block = e.block, weightTop = e.weightTop * f, weightBottom = e.weightBottom * f });
            }
        }
        return list.ToArray();
    }
}

using UnityEngine;

/// <summary>Mağazadaki 3 kalıcı yükseltme: Kazma Gücü, Kazı Hızı, Gelir Çarpanı.</summary>
public static class Upgrades
{
    public const int Count = 3;
    /// <summary>Normal modda 10, sonsuz modda 30 seviyeye kadar yükseltilebilir.</summary>
    public static int MaxLevel { get { return SaveData.Endless ? 30 : 10; } }

    public static readonly string[] Names = { "Kazma Gücü", "Kazı Hızı", "Gelir Çarpanı" };
    static readonly int[] BaseCost = { 100, 100, 150 };

    public static int Level(int id) { return SaveData.GetUpgrade(id); }
    public static bool IsMax(int id) { return Level(id) >= MaxLevel; }

    public static int Cost(int id)
    {
        return Mathf.RoundToInt(BaseCost[id] * Mathf.Pow(1.5f, Level(id)));
    }

    public static float DamageMult { get { return 1f + 0.10f * Level(0); } }
    public static float HitIntervalMult { get { return Mathf.Pow(0.92f, Level(1)); } }   // vuruşlar arası süre kısalır
    public static float RewardMult { get { return 1f + 0.10f * Level(2); } }

    public static string Effect(int id)
    {
        int l = Level(id);
        switch (id)
        {
            case 0: return "Hasar +%" + (l * 10);
            case 1: return "Vuruş hızı +%" + Mathf.RoundToInt((1f / Mathf.Pow(0.92f, l) - 1f) * 100f);
            default: return "Para +%" + (l * 10);
        }
    }

    /// <summary>Yükseltmeyi satın alır. Başarılıysa true.</summary>
    public static bool TryBuy(int id, ref int money)
    {
        if (IsMax(id)) return false;
        int cost = Cost(id);
        if (money < cost) return false;
        money -= cost;
        SaveData.SetUpgrade(id, Level(id) + 1);
        return true;
    }
}

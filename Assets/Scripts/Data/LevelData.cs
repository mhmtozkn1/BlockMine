using System;
using UnityEngine;

/// <summary>Bir level: kaç satır blok var, hangi bloklar hangi olasılıkla çıkar.</summary>
[CreateAssetMenu(menuName = "BlockMine/Level Data", fileName = "NewLevel")]
public class LevelData : ScriptableObject
{
    public string levelName = "Level";
    [Min(1)] public int rows = 10;
    [Tooltip("Bu level'da mağazada satılan kazma seviyesi (1 = Tahta, 4 = Demir, 7 = Elmas)")]
    [Min(1)] public int shopPickaxeLevel = 1;
    public Color background = new Color(0.43f, 0.7f, 0.95f);
    [Tooltip("Doluysa level'ın en üst satırı tamamen bu bloktan oluşur (ör. Level 1'de çimenli toprak)")]
    public BlockData topRowBlock;
    [Tooltip("0 = level sırasına göre otomatik. Aynı sayı her zaman aynı blok dizilimini verir.")]
    public int seed = 0;
    public SpawnEntry[] spawns;

    [Header("Zorluk çarpanları (sonsuz modda kodla ayarlanır; normal level'larda 1)")]
    [Min(0.1f)] public float healthMult = 1f;
    [Min(0.1f)] public float rewardMult = 1f;

    [Header("Arka plan görseli (boşsa sadece arka plan rengi)")]
    public Sprite backgroundSprite;
    [Tooltip("Görselin dünyadaki genişliği (birim)")]
    public float backgroundWidth = 22f;
    [Tooltip("Görselde yer yüzeyinin yüksekliği (0 = üst kenar, 1 = alt kenar). -1 = görseli level'ın ortasına koy.")]
    public float backgroundSurface = -1f;
    [Tooltip("Görselin altında kalan alanın rengi (yalnızca yüzeyli görsellerde)")]
    public Color undergroundColor = new Color(0.13f, 0.11f, 0.12f, 1f);

    [Serializable]
    public class SpawnEntry
    {
        public BlockData block;
        [Tooltip("Level'ın en üst satırındaki çıkma ağırlığı")] public float weightTop = 1f;
        [Tooltip("Level'ın en alt satırındaki çıkma ağırlığı")] public float weightBottom = 1f;
    }
}

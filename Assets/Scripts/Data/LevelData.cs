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

    [Serializable]
    public class SpawnEntry
    {
        public BlockData block;
        [Tooltip("Level'ın en üst satırındaki çıkma ağırlığı")] public float weightTop = 1f;
        [Tooltip("Level'ın en alt satırındaki çıkma ağırlığı")] public float weightBottom = 1f;
    }
}

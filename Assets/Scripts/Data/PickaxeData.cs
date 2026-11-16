using UnityEngine;

/// <summary>Bir kazma seviyesinin ayarları. Aynı seviyeli iki kazma birleşince bir üst seviye olur.</summary>
[CreateAssetMenu(menuName = "BlockMine/Pickaxe Data", fileName = "NewPickaxe")]
public class PickaxeData : ScriptableObject
{
    public string displayName = "Kazma";
    public int level = 1;
    public Sprite sprite;
    public Color tint = Color.white;
    [Min(0.1f)] public float damage = 5f;
    [Min(0.05f)] public float hitInterval = 0.4f;
    [Min(1)] public int durability = 10;   // tur başına dayanıklılık (vuruş sayısı)
    [Min(1f)] public float fallSpeed = 9f;
    [Min(0)] public int buyCost = 20;      // mağazada satılırken başlangıç fiyatı
}

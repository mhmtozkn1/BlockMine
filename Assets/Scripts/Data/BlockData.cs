using UnityEngine;

/// <summary>Bir blok türünün (toprak, taş, kömür...) ayarları.</summary>
[CreateAssetMenu(menuName = "BlockMine/Block Data", fileName = "NewBlock")]
public class BlockData : ScriptableObject
{
    public string displayName = "Blok";
    public Sprite sprite;
    [Min(1f)] public float maxHealth = 10f;
    [Min(0)] public int reward = 1;

    public Color vfxColor = Color.white;   // kırılma/vuruş parçacık rengi

    [Header("Hasar görselleri (boşsa blok sadece kararır)")]
    public Sprite lightDamageSprite;   // hafif kırık (can ~%66 altı)
    public Sprite heavyDamageSprite;   // çok kırık (can ~%33 altı)

    [Header("Özgün mekanik: Zincirleme Reaksiyon (0 = kapalı)")]
    [Min(0)] public int chainRadius = 0;
    public float chainDamage = 0f;
}

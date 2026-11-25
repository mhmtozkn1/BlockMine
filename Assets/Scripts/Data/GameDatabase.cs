using UnityEngine;

/// <summary>Oyunun tüm verisini tek yerde toplar. GameManager bunu kullanır.</summary>
[CreateAssetMenu(menuName = "BlockMine/Game Database", fileName = "GameDatabase")]
public class GameDatabase : ScriptableObject
{
    public BlockData[] blocks;
    public PickaxeData[] pickaxes;
    public LevelData[] levels;
    public Font uiFont;          // Arayüz fontu (Assets/Fonts/PressStart2P.ttf)
    public Sprite boardSprite;   // Birleştirme paneli (Assets/Sprites/UI/MergeBoard.png)
    [Header("Efektler (Assets/Prefabs/VFX)")]
    public GameObject hitVfx, breakVfx, chainVfx, mergeVfx;
    public Sprite torchSprite;   // Mesale.png (3. level'dan itibaren duvarlarda)

    [Header("Ekonomi")]
    public int startMoney = 30;
    public int baseToolCost = 20;
    public float toolCostGrowth = 1.15f;

    public PickaxeData GetPickaxe(int level)
    {
        if (pickaxes == null || pickaxes.Length == 0) return null;
        return pickaxes[Mathf.Clamp(level - 1, 0, pickaxes.Length - 1)];
    }
}

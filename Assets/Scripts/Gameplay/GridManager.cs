using UnityEngine;

/// <summary>5 sütunlu blok ızgarasını kurar ve yönetir. Row 0 en üst satırdır, aşağı doğru artar.</summary>
public class GridManager : MonoBehaviour
{
    public const int Columns = 5;
    public const float CellSize = 1f;
    public const float TorchX = 3.0f;   // meşalelerin duvardaki yatay konumu (±)

    public event System.Action<Block> BlockDestroyed;

    Block[,] blocks;
    readonly System.Collections.Generic.List<GameObject> torches = new System.Collections.Generic.List<GameObject>();
    public Sprite torchSprite;
    /// <summary>Scene'de hazır dizilmiş level kullanılıyorsa onun kökü (yoksa null).</summary>
    public Transform ActiveRoot { get; private set; }
    public GameObject hitVfx, breakVfx, chainVfx;
    int rows;
    int remaining;

    public int Rows { get { return rows; } }
    /// <summary>Bu level'daki blokların can çarpanı (sonsuz modda artar).</summary>
    public float HealthMult { get; private set; }
    public int TotalBlocks { get; private set; }
    public int RemainingBlocks { get { return remaining; } }
    public bool IsCleared { get { return remaining <= 0; } }

    public float ColumnX(int c) { return (c - (Columns - 1) / 2f) * CellSize; }
    public float RowY(int r) { return -(r + 0.5f) * CellSize; }

    public void Build(LevelData level, int levelIndex = 0)
    {
        Clear();
        HealthMult = level.healthMult > 0f ? level.healthMult : 1f;

        // Scene'de bu level için hazır dizilmiş bir "Level N" nesnesi varsa onu oyna.
        LevelRoot[] roots = FindObjectsByType<LevelRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        LevelRoot chosen = null;
        foreach (LevelRoot r in roots) if (r.index == levelIndex) chosen = r;
        if (chosen != null)
        {
            BuildFromScene(chosen, roots);
            return;
        }

        BlockData[,] layout = LevelBuilder.Generate(level, levelIndex);
        rows = layout.GetLength(1);
        blocks = new Block[Columns, rows];
        remaining = 0;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                if (layout[c, r] != null) CreateBlock(layout[c, r], c, r);
            }
        }

        TotalBlocks = remaining;

        if (torchSprite != null && levelIndex >= Torch.FirstLevelIndex)
        {
            for (int r = 2; r < rows; r += 4)
            {
                torches.Add(Torch.Create(transform, torchSprite, new Vector3(-TorchX, RowY(r), 0f), false));
                torches.Add(Torch.Create(transform, torchSprite, new Vector3(TorchX, RowY(r), 0f), true));
            }
        }
    }

    void BuildFromScene(LevelRoot root, LevelRoot[] all)
    {
        foreach (LevelRoot r in all) r.gameObject.SetActive(r == root);   // sırası gelen level dışındakiler gizlenir
        root.transform.position = Vector3.zero;                            // oyun koordinatı: ilk satırın üstü y = 0
        ActiveRoot = root.transform;

        rows = Mathf.Max(1, root.rows);
        blocks = new Block[Columns, rows];
        remaining = 0;
        foreach (Block b in root.GetComponentsInChildren<Block>(true))
        {
            if (b.Col < 0 || b.Col >= Columns || b.Row < 0 || b.Row >= rows) continue;
            b.Adopt(this);
            blocks[b.Col, b.Row] = b;
            remaining++;
        }
        TotalBlocks = remaining;
    }

    void Clear()
    {
        ActiveRoot = null;
        foreach (GameObject tg in torches) if (tg != null) Destroy(tg);
        torches.Clear();
        if (blocks == null) return;
        foreach (Block b in blocks)
        {
            if (b != null) Destroy(b.gameObject);
        }
        blocks = null;
        remaining = 0;
    }

    void CreateBlock(BlockData d, int c, int r)
    {
        GameObject go = new GameObject("Block");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(ColumnX(c), RowY(r), 0f);
        Block b = go.AddComponent<Block>();
        b.Init(this, d, c, r);
        blocks[c, r] = b;
        remaining++;
    }

    public Block GetBlock(int c, int r)
    {
        if (blocks == null || c < 0 || c >= Columns || r < 0 || r >= rows) return null;
        return blocks[c, r];
    }

    /// <summary>Bir sütundaki en üstteki (hâlâ duran) blok.</summary>
    public Block GetTopBlock(int col)
    {
        if (blocks == null) return null;
        for (int r = 0; r < rows; r++)
        {
            if (blocks[col, r] != null) return blocks[col, r];
        }
        return null;
    }

    /// <summary>Block.Break tarafından çağrılır.</summary>
    public void OnBlockBroken(Block b)
    {
        blocks[b.Col, b.Row] = null;
        remaining--;
        if (BlockDestroyed != null) BlockDestroyed(b);

        // Özgün mekanik: zincirleme reaksiyon (ör. ruby çevresindeki blokları da kırar)
        int rad = b.Data.chainRadius;
        if (rad > 0 && b.Data.chainDamage > 0f)
        {
            Vfx.Play(chainVfx, b.transform.position, b.Data.vfxColor);
            for (int dc = -rad; dc <= rad; dc++)
            {
                for (int dr = -rad; dr <= rad; dr++)
                {
                    if (dc == 0 && dr == 0) continue;
                    Block nb = GetBlock(b.Col + dc, b.Row + dr);
                    if (nb == null) continue;
                    IDamageable n = nb;
                    n.TakeDamage(b.Data.chainDamage);
                }
            }
        }
    }
}

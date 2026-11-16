using UnityEngine;

/// <summary>5 sütunlu blok ızgarasını kurar ve yönetir. Row 0 en üst satırdır, aşağı doğru artar.</summary>
public class GridManager : MonoBehaviour
{
    public const int Columns = 5;
    public const float CellSize = 1f;

    public event System.Action<Block> BlockDestroyed;

    Block[,] blocks;
    int rows;
    int remaining;

    public int Rows { get { return rows; } }
    public bool IsCleared { get { return remaining <= 0; } }

    public float ColumnX(int c) { return (c - (Columns - 1) / 2f) * CellSize; }
    public float RowY(int r) { return -(r + 0.5f) * CellSize; }

    public void Build(LevelData level)
    {
        Clear();
        rows = Mathf.Max(1, level.rows);
        blocks = new Block[Columns, rows];
        remaining = 0;

        for (int r = 0; r < rows; r++)
        {
            float t = rows > 1 ? r / (float)(rows - 1) : 0f;
            for (int c = 0; c < Columns; c++)
            {
                BlockData d = (r == 0 && level.topRowBlock != null) ? level.topRowBlock : PickBlock(level, t);
                if (d == null) continue;
                CreateBlock(d, c, r);
            }
        }
    }

    void Clear()
    {
        if (blocks == null) return;
        foreach (Block b in blocks)
        {
            if (b != null) Destroy(b.gameObject);
        }
        blocks = null;
        remaining = 0;
    }

    BlockData PickBlock(LevelData level, float t)
    {
        if (level.spawns == null) return null;

        float total = 0f;
        foreach (LevelData.SpawnEntry e in level.spawns)
        {
            if (e.block == null) continue;
            float w = Mathf.Lerp(e.weightTop, e.weightBottom, t);
            if (w > 0f) total += w;
        }
        if (total <= 0f) return null;

        float pick = Random.value * total;
        BlockData last = null;
        foreach (LevelData.SpawnEntry e in level.spawns)
        {
            if (e.block == null) continue;
            float w = Mathf.Lerp(e.weightTop, e.weightBottom, t);
            if (w <= 0f) continue;
            last = e.block;
            pick -= w;
            if (pick <= 0f) return e.block;
        }
        return last;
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
            for (int dc = -rad; dc <= rad; dc++)
            {
                for (int dr = -rad; dr <= rad; dr++)
                {
                    if (dc == 0 && dr == 0) continue;
                    Block n = GetBlock(b.Col + dc, b.Row + dr);
                    if (n != null) n.TakeDamage(b.Data.chainDamage);
                }
            }
        }
    }
}

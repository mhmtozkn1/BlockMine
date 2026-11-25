using UnityEngine;

/// <summary>
/// Bir level'ın blok dizilimini üretir. Aynı level her zaman aynı dizilimi verir (sabit tohum),
/// böylece editördeki önizleme ile oyundaki level birebir aynıdır.
/// </summary>
public static class LevelBuilder
{
    public static BlockData[,] Generate(LevelData level, int levelIndex)
    {
        int rows = Mathf.Max(1, level.rows);
        BlockData[,] result = new BlockData[GridManager.Columns, rows];
        int seed = level.seed != 0 ? level.seed : 1000 + levelIndex * 7919;
        System.Random rng = new System.Random(seed);

        for (int r = 0; r < rows; r++)
        {
            float t = rows > 1 ? r / (float)(rows - 1) : 0f;
            for (int c = 0; c < GridManager.Columns; c++)
            {
                result[c, r] = (r == 0 && level.topRowBlock != null) ? level.topRowBlock : Pick(level, t, rng);
            }
        }
        return result;
    }

    static BlockData Pick(LevelData level, float t, System.Random rng)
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

        float pick = (float)rng.NextDouble() * total;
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
}

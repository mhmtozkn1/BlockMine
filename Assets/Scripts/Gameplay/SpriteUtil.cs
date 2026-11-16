using UnityEngine;

public static class SpriteUtil
{
    static Sprite white;

    /// <summary>1x1 birimlik düz beyaz sprite (sprite atanmamışsa yedek).</summary>
    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                Texture2D t = Texture2D.whiteTexture;
                white = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
            }
            return white;
        }
    }
}

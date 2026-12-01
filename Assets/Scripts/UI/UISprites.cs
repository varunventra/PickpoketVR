using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime-safe UI sprites. A UI Image with Type = Filled ignores fillAmount
/// when it has no sprite (Unity draws the full rect), so every filled bar needs one.
/// </summary>
public static class UISprites
{
    static Sprite s_white;

    public static Sprite White
    {
        get
        {
            if (s_white == null)
            {
                var tex = Texture2D.whiteTexture;
                s_white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                s_white.name = "UISprites.White";
            }
            return s_white;
        }
    }

    /// <summary>Make sure a Filled image actually fills (assigns a sprite if missing).</summary>
    public static void EnsureFillable(Image img)
    {
        if (img == null) return;
        if (img.sprite == null) img.sprite = White;
        if (img.type != Image.Type.Filled)
        {
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
        }
        img.fillOrigin = (int)Image.OriginHorizontal.Left;
    }
}

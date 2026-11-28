using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Generates simple cartoony pixel-art sprites for loot items at runtime.
/// Each icon is a 64x64 Texture2D drawn procedurally.
/// </summary>
public static class ItemIconGenerator
{
    static Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite GetIcon(LootItem item)
    {
        if (cache.TryGetValue(item.itemName, out var cached))
            return cached;

        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; // pixel art look
        Clear(tex, Color.clear);

        switch (item.itemName)
        {
            case "Wallet":      DrawWallet(tex); break;
            case "Phone":       DrawPhone(tex); break;
            case "Watch":       DrawWatch(tex); break;
            case "Keys":        DrawKeys(tex); break;
            case "Gold Chain":  DrawChain(tex); break;
            case "Loose Change":DrawCoins(tex); break;
            case "Condom":      DrawCondom(tex); break;
            case "Used Tissue": DrawTissue(tex); break;
            case "Lint Ball":   DrawLint(tex); break;
            case "Gum Wrapper": DrawWrapper(tex); break;
            case "Old Receipt": DrawReceipt(tex); break;
            case "Fidget Spinner": DrawSpinner(tex); break;
            case "Broken Earbuds": DrawEarbuds(tex); break;
            case "Expired Coupon": DrawCoupon(tex); break;
            case "Business Card":  DrawCard(tex); break;
            case "Half-eaten Candy": DrawCandy(tex); break;
            default:            DrawGeneric(tex, item.itemColor); break;
        }

        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 64);
        cache[item.itemName] = sprite;
        return sprite;
    }

    static void Clear(Texture2D tex, Color c)
    {
        var pixels = new Color[64 * 64];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = c;
        tex.SetPixels(pixels);
    }

    static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
    {
        for (int px = x; px < x + w && px < 64; px++)
            for (int py = y; py < y + h && py < 64; py++)
                if (px >= 0 && py >= 0) tex.SetPixel(px, py, c);
    }

    static void FillCircle(Texture2D tex, int cx, int cy, int r, Color c)
    {
        for (int x = cx - r; x <= cx + r; x++)
            for (int y = cy - r; y <= cy + r; y++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                    if (x >= 0 && x < 64 && y >= 0 && y < 64)
                        tex.SetPixel(x, y, c);
    }

    static void DrawOutline(Texture2D tex, int x, int y, int w, int h, Color c, int t = 2)
    {
        FillRect(tex, x, y, w, t, c);           // bottom
        FillRect(tex, x, y + h - t, w, t, c);   // top
        FillRect(tex, x, y, t, h, c);           // left
        FillRect(tex, x + w - t, y, t, h, c);   // right
    }

    // === VALUABLE ITEMS ===

    static void DrawWallet(Texture2D tex)
    {
        Color brown = new Color(0.55f, 0.35f, 0.15f);
        Color darkBrown = new Color(0.35f, 0.2f, 0.08f);
        Color card = new Color(0.3f, 0.5f, 0.8f);
        FillRect(tex, 10, 14, 44, 36, brown);
        DrawOutline(tex, 10, 14, 44, 36, darkBrown);
        FillRect(tex, 32, 14, 2, 36, darkBrown); // fold line
        // Credit card peeking out
        FillRect(tex, 36, 28, 14, 10, card);
        // Cash peeking out
        FillRect(tex, 14, 36, 16, 8, new Color(0.4f, 0.7f, 0.35f));
    }

    static void DrawPhone(Texture2D tex)
    {
        Color body = new Color(0.15f, 0.15f, 0.18f);
        Color screen = new Color(0.3f, 0.6f, 0.9f);
        FillRect(tex, 16, 8, 32, 48, body);
        DrawOutline(tex, 16, 8, 32, 48, new Color(0.25f, 0.25f, 0.3f), 2);
        FillRect(tex, 20, 14, 24, 34, screen);
        // Camera dot
        FillCircle(tex, 32, 52, 2, new Color(0.2f, 0.2f, 0.25f));
        // Home button
        FillCircle(tex, 32, 11, 2, new Color(0.25f, 0.25f, 0.3f));
    }

    static void DrawWatch(Texture2D tex)
    {
        Color gold = new Color(1f, 0.84f, 0f);
        Color face = new Color(0.95f, 0.95f, 0.9f);
        Color dark = new Color(0.6f, 0.5f, 0f);
        // Band
        FillRect(tex, 26, 4, 12, 16, gold);
        FillRect(tex, 26, 44, 12, 16, gold);
        // Watch face
        FillCircle(tex, 32, 32, 14, gold);
        FillCircle(tex, 32, 32, 11, face);
        // Hands
        FillRect(tex, 31, 32, 2, 9, dark);  // minute
        FillRect(tex, 32, 31, 7, 2, dark);  // hour
        FillCircle(tex, 32, 32, 2, dark);    // center dot
    }

    static void DrawKeys(Texture2D tex)
    {
        Color metal = new Color(0.8f, 0.75f, 0.5f);
        Color ring = new Color(0.7f, 0.7f, 0.75f);
        // Key ring
        FillCircle(tex, 20, 42, 10, ring);
        FillCircle(tex, 20, 42, 6, Color.clear);
        // Key 1
        FillRect(tex, 24, 18, 6, 24, metal);
        FillRect(tex, 30, 18, 4, 3, metal);
        FillRect(tex, 30, 24, 4, 3, metal);
        // Key 2
        FillRect(tex, 34, 22, 6, 20, new Color(0.6f, 0.6f, 0.65f));
        FillRect(tex, 40, 22, 4, 3, new Color(0.6f, 0.6f, 0.65f));
    }

    static void DrawChain(Texture2D tex)
    {
        Color gold = new Color(1f, 0.76f, 0.03f);
        Color shine = new Color(1f, 0.9f, 0.4f);
        // Chain links in a curve
        for (int i = 0; i < 8; i++)
        {
            int x = 10 + i * 6;
            int y = 32 + (int)(Mathf.Sin(i * 0.8f) * 10);
            FillCircle(tex, x, y, 4, gold);
            FillCircle(tex, x, y, 2, shine);
        }
    }

    static void DrawCoins(Texture2D tex)
    {
        Color gold = new Color(0.85f, 0.7f, 0.1f);
        Color silver = new Color(0.75f, 0.75f, 0.8f);
        Color copper = new Color(0.72f, 0.45f, 0.2f);
        FillCircle(tex, 22, 26, 10, copper);
        FillCircle(tex, 36, 30, 10, silver);
        FillCircle(tex, 30, 40, 10, gold);
        // Shine dots
        FillCircle(tex, 28, 43, 2, new Color(1f, 0.9f, 0.4f));
    }

    // === JUNK ITEMS ===

    static void DrawCondom(Texture2D tex)
    {
        Color wrap = new Color(0.8f, 0.2f, 0.3f);
        Color foil = new Color(0.9f, 0.35f, 0.4f);
        // Square wrapper
        FillRect(tex, 14, 14, 36, 36, wrap);
        DrawOutline(tex, 14, 14, 36, 36, new Color(0.6f, 0.1f, 0.15f), 2);
        // Circle imprint
        FillCircle(tex, 32, 32, 10, foil);
        FillCircle(tex, 32, 32, 8, wrap);
        // Zigzag edge
        FillRect(tex, 14, 48, 36, 2, new Color(0.6f, 0.1f, 0.15f));
    }

    static void DrawTissue(Texture2D tex)
    {
        Color white = new Color(0.92f, 0.92f, 0.88f);
        Color wrinkle = new Color(0.8f, 0.8f, 0.75f);
        // Crumpled tissue shape
        FillCircle(tex, 32, 32, 18, white);
        FillCircle(tex, 26, 36, 8, wrinkle);
        FillCircle(tex, 38, 28, 6, wrinkle);
        FillCircle(tex, 30, 24, 5, wrinkle);
    }

    static void DrawLint(Texture2D tex)
    {
        Color grey = new Color(0.6f, 0.6f, 0.6f);
        FillCircle(tex, 32, 32, 12, grey);
        FillCircle(tex, 28, 36, 6, new Color(0.65f, 0.65f, 0.65f));
        FillCircle(tex, 36, 28, 5, new Color(0.55f, 0.55f, 0.55f));
        // Fuzzy bits
        FillCircle(tex, 22, 32, 3, new Color(0.5f, 0.5f, 0.52f));
        FillCircle(tex, 40, 36, 3, new Color(0.5f, 0.5f, 0.52f));
    }

    static void DrawWrapper(Texture2D tex)
    {
        Color blue = new Color(0.3f, 0.7f, 0.9f);
        Color stripe = new Color(0.9f, 0.9f, 0.95f);
        FillRect(tex, 12, 18, 40, 28, blue);
        DrawOutline(tex, 12, 18, 40, 28, new Color(0.2f, 0.5f, 0.7f));
        // Stripes
        FillRect(tex, 12, 24, 40, 3, stripe);
        FillRect(tex, 12, 36, 40, 3, stripe);
        // Crumpled corners
        FillRect(tex, 8, 26, 6, 12, blue);
        FillRect(tex, 50, 26, 6, 12, blue);
    }

    static void DrawReceipt(Texture2D tex)
    {
        Color paper = new Color(0.95f, 0.93f, 0.85f);
        Color ink = new Color(0.3f, 0.3f, 0.3f);
        FillRect(tex, 16, 8, 32, 48, paper);
        // Text lines
        for (int i = 0; i < 7; i++)
            FillRect(tex, 20, 42 - i * 6, 24, 2, ink);
        // Torn bottom
        for (int x = 16; x < 48; x += 4)
            FillRect(tex, x, 8, 2, 3, Color.clear);
    }

    static void DrawSpinner(Texture2D tex)
    {
        Color body = new Color(0.2f, 0.6f, 0.9f);
        Color center = new Color(0.7f, 0.7f, 0.75f);
        // Three arms
        FillCircle(tex, 32, 44, 8, body);
        FillCircle(tex, 20, 22, 8, body);
        FillCircle(tex, 44, 22, 8, body);
        // Connecting arms
        FillRect(tex, 28, 32, 8, 14, body);
        FillRect(tex, 20, 24, 14, 6, body);
        FillRect(tex, 34, 24, 14, 6, body);
        // Center bearing
        FillCircle(tex, 32, 30, 6, center);
        FillCircle(tex, 32, 30, 3, new Color(0.5f, 0.5f, 0.55f));
    }

    static void DrawEarbuds(Texture2D tex)
    {
        Color wire = new Color(0.1f, 0.1f, 0.1f);
        Color bud = new Color(0.85f, 0.85f, 0.88f);
        // Tangled wire
        FillRect(tex, 30, 12, 2, 40, wire);
        FillRect(tex, 20, 24, 12, 2, wire);
        FillRect(tex, 32, 32, 12, 2, wire);
        FillRect(tex, 20, 24, 2, 10, wire);
        FillRect(tex, 42, 32, 2, 10, wire);
        // Earbuds
        FillCircle(tex, 20, 20, 5, bud);
        FillCircle(tex, 44, 44, 5, bud);
        // Broken mark
        FillRect(tex, 42, 42, 4, 1, new Color(0.9f, 0.2f, 0.2f));
    }

    static void DrawCoupon(Texture2D tex)
    {
        Color paper = new Color(1f, 0.95f, 0.5f);
        Color text = new Color(0.8f, 0.2f, 0.2f);
        FillRect(tex, 10, 18, 44, 28, paper);
        DrawOutline(tex, 10, 18, 44, 28, new Color(0.7f, 0.6f, 0.2f));
        // "EXPIRED" stamp
        FillRect(tex, 14, 28, 36, 8, text);
        // Dashed border
        for (int x = 12; x < 52; x += 6)
        {
            FillRect(tex, x, 18, 3, 2, new Color(0.7f, 0.6f, 0.2f));
            FillRect(tex, x, 44, 3, 2, new Color(0.7f, 0.6f, 0.2f));
        }
    }

    static void DrawCard(Texture2D tex)
    {
        Color card = new Color(0.95f, 0.95f, 0.95f);
        FillRect(tex, 10, 16, 44, 32, card);
        DrawOutline(tex, 10, 16, 44, 32, new Color(0.7f, 0.7f, 0.7f));
        // Name line
        FillRect(tex, 16, 36, 24, 3, new Color(0.2f, 0.2f, 0.2f));
        // Title line
        FillRect(tex, 16, 30, 16, 2, new Color(0.5f, 0.5f, 0.5f));
        // Logo square
        FillRect(tex, 38, 26, 10, 10, new Color(0.3f, 0.5f, 0.8f));
    }

    static void DrawCandy(Texture2D tex)
    {
        Color wrap = new Color(0.9f, 0.4f, 0.1f);
        Color candy = new Color(0.95f, 0.6f, 0.3f);
        Color bite = new Color(0.6f, 0.3f, 0.1f);
        // Wrapper
        FillRect(tex, 8, 22, 48, 20, wrap);
        // Wrapper twists
        FillRect(tex, 4, 28, 8, 8, wrap);
        FillRect(tex, 52, 28, 8, 8, wrap);
        // Candy visible (bitten)
        FillCircle(tex, 24, 32, 10, candy);
        // Bite mark
        FillCircle(tex, 18, 36, 6, Color.clear);
        FillCircle(tex, 20, 34, 3, bite);
    }

    static void DrawGeneric(Texture2D tex, Color c)
    {
        FillRect(tex, 14, 14, 36, 36, c);
        DrawOutline(tex, 14, 14, 36, 36, Color.black);
        FillRect(tex, 28, 24, 8, 2, Color.white);
        FillRect(tex, 28, 32, 8, 2, Color.white);
        FillRect(tex, 28, 40, 8, 2, Color.white);
    }
}

using UnityEngine;

/// <summary>Gera sprites placeholder (Square e Circle) com PPU 16: 1 sprite = 1 célula do grid.</summary>
public static class PlaceholderSprites
{
    private static Sprite square, circle, ring, glow;

    /// <summary>Quadrado branco 16x16 (tingido via SpriteRenderer.color / Tile.color).</summary>
    public static Sprite Square => square != null ? square : (square = Make(false));
    /// <summary>Círculo branco 16x16.</summary>
    public static Sprite Circle => circle != null ? circle : (circle = Make(true));

    /// <summary>Anel 32x32 (PPU 32 = 1 unidade de diâmetro) com miolo translúcido; usado para mostrar o raio de limpeza.</summary>
    public static Sprite Ring => ring != null ? ring : (ring = MakeRing());

    /// <summary>Brilho radial suave (64x64, PPU 32 = 2 unidades de diâmetro): usado nas luminárias.</summary>
    public static Sprite Glow => glow != null ? glow : (glow = MakeGlow());

    private static Sprite MakeGlow()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 32f;
                float a = Mathf.Clamp01(1f - d); a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
    }

    private static Sprite MakeRing()
    {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        const float r = 15.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                // borda forte, miolo bem suave, fora transparente
                float a = d > r + 0.5f ? 0f : d > r - 1.8f ? 0.9f : 0.10f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
    }

    private static Sprite Make(bool round)
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - 7.5f, dy = y - 7.5f;
                bool inside = !round || dx * dx + dy * dy <= 7.6f * 7.6f;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f); // PPU = 16
    }
}

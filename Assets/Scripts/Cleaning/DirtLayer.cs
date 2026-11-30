using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Parte VISUAL da sujeira de uma sala: espelha as matrizes do Room numa Texture2D.
/// Efeitos: a sujeira é OPACA (cobre os objetos); a opacidade vira o alfa (fade gradual); a borda entre limpo e sujo
/// brilha; e cada pixel recém-limpo dá um lampejo branco que se apaga (reflexo de "recém-limpo").
/// </summary>
public class DirtLayer : MonoBehaviour
{
    /// <summary>Cor por tipo (0 limpo, 1 poeira, 2 lama, 3 oxidação, 4 graxa). Alfa 255 = opaco (camufla o que está embaixo).</summary>
    private static readonly Color32[] Palette =
    {
        new Color32(0, 0, 0, 0), new Color32(128, 132, 142, 255), new Color32(96, 66, 38, 255),
        new Color32(152, 82, 32, 255), new Color32(46, 66, 74, 255)
    };

    private Room room;
    private Texture2D tex;
    private Color32[] colors;
    private float[] flash;
    private readonly List<int> active = new List<int>();
    private bool dirty;

    public void Init(Room r, int sortingOrder, FilterMode filter)
    {
        room = r;
        tex = new Texture2D(r.PxW, r.PxH, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
        colors = new Color32[r.PxW * r.PxH];
        flash = new float[r.PxW * r.PxH];
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, r.PxW, r.PxH), Vector2.zero, r.Ppu);
        sr.sortingOrder = sortingOrder;
        RefreshAll();
    }

    public void SetFilter(FilterMode f) { if (tex != null) tex.filterMode = f; }
    public void RefreshAll() { Refresh(0, 0, room.PxW - 1, room.PxH - 1); }

    /// <summary>Inicia o lampejo de "recém-limpo" no pixel.</summary>
    public void Flash(int idx)
    {
        if (flash[idx] > 0f) return;
        flash[idx] = 1f;
        active.Add(idx);
    }

    /// <summary>Recalcula as cores do retângulo (inclusivo): tipo + opacidade, brilho de borda e lampejo.</summary>
    public void Refresh(int x0, int y0, int x1, int y1)
    {
        int w = room.PxW, h = room.PxH;
        x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); x1 = Mathf.Min(w - 1, x1); y1 = Mathf.Min(h - 1, y1);
        var types = room.Types; var amts = room.Amounts;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * w + x;
                float a = amts[i];
                if (a <= 0f) { colors[i] = flash[i] > 0f ? FlashColor(flash[i]) : default; continue; }
                Color32 p = Palette[types[i]];
                float r = p.r, g = p.g, b = p.b;
                // Borda: pixel sujo encostado num pixel limpo clareia (linha de brilho entre limpo e sujo).
                bool edge = (x > 0 && amts[i - 1] <= 0f) || (x < w - 1 && amts[i + 1] <= 0f)
                         || (y > 0 && amts[i - w] <= 0f) || (y < h - 1 && amts[i + w] <= 0f);
                if (edge) { float k = 0.5f * (a / 255f); r += (255f - r) * k; g += (255f - g) * k; b += (255f - b) * k; }
                colors[i] = new Color32((byte)r, (byte)g, (byte)b, (byte)(p.a * a / 255f)); // opacidade vira alfa
            }
        dirty = true;
    }

    private static Color32 FlashColor(float f) => new Color32(255, 250, 220, (byte)(170f * f * f));

    private void Update()
    {
        // Apaga os lampejos aos poucos (~0,4 s).
        for (int k = active.Count - 1; k >= 0; k--)
        {
            int i = active[k];
            flash[i] -= Time.deltaTime * 2.5f;
            if (flash[i] <= 0f)
            {
                flash[i] = 0f;
                if (room.Amounts[i] <= 0f) colors[i] = default;
                active[k] = active[active.Count - 1]; active.RemoveAt(active.Count - 1);
            }
            else if (room.Amounts[i] <= 0f) colors[i] = FlashColor(flash[i]);
            dirty = true;
        }
    }

    private void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        tex.SetPixelData(colors, 0);
        tex.Apply(false);
    }
}

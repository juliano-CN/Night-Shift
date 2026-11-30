using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Uma sala/ala do museu. A sujeira é uma MÁSCARA DE PIXELS: <c>types</c> (0 limpo, 1 poeira, 2 lama, 3 oxidação,
/// 4 graxa) e <c>amounts</c> (opacidade float 0-255, a transparência parcial também é salva).
/// Um pixel só conta como "limpo" quando a opacidade chega a 0. O DirtLayer desenha; este script só guarda dados.
/// </summary>
public class Room : MonoBehaviour
{
    [SerializeField] private string roomId;
    /// <summary>Canto inferior esquerdo da sala (unidades do mundo).</summary>
    [SerializeField] private Vector2Int origin;
    [SerializeField] private int width = 24;
    [SerializeField] private int height = 14;
    [SerializeField] private int seed = 1;
    /// <summary>Relíquias da sala (cada uma tem uma sub-região 4x4 sempre suja).</summary>
    [SerializeField] private List<Relic> relics = new List<Relic>();
    /// <summary>Fração da sala coberta de sujeira (1 = 100%).</summary>
    [SerializeField, Range(0f, 1f)] private float dirtCoverage = 1f;
    /// <summary>Esta sala tem zonas de graxa (exige o Steam Cleaner)?</summary>
    [SerializeField] private bool hasGrease = false;
    [SerializeField] private Color floorColorA = new Color(0.12f, 0.16f, 0.24f);
    [SerializeField] private Color floorColorB = new Color(0.14f, 0.19f, 0.27f);

    private byte[] types;
    private float[] amounts;
    private int ppu, pxW, pxH;
    private int totalDirty;
    private int cleaned;

    public string Id => roomId;
    public Vector2Int Origin => origin;
    public int Width => width;
    public int Height => height;
    public IReadOnlyList<Relic> Relics => relics;
    public Color FloorA => floorColorA;
    public Color FloorB => floorColorB;
    public byte[] Types => types;
    public float[] Amounts => amounts;
    public int Ppu => ppu;
    public int PxW => pxW;
    public int PxH => pxH;
    public int TotalDirty => totalDirty;
    public int Remaining => totalDirty - cleaned;
    /// <summary>PorcentagemLimpa = pixels que chegaram a 0 / total de pixels sujos × 100.</summary>
    public float PercentClean => totalDirty == 0 ? 100f : cleaned * 100f / totalDirty;
    public bool IsComplete => cleaned >= totalDirty;

    /// <summary>Tipo da "zona" no ponto (Perlin de baixa frequência).</summary>
    private static byte ZoneType(float u, float v, bool grease)
    {
        float n = Mathf.PerlinNoise((u + 100f) * 0.12f, (v + 100f) * 0.12f);
        if (grease) return (byte)(n < 0.50f ? 1 : n < 0.58f ? 2 : n < 0.66f ? 3 : 4);
        return (byte)(n < 0.52f ? 1 : n < 0.62f ? 2 : 3);
    }

    /// <summary>Gera a sujeira inicial determinística e conta o total.</summary>
    public void GenerateInitial(int pixelsPerUnit)
    {
        ppu = pixelsPerUnit; pxW = width * ppu; pxH = height * ppu;
        types = new byte[pxW * pxH];
        amounts = new float[pxW * pxH];
        for (int y = 0; y < pxH; y++)
            for (int x = 0; x < pxW; x++)
            {
                float u = x / (float)ppu + seed, v = y / (float)ppu + seed;
                if (dirtCoverage < 1f && Mathf.PerlinNoise(u * 0.23f, v * 0.23f) > dirtCoverage) continue;
                int i = y * pxW + x;
                types[i] = ZoneType(u, v, hasGrease);
                amounts[i] = 255f;
            }
        // Área das relíquias: sempre suja, com as MESMAS zonas de tipo do resto (não denuncia o objeto).
        foreach (var r in relics)
        {
            RectInt rect = PixelRect(r);
            for (int y = rect.yMin; y < rect.yMax; y++)
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    if (x < 0 || y < 0 || x >= pxW || y >= pxH) continue;
                    int i = y * pxW + x;
                    if (types[i] == 0) types[i] = ZoneType(x / (float)ppu + seed, y / (float)ppu + seed, hasGrease);
                    amounts[i] = 255f;
                }
        }
        totalDirty = CountRemaining(new RectInt(0, 0, pxW, pxH));
        cleaned = 0;
    }

    public RectInt PixelRect(Relic r) =>
        new RectInt((r.RegionMin.x - origin.x) * ppu, (r.RegionMin.y - origin.y) * ppu, r.RegionSize.x * ppu, r.RegionSize.y * ppu);

    /// <summary>Retângulo central (onde fica o pedestal) da área da relíquia.</summary>
    public RectInt PedestalRect(Relic r)
    {
        var rc = PixelRect(r);
        return new RectInt(rc.x + rc.width / 4, rc.y + rc.height / 4, rc.width / 2, rc.height / 2);
    }

    /// <summary>Apaga a sujeira sob um retângulo do mundo (usado sob loja e lixeiras, que cobririam a sujeira).</summary>
    public void ClearWorldRect(Rect r)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - origin.x) * ppu)), x1 = Mathf.Min(pxW, Mathf.CeilToInt((r.xMax - origin.x) * ppu));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - origin.y) * ppu)), y1 = Mathf.Min(pxH, Mathf.CeilToInt((r.yMax - origin.y) * ppu));
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++) { types[y * pxW + x] = 0; amounts[y * pxW + x] = 0f; }
    }

    /// <summary>Recalcula o total de pixels sujos (depois de limpar as zonas) e zera o progresso.</summary>
    public void RecountTotal() { totalDirty = CountRemaining(new RectInt(0, 0, pxW, pxH)); cleaned = 0; }

    /// <summary>Recalcula o progresso a partir do que ainda resta sujo.</summary>
    public void RecomputeCleaned() { cleaned = Mathf.Max(0, totalDirty - CountRemaining(new RectInt(0, 0, pxW, pxH))); }

    public bool ContainsCell(int x, int y) => x >= origin.x && y >= origin.y && x < origin.x + width && y < origin.y + height;
    public void AddCleaned(int n) { cleaned += n; }

    public int CountRemaining(RectInt r)
    {
        int c = 0;
        for (int y = Mathf.Max(0, r.yMin); y < Mathf.Min(pxH, r.yMax); y++)
            for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(pxW, r.xMax); x++)
            {
                int i = y * pxW + x;
                if (types[i] != 0 && amounts[i] > 0f) c++;
            }
        return c;
    }

    /// <summary>Fração (0-1) da sujeira já removida no retângulo (considera a transparência parcial).</summary>
    public float RemovedFraction(RectInt r)
    {
        float sum = 0f; int n = 0;
        for (int y = Mathf.Max(0, r.yMin); y < Mathf.Min(pxH, r.yMax); y++)
            for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(pxW, r.xMax); x++) { sum += amounts[y * pxW + x]; n++; }
        return n == 0 ? 0f : 1f - sum / (255f * n);
    }

    public void WipeRect(RectInt r)
    {
        for (int y = Mathf.Max(0, r.yMin); y < Mathf.Min(pxH, r.yMax); y++)
            for (int x = Mathf.Max(0, r.xMin); x < Mathf.Min(pxW, r.xMax); x++)
            {
                int i = y * pxW + x;
                if (types[i] != 0 && amounts[i] > 0f) cleaned++;
                types[i] = 0; amounts[i] = 0f;
            }
    }

    public void WipeAll() { WipeRect(new RectInt(0, 0, pxW, pxH)); }

    // ---------- Save: triplas (repetições, tipo, opacidade 0-255) + Base64 ----------
    private byte AmountByte(int i)
    {
        int a = Mathf.RoundToInt(amounts[i]);
        return types[i] == 0 || a <= 0 ? (byte)0 : (byte)Mathf.Clamp(a, 1, 255);
    }

    /// <summary>SerializeGrid: percorre a máscara e grava sequências iguais de (tipo, opacidade), inclusive transparências parciais.</summary>
    public string SerializeGrid()
    {
        int n = pxW * pxH;
        var list = new List<byte>();
        int i = 0;
        while (i < n)
        {
            byte am = AmountByte(i);
            byte ty = am == 0 ? (byte)0 : types[i];
            int run = 1;
            while (i + run < n && run < 255)
            {
                byte am2 = AmountByte(i + run);
                byte ty2 = am2 == 0 ? (byte)0 : types[i + run];
                if (am2 != am || ty2 != ty) break;
                run++;
            }
            list.Add((byte)run); list.Add(ty); list.Add(am);
            i += run;
        }
        return Convert.ToBase64String(list.ToArray());
    }

    /// <summary>DeserializeGrid: ignora saves de tamanho diferente (mantém a sujeira inicial) e recalcula o progresso.</summary>
    public void DeserializeGrid(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        byte[] data;
        try { data = Convert.FromBase64String(s); } catch (FormatException) { return; }
        int n = pxW * pxH, pos = 0;
        var t = new byte[n]; var a = new float[n];
        for (int k = 0; k + 2 < data.Length; k += 3)
        {
            int run = data[k]; byte ty = data[k + 1]; byte am = data[k + 2];
            if (pos + run > n) return;
            for (int j = 0; j < run; j++) { t[pos] = am == 0 ? (byte)0 : ty; a[pos] = am; pos++; }
        }
        if (pos != n) return;
        types = t; amounts = a;
        cleaned = Mathf.Max(0, totalDirty - CountRemaining(new RectInt(0, 0, pxW, pxH)));
    }
}

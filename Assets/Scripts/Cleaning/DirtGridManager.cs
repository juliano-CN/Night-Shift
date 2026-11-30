using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Limpeza GRADUAL por máscara de pixels: a cada tick reduz a opacidade da sujeira do tipo certo dentro do círculo;
/// o que some vai para a mochila (limitada). Também: dica de ferramenta errada (Probe), descoberta/restauração
/// de relíquias, lampejos nos pixels limpos, lascas voando até o jogador e iluminação de progresso das salas.
/// </summary>
public class DirtGridManager : MonoBehaviour
{
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private List<Room> rooms = new List<Room>();
    [SerializeField] private CleanFx fx;
    /// <summary>Sprite do piso (tingido pela cor de cada sala). Se vazio, usa um quadrado placeholder.</summary>
    [SerializeField] private Sprite floorSprite;
    /// <summary>Resolução da máscara (pixels por unidade).</summary>
    [SerializeField] private int pixelsPerUnit = 16;
    /// <summary>Segundos para a sujeira sumir com o círculo parado (dividido pelo power-up Cleaning Speed).</summary>
    [SerializeField] private float cleanSeconds = 2f;
    /// <summary>Suavidade da borda: 0 = dura (pixel art), 1 = bem suave.</summary>
    [SerializeField, Range(0f, 1f)] private float edgeSoftness = 0f;
    /// <summary>Alvo das lascas voadoras (o jogador).</summary>
    [SerializeField] private Transform chipTarget;

    private const float MaxSoftBand = 0.8f;
    private const float RoomTolerance = 0.002f;
    private const float RegionTolerance = 0.01f;
    /// <summary>Fração da área do pedestal limpa para a relíquia ser "descoberta".</summary>
    private const float DiscoverFraction = 0.10f;

    private readonly Dictionary<Room, DirtLayer> layers = new Dictionary<Room, DirtLayer>();
    private readonly HashSet<Room> touched = new HashSet<Room>();
    private readonly HashSet<Room> changedRooms = new HashSet<Room>();
    private readonly int[] other = new int[5];
    private readonly HashSet<Relic> discovered = new HashSet<Relic>();

    /// <summary>Resultado da sondagem do último círculo principal: há sujeira do tipo certo / de outro tipo?</summary>
    public bool LastHadTarget { get; private set; }
    public bool LastHadOther { get; private set; }
    public ToolType LastNeededTool { get; private set; }

    public IReadOnlyList<Room> Rooms => rooms;

    public IEnumerable<Relic> AllRelics
    {
        get { foreach (var r in rooms) foreach (var rel in r.Relics) yield return rel; }
    }

    public int TotalRelics { get { int n = 0; foreach (var r in rooms) n += r.Relics.Count; return n; } }

    public float EdgeSoftness
    {
        get => edgeSoftness;
        set { edgeSoftness = Mathf.Clamp01(value); ApplyFilter(); }
    }

    private void OnValidate() { if (Application.isPlaying) ApplyFilter(); }

    private void ApplyFilter()
    {
        var f = edgeSoftness > 0.001f ? FilterMode.Bilinear : FilterMode.Point;
        foreach (var l in layers.Values) l.SetFilter(f);
    }

    /// <summary>Gera/carrega a máscara de cada sala, cria camada visual + iluminação e pinta o piso.</summary>
    public void Initialize(SaveData data)
    {
        // Objetos marcados com DirtFreeZone (loja, lixeiras) não têm sujeira embaixo, mesmo se movidos no editor.
        var zones = FindObjectsByType<DirtFreeZone>(FindObjectsSortMode.None);
        foreach (var room in rooms)
        {
            room.GenerateInitial(pixelsPerUnit);
            foreach (var z in zones) room.ClearWorldRect(z.WorldRect);
            room.RecountTotal();
            var entry = data.mapaSujeira.Find(e => e.sala == room.Id);
            if (entry != null) room.DeserializeGrid(entry.grid);
            foreach (var z in zones) room.ClearWorldRect(z.WorldRect); // objeto movido depois de um save antigo
            room.RecomputeCleaned();

            var go = new GameObject("DirtLayer");
            go.transform.SetParent(room.transform, false);
            go.transform.position = new Vector3(room.Origin.x, room.Origin.y, 0f);
            var layer = go.AddComponent<DirtLayer>();
            layer.Init(room, 3, edgeSoftness > 0.001f ? FilterMode.Bilinear : FilterMode.Point);
            layers[room] = layer;

            var a = MakeTile(room.FloorA); var b = MakeTile(room.FloorB);
            for (int x = 0; x < room.Width; x++)
                for (int y = 0; y < room.Height; y++)
                    floorTilemap.SetTile(new Vector3Int(room.Origin.x + x, room.Origin.y + y, 0), (x + y) % 2 == 0 ? a : b);

            foreach (var relic in room.Relics)
            {
                bool restored = room.CountRemaining(room.PixelRect(relic)) == 0;
                relic.SetRestored(restored, false);
                if (restored) GameManager.Instance.MarkRelic(relic.Id);
                bool disc = restored || room.RemovedFraction(room.PedestalRect(relic)) >= DiscoverFraction;
                relic.SetDiscovered(disc);
                if (disc) discovered.Add(relic);
            }
        }
    }

    private Tile MakeTile(Color c)
    {
        var t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = floorSprite != null ? floorSprite : PlaceholderSprites.Square;
        t.color = c;
        return t;
    }

    public Room GetRoomAt(Vector3 world)
    {
        int x = Mathf.FloorToInt(world.x), y = Mathf.FloorToInt(world.y);
        foreach (var r in rooms) if (r.ContainsCell(x, y)) return r;
        return null;
    }

    /// <summary>
    /// Limpeza gradual no círculo (center, radius). "speed" escala a velocidade (o ímã usa menos que 1) e "probe"
    /// indica se este é o círculo principal (atualiza a dica de ferramenta errada). Retorna os "pixels de sujeira" coletados.
    /// </summary>
    public float CleanAt(Vector2 center, ToolType tool, float radius, float dt, float speed, bool probe)
    {
        var gm = GameManager.Instance;
        if (probe) { LastHadTarget = false; LastHadOther = false; System.Array.Clear(other, 0, other.Length); }
        float budgetPx = gm.BagSpace * pixelsPerUnit * pixelsPerUnit;
        if (budgetPx <= 0f) return 0f; // mochila cheia: vá até uma lixeira

        byte target = (byte)ToolInfo.Cleans(tool);
        float band = edgeSoftness * MaxSoftBand;
        float outer = radius + band;
        float secs = Mathf.Max(0.05f, cleanSeconds / gm.CleanSpeedMult);
        float rate = 255f / secs * dt * speed * gm.ToolSpeed(tool); // o nível da ferramenta acelera a limpeza do tipo dela
        float coinPerPixel = ToolInfo.Reward((DirtType)target) * gm.ToolCoinBonus(tool) / (pixelsPerUnit * pixelsPerUnit);
        float usedPx = 0f;
        bool full = false;
        touched.Clear(); changedRooms.Clear();

        foreach (var room in rooms)
        {
            if (!gm.IsWingUnlocked(room.Id)) continue;
            int ppu = room.Ppu;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((center.x - outer - room.Origin.x) * ppu));
            int x1 = Mathf.Min(room.PxW - 1, Mathf.CeilToInt((center.x + outer - room.Origin.x) * ppu));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((center.y - outer - room.Origin.y) * ppu));
            int y1 = Mathf.Min(room.PxH - 1, Mathf.CeilToInt((center.y + outer - room.Origin.y) * ppu));
            if (x0 > x1 || y0 > y1) continue;

            var layer = layers[room];
            var types = room.Types; var amts = room.Amounts;
            int removed = 0; bool changed = false;
            for (int y = y0; y <= y1 && !full; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * room.PxW + x;
                    byte ty = types[i];
                    if (ty == 0 || amts[i] <= 0f) continue;
                    var p = new Vector2(room.Origin.x + (x + 0.5f) / ppu, room.Origin.y + (y + 0.5f) / ppu);
                    float d = Vector2.Distance(p, center);
                    if (ty != target) { if (probe && d <= radius) other[ty]++; continue; } // tipo errado: só conta para a dica
                    if (d > outer) continue;
                    if (probe && d <= radius) LastHadTarget = true;
                    float f = 1f;
                    if (d > radius) { float t = (d - radius) / band; f = 1f - t * t * (3f - 2f * t); }
                    float delta = Mathf.Min(amts[i], rate * f);
                    if (delta <= 0f) continue;
                    float px = delta / 255f;
                    if (px >= budgetPx) { px = budgetPx; delta = px * 255f; full = true; }
                    budgetPx -= px; usedPx += px;
                    float na = amts[i] - delta;
                    if (na <= 0.5f) { na = 0f; types[i] = 0; removed++; layer.Flash(i); } // chegou a 0: conta como limpo
                    amts[i] = na;
                    changed = true;
                    if (full) break;
                }
            if (changed) { layer.Refresh(x0 - 1, y0 - 1, x1 + 1, y1 + 1); changedRooms.Add(room); }
            if (removed > 0) { room.AddCleaned(removed); touched.Add(room); }
            if (full) break;
        }

        if (probe)
        {
            int best = 3; // ignora poucos pixels soltos
            for (int ty = 1; ty < other.Length; ty++)
                if (ty != target && other[ty] > best) { best = other[ty]; LastHadOther = true; LastNeededTool = (ToolType)(ty - 1); }
        }
        if (usedPx <= 0f) return 0f;

        gm.AddToBag(usedPx / (pixelsPerUnit * pixelsPerUnit), usedPx * coinPerPixel);
        if (fx != null)
        {
            Color c = FxColor((DirtType)target);
            int tl = gm.GetToolLevel(tool); // mais nível = mais partículas e mais lascas voando
            if (Random.value < 0.4f + 0.2f * (tl - 1)) { Vector2 at = center + Random.insideUnitCircle * radius * 0.9f; fx.Burst(new Vector3(at.x, at.y, 0f), c, 2 * tl); }
            if (chipTarget != null) fx.Fly(new Vector3(center.x, center.y, 0f), c, Mathf.Clamp(Mathf.CeilToInt(usedPx / 10f * (1f + 0.5f * (tl - 1))), 1, 4 + 2 * tl), chipTarget);
        }

        // Descoberta: primeiro vislumbre do pedestal escondido.
        foreach (var room in changedRooms)
            foreach (var relic in room.Relics)
                if (!discovered.Contains(relic) && room.RemovedFraction(room.PedestalRect(relic)) >= DiscoverFraction)
                {
                    discovered.Add(relic); relic.SetDiscovered(true); gm.NotifyDiscovered(relic);
                }

        foreach (var room in touched)
        {
            foreach (var relic in room.Relics)
            {
                if (relic.IsRestored) continue;
                RectInt rect = room.PixelRect(relic);
                if (room.CountRemaining(rect) > Mathf.CeilToInt(rect.width * rect.height * RegionTolerance)) continue;
                room.WipeRect(rect);
                layers[room].Refresh(rect.xMin - 1, rect.yMin - 1, rect.xMax, rect.yMax);
                if (fx != null) fx.Burst(relic.transform.position, new Color(1f, 0.85f, 0.3f), 60);
                gm.RestoreRelic(relic);
            }
            if (!room.IsComplete && room.Remaining <= Mathf.CeilToInt(room.TotalDirty * RoomTolerance))
            {
                room.WipeAll();
                layers[room].RefreshAll();
            }
            gm.OnRoomProgress(room);
        }
        return usedPx;
    }

    private static Color FxColor(DirtType t) =>
        t == DirtType.Dust ? new Color(0.9f, 0.9f, 0.9f) : t == DirtType.Mud ? new Color(0.5f, 0.35f, 0.2f)
        : t == DirtType.Rust ? new Color(1f, 0.8f, 0.3f) : new Color(0.4f, 0.8f, 0.9f);
}

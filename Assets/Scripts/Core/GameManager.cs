using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

/// <summary>
/// Estado central: moedas, ferramentas, power-ups (loja), mochila/lixeira, combo, marcos, conquistas, alas,
/// relíquias, save/load e eventos. A UI escuta os eventos; os efeitos de câmera/áudio são disparados aqui.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private DirtGridManager dirtGrid;
    [SerializeField] private SaveSystem saveSystem;
    [SerializeField] private List<Door> doors = new List<Door>();
    /// <summary>Capacidade base da mochila (unidades² de sujeira); o power-up "Bag" soma +20 por nível.</summary>
    [SerializeField] private float bagBase = 40f;

    public event Action StateChanged;
    public event Action GameCompleted;
    public event Action<Relic> RelicRestored;
    public event Action<Relic> RelicDiscovered;
    public event Action<string> WingUnlocked;
    /// <summary>(idSala, porcentagem, moedas de bônus)</summary>
    public event Action<string, int, int> MilestoneReached;
    public event Action<string> AchievementUnlocked;
    /// <summary>(moedas recebidas, esvaziada pelo robô?)</summary>
    public event Action<int, bool> BagEmptied;

    /// <summary>Verdadeiro após "New Game": a cena recarrega e o jogo já começa sem passar pelo menu.</summary>
    private static bool autoStartNext;

    public bool IsReady { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool UiOpen { get; set; }
    /// <summary>Verdadeiro durante cenas de câmera (restauração de relíquia, abertura de porta).</summary>
    public bool CinematicActive { get; set; }
    public bool InputBlocked => !IsPlaying || UiOpen || CinematicActive;
    /// <summary>Ferramenta necessária para a sujeira que está sob o círculo (-1 = sem dica).</summary>
    public int HintTool { get; set; } = -1;

    private SaveData data = new SaveData();
    private bool completedShown;
    private float comboCharge, comboIdle, botTimer;

    private void Awake() { Instance = this; }

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;
        yield return L.Load(); // textos em memória (assíncrono, compatível com WebGL)
        data = saveSystem.Load() ?? new SaveData();
        dirtGrid.Initialize(data);
        foreach (var d in doors) d.SetOpen(IsWingUnlocked(d.WingId), false);
        completedShown = AllRoomsComplete();
        IsReady = true;
        if (autoStartNext) { autoStartNext = false; IsPlaying = true; }
        StateChanged?.Invoke();
    }

    public void StartGame() { if (IsReady) IsPlaying = true; }

    /// <summary>Existe um save para carregar?</summary>
    public bool HasSave => saveSystem.HasSave();

    /// <summary>"New Game": apaga o save, recarrega a cena e já começa a jogar (sem passar pelo menu de novo).</summary>
    public void NewGameAndStart()
    {
        IsReady = false; // impede auto-save durante o reload
        saveSystem.Delete();
        autoStartNext = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void Update()
    {
        // Avisa a plataforma (ex.: CrazyGames SDK) quando o jogo está realmente em jogo (sem menu/painel/cena).
        PlatformHooks.SetGameplay(IsReady && IsPlaying && !UiOpen && !CinematicActive);
        // Robô-aspirador: esvazia a mochila sozinho a cada X segundos enquanto houver sujeira carregada.
        if (!IsReady || !IsPlaying) return;
        float interval = BotInterval;
        if (interval > 0f && data.sujeiraCarregada > 0.01f)
        {
            botTimer += Time.deltaTime;
            if (botTimer >= interval) { botTimer = 0f; EmptyBag(true); }
        }
        else botTimer = 0f;
    }

    // ================= Loja: níveis, custos e efeitos =================
    public static int MaxLevel(ShopItem i)
    {
        switch (i)
        {
            case ShopItem.Radius: case ShopItem.Bag: case ShopItem.CleanSpeed: case ShopItem.CoinMult: return 4;
            case ShopItem.MoveSpeed: case ShopItem.Detector: case ShopItem.Magnet: case ShopItem.Bot: return 3;
            case ShopItem.RemoteShop: return 1;
            default: return 3; // ferramentas
        }
    }

    private static int BasePrice(ShopItem i)
    {
        switch (i)
        {
            case ShopItem.ToolDuster: return 30; case ShopItem.ToolMop: return 50;
            case ShopItem.ToolPolisher: return 100; case ShopItem.ToolSteamer: return 180;
            case ShopItem.Radius: return 40; case ShopItem.Bag: return 50; case ShopItem.CleanSpeed: return 60;
            case ShopItem.MoveSpeed: return 40; case ShopItem.CoinMult: return 120; case ShopItem.Detector: return 80;
            case ShopItem.Magnet: return 90; case ShopItem.Bot: return 150; default: return 200;
        }
    }

    public int GetLevel(ShopItem i)
    {
        if (ShopInfo.IsTool(i)) return data.nivelFerramentas.Get(ShopInfo.ToTool(i));
        var m = data.melhorias;
        switch (i)
        {
            case ShopItem.Radius: return m.raio; case ShopItem.Bag: return m.bolsa;
            case ShopItem.CleanSpeed: return m.velocidadeLimpeza; case ShopItem.MoveSpeed: return m.velocidadeJogador;
            case ShopItem.CoinMult: return m.bonusMoedas; case ShopItem.Detector: return m.detector;
            case ShopItem.Magnet: return m.ima; case ShopItem.Bot: return m.robo; default: return m.lojaRemota;
        }
    }

    private void SetLevel(ShopItem i, int v)
    {
        if (ShopInfo.IsTool(i)) { data.nivelFerramentas.Set(ShopInfo.ToTool(i), v); return; }
        var m = data.melhorias;
        switch (i)
        {
            case ShopItem.Radius: m.raio = v; break; case ShopItem.Bag: m.bolsa = v; break;
            case ShopItem.CleanSpeed: m.velocidadeLimpeza = v; break; case ShopItem.MoveSpeed: m.velocidadeJogador = v; break;
            case ShopItem.CoinMult: m.bonusMoedas = v; break; case ShopItem.Detector: m.detector = v; break;
            case ShopItem.Magnet: m.ima = v; break; case ShopItem.Bot: m.robo = v; break; default: m.lojaRemota = v; break;
        }
    }

    /// <summary>Preço do próximo nível: base × 1,6^nível (arredondado de 5 em 5).</summary>
    public int GetCost(ShopItem i) => Mathf.Max(5, Mathf.RoundToInt(BasePrice(i) * Mathf.Pow(1.6f, GetLevel(i)) / 5f) * 5);

    /// <summary>Valor do efeito no nível dado (usado nos efeitos e na pré-visualização "antes → depois" da loja).</summary>
    public float StatAt(ShopItem i, int l)
    {
        if (ShopInfo.IsTool(i)) return l <= 0 ? 0f : 1f + 0.5f * (l - 1); // bônus de moedas da ferramenta
        switch (i)
        {
            case ShopItem.Radius: return 0.6f + 0.9f * l;
            case ShopItem.Bag: return bagBase + 20f * l;
            case ShopItem.CleanSpeed: return 1f + 0.25f * l;
            case ShopItem.MoveSpeed: return 5f + 0.75f * l;
            case ShopItem.CoinMult: return 1f + 0.25f * l;
            case ShopItem.Detector: return l == 0 ? 0f : 3f + 3f * l;
            case ShopItem.Magnet: return l == 0 ? 0f : 0.4f + 0.5f * l;
            case ShopItem.Bot: return l == 0 ? 0f : 80f - 20f * l; // robô: segundos entre esvaziadas
            default: return l > 0 ? 1f : 0f;                     // loja remota: 0 = desligada, 1 = ligada
        }
    }

    /// <summary>O power-up "Remote Shop" foi comprado? (libera o botão e a tecla B)</summary>
    public bool HasRemoteShop => GetLevel(ShopItem.RemoteShop) > 0;
    public float CleanRadius => StatAt(ShopItem.Radius, GetLevel(ShopItem.Radius));
    public float BagCapacity => StatAt(ShopItem.Bag, GetLevel(ShopItem.Bag));
    public float CleanSpeedMult => StatAt(ShopItem.CleanSpeed, GetLevel(ShopItem.CleanSpeed));
    public float MoveSpeedBonus => StatAt(ShopItem.MoveSpeed, GetLevel(ShopItem.MoveSpeed)) - 5f;
    public float DetectorRange => StatAt(ShopItem.Detector, GetLevel(ShopItem.Detector));
    public float MagnetRadius => StatAt(ShopItem.Magnet, GetLevel(ShopItem.Magnet));
    public float BotInterval => StatAt(ShopItem.Bot, GetLevel(ShopItem.Bot));
    /// <summary>Bônus de moedas da ferramenta (nível 1 = ×1, nível 2 = ×1,5, nível 3 = ×2).</summary>
    public float ToolCoinBonus(ToolType t) => Mathf.Max(1f, StatAt((ShopItem)(int)t, GetLevel((ShopItem)(int)t)));
    /// <summary>Velocidade de limpeza da ferramenta no nível dado: ×1,0 no nível 1, +30% por nível (0 = não comprada).</summary>
    public float ToolSpeedAt(int level) => level <= 0 ? 0f : 1f + 0.3f * (level - 1);
    /// <summary>Velocidade de limpeza atual da ferramenta (afeta só a sujeira que ela remove).</summary>
    public float ToolSpeed(ToolType t) => Mathf.Max(1f, ToolSpeedAt(GetToolLevel(t)));
    /// <summary>Multiplicador permanente: power-up de moedas × +10% por sala concluída.</summary>
    public float CoinMultiplier => StatAt(ShopItem.CoinMult, GetLevel(ShopItem.CoinMult)) * (1f + 0.10f * CompletedRooms);

    /// <summary>Compra (nível 0→1) ou melhora o item. Salva imediatamente (transação).</summary>
    public bool TryBuy(ShopItem i)
    {
        int lvl = GetLevel(i), cost = GetCost(i);
        if (lvl >= MaxLevel(i) || data.moedas < cost) { SfxManager.P(Sfx.Denied); return false; }
        data.moedas -= cost;
        SetLevel(i, lvl + 1);
        if (ShopInfo.IsTool(i) && lvl == 0) data.ferramentaEquipada = (int)ShopInfo.ToTool(i);
        SfxManager.P(Sfx.Buy);
        if (ShopInfo.IsTool(i) && CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.04f, 0.2f); // "tranco" ao evoluir a ferramenta
        CheckAchievements();
        SaveNow();
        StateChanged?.Invoke();
        return true;
    }

    // ================= Moedas e ferramentas =================
    public int Coins => data.moedas;
    public ToolType EquippedTool => (ToolType)data.ferramentaEquipada;
    public bool IsToolUnlocked(ToolType t) => data.nivelFerramentas.Get(t) > 0;
    public int GetToolLevel(ToolType t) => data.nivelFerramentas.Get(t);

    public void SetEquipped(ToolType t)
    {
        if (!IsToolUnlocked(t) || data.ferramentaEquipada == (int)t) return;
        data.ferramentaEquipada = (int)t;
        SfxManager.P(Sfx.Pop, 0.6f, 1.3f);
        StateChanged?.Invoke();
    }

    // ================= Mochila e lixeira =================
    public float CarriedDirt => data.sujeiraCarregada;
    public float BagSpace => Mathf.Max(0f, BagCapacity - data.sujeiraCarregada);
    public bool BagFull => BagSpace <= 0.001f;
    public int PendingCoins => Mathf.FloorToInt(data.moedasPendentes);

    /// <summary>Coloca sujeira na mochila; moedas pendentes = bruto × bônus permanente × combo.</summary>
    public void AddToBag(float dirtUnits, float rawCoins)
    {
        data.sujeiraCarregada = Mathf.Min(BagCapacity, data.sujeiraCarregada + dirtUnits);
        data.moedasPendentes += rawCoins * CoinMultiplier * ComboMultiplier;
        data.totalLimpo += dirtUnits;
        CheckAchievements();
        StateChanged?.Invoke();
    }

    /// <summary>Esvazia a mochila: só agora as moedas pendentes viram saldo. Retorna as moedas recebidas.</summary>
    public int EmptyBag(bool byBot = false)
    {
        int c = PendingCoins;
        data.moedas += c;
        data.moedasPendentes -= c;
        data.sujeiraCarregada = 0f;
        data.sacosEsvaziados++;
        SfxManager.P(Sfx.Pop);
        SaveNow();
        BagEmptied?.Invoke(c, byBot);
        CheckAchievements();
        StateChanged?.Invoke();
        return c;
    }

    // ================= Combo =================
    public float ComboMultiplier => 1f + 0.5f * comboCharge;

    /// <summary>Limpar sem parar enche o combo (até ×1,5); parar por ~0,8 s faz ele cair.</summary>
    public void TickCombo(bool cleaning, float dt)
    {
        if (cleaning) { comboCharge = Mathf.Min(1f, comboCharge + dt * 0.12f); comboIdle = 0f; }
        else { comboIdle += dt; if (comboIdle > 0.8f) comboCharge = Mathf.Max(0f, comboCharge - dt * 0.4f); }
    }

    // ================= Alas, relíquias, progresso =================
    public bool IsWingUnlocked(string id) => data.alasDesbloqueadas.Contains(id);

    /// <summary>Desbloqueia a ala: a porta desliza, a câmera mostra a porta e salva (marco).</summary>
    public void UnlockWing(string id, Door source)
    {
        if (!data.alasDesbloqueadas.Contains(id)) data.alasDesbloqueadas.Add(id);
        foreach (var d in doors) if (d.WingId == id) d.SetOpen(true, true); // abre TODAS as portas que levam à ala
        if (source != null && CameraFollow.Instance != null) CameraFollow.Instance.Focus(source.transform.position, 2.2f, 0f, 1f, 0f);
        WingUnlocked?.Invoke(id);
        SaveNow();
        StateChanged?.Invoke();
    }

    /// <summary>Restaura a relíquia: cerimônia (câmera, câmera lenta, feixe de luz, partículas, som) e salva.</summary>
    public void RestoreRelic(Relic r)
    {
        r.SetRestored(true, true);
        MarkRelic(r.Id);
        r.PlayCeremony();
        SfxManager.P(Sfx.Plim);
        PlatformHooks.RaiseHappytime();
        if (CameraFollow.Instance != null)
        {
            CameraFollow.Instance.Focus(r.transform.position, 1.8f, 1.6f, 0.45f, 0.7f);
            CameraFollow.Instance.Shake(0.12f, 0.35f);
        }
        RelicRestored?.Invoke(r);
        CheckAchievements();
        SaveNow();
        StateChanged?.Invoke();
    }

    /// <summary>Primeiro vislumbre de uma relíquia escondida: som, tremor leve e aviso.</summary>
    public void NotifyDiscovered(Relic r)
    {
        SfxManager.P(Sfx.Discover);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.07f, 0.3f);
        RelicDiscovered?.Invoke(r);
    }

    public void MarkRelic(string id) { if (!data.reliquiasRestauradas.Contains(id)) data.reliquiasRestauradas.Add(id); }
    public bool IsRelicRestored(string id) => data.reliquiasRestauradas.Contains(id);
    public int RelicsRestored => data.reliquiasRestauradas.Count;
    public int TotalRelics => dirtGrid.TotalRelics;

    public int CompletedRooms
    {
        get { int n = 0; foreach (var r in dirtGrid.Rooms) if (r.IsComplete) n++; return n; }
    }

    private bool AllRoomsComplete() => CompletedRooms >= dirtGrid.Rooms.Count;

    private static readonly int[] MilestonePct = { 25, 50, 75, 100 };
    private static readonly int[] MilestoneBonus = { 20, 30, 40, 100 };

    /// <summary>Chamado quando pixels chegam a 0 numa sala: marcos 25/50/75/100% dão moedas de bônus.</summary>
    public void OnRoomProgress(Room room)
    {
        float pct = room.PercentClean;
        int tier = 1;
        for (int k = 0; k < dirtGrid.Rooms.Count; k++) if (dirtGrid.Rooms[k] == room) tier = k + 1;
        bool milestone = false;
        for (int k = 0; k < MilestonePct.Length; k++)
        {
            string key = room.Id + ":" + MilestonePct[k];
            if (pct < MilestonePct[k] - 0.01f || data.marcos.Contains(key)) continue;
            data.marcos.Add(key);
            int bonus = MilestoneBonus[k] * tier;
            data.moedas += bonus;
            SfxManager.P(Sfx.Milestone);
            MilestoneReached?.Invoke(room.Id, MilestonePct[k], bonus);
            milestone = true;
        }
        StateChanged?.Invoke();
        if (!room.IsComplete && !milestone) return;
        CheckAchievements();
        SaveNow();
        if (room.IsComplete && !completedShown && AllRoomsComplete()) { completedShown = true; GameCompleted?.Invoke(); }
    }

    // ================= Conquistas =================
    private static readonly (string id, Func<GameManager, bool> test)[] Achievements =
    {
        ("ach_first_bag", g => g.data.sacosEsvaziados >= 1),
        ("ach_clean_250", g => g.data.totalLimpo >= 250f),
        ("ach_clean_1000", g => g.data.totalLimpo >= 1000f),
        ("ach_bags_10", g => g.data.sacosEsvaziados >= 10),
        ("ach_all_tools", g => g.IsToolUnlocked(ToolType.Duster) && g.IsToolUnlocked(ToolType.Mop) && g.IsToolUnlocked(ToolType.Polisher) && g.IsToolUnlocked(ToolType.Steamer)),
        ("ach_first_relic", g => g.data.reliquiasRestauradas.Count >= 1),
        ("ach_all_relics", g => g.TotalRelics > 0 && g.data.reliquiasRestauradas.Count >= g.TotalRelics),
        ("ach_radius_max", g => g.GetLevel(ShopItem.Radius) >= MaxLevel(ShopItem.Radius)),
        ("ach_room_done", g => g.CompletedRooms >= 1),
    };
    public static int AchievementsTotal => Achievements.Length;
    /// <summary>Ids das conquistas (usados pela aba de conquistas do catálogo).</summary>
    public static string[] AchievementIds
    {
        get { var a = new string[Achievements.Length]; for (int i = 0; i < a.Length; i++) a[i] = Achievements[i].id; return a; }
    }
    public bool IsAchievementUnlocked(string id) => data.conquistas.Contains(id);
    public int AchievementsUnlocked => data.conquistas.Count;

    private void CheckAchievements()
    {
        foreach (var a in Achievements)
        {
            if (data.conquistas.Contains(a.id) || !a.test(this)) continue;
            data.conquistas.Add(a.id);
            SfxManager.P(Sfx.Achievement);
            AchievementUnlocked?.Invoke(a.id);
            PlatformHooks.RaiseHappytime();
        }
    }

    // ================= Save =================
    /// <summary>Debounce: cada limpeza reinicia a contagem; salva 2 s depois da última (nunca a cada célula).</summary>
    public void OnCleaned() { saveSystem.ScheduleSave(2f); }

    public void SaveNow()
    {
        if (!IsReady || !IsPlaying) return; // no menu nada é salvo (não cria save sem o jogador ter começado)
        data.mapaSujeira.Clear();
        foreach (var r in dirtGrid.Rooms) data.mapaSujeira.Add(new RoomDirtEntry { sala = r.Id, grid = r.SerializeGrid() });
        saveSystem.Save(data);
    }
}

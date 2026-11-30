using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

/// <summary>
/// HUD e painéis. Gamefeel de UI: contador de moedas que "conta", moedas voando da mochila até o contador, textos
/// flutuantes, avisos (toasts) para relíquias/marcos/conquistas/alas, mochila que muda de cor, balança e pulsa,
/// combo, dica de ferramenta errada e ponto de novidade no catálogo. Todos os textos vêm da StringTable.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD")]
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text toolText;
    [SerializeField] private TMP_Text roomText;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text bagText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private Image roomFill;
    [SerializeField] private Image bagFill;
    /// <summary>Grupo da mochila (texto + barra): treme e pulsa.</summary>
    [SerializeField] private RectTransform bagGroup;
    /// <summary>Bolinha de "novo" ao lado de [Tab] Catalog.</summary>
    [SerializeField] private GameObject catalogDot;
    [Header("Painéis")]
    [SerializeField] private GameObject titlePanel;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject catalogPanel;
    [SerializeField] private GameObject plaquePanel;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private TMP_Text plaqueTitleText;
    [SerializeField] private TMP_Text plaqueBodyText;
    [Header("Aviso (toast)")]
    [SerializeField] private RectTransform toastPanel;
    [SerializeField] private TMP_Text toastTitle;
    [SerializeField] private TMP_Text toastSub;
    [Header("Botões")]
    /// <summary>"Load Game": continua do save (desabilitado se não houver save).</summary>
    [SerializeField] private Button loadButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button shopCloseButton;
    [SerializeField] private Button catalogCloseButton;
    [SerializeField] private Button plaqueCloseButton;
    [SerializeField] private Button completionContinueButton;
    [Header("Menu, abas e loja remota")]
    [SerializeField] private Button remoteShopButton;
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;
    [SerializeField] private GameObject relicsPage;
    [SerializeField] private GameObject achievementsPage;
    [SerializeField] private Button achievementsTabButton;
    [SerializeField] private Button relicsTabButton;
    [SerializeField] private AchievementEntry[] achievementEntries;
    [Header("Listas")]
    [SerializeField] private ShopRow[] shopRows;
    [SerializeField] private CatalogEntry[] catalogEntries;
    [SerializeField] private TMP_Text catalogStatsText;
    [SerializeField] private DirtGridManager dirtGrid;
    [SerializeField] private Transform player;
    /// <summary>Jogadores sem save entram direto no jogo, sem menu (exigência do CrazyGames Full Launch). Desligado por padrão.</summary>
    [SerializeField] private bool skipMenuForNewPlayers = false;
    /// <summary>Sprite das moedas que voam até o contador (UI/Panels/coin).</summary>
    [SerializeField] private Sprite coinSprite;

    private Room currentRoom;
    private string lastPromptKey;
    private float displayedCoins, coinTickAcc, lastCarried, bagPunch;
    private bool coinsInit;
    private int lastHint = -2;
    private int lastComboKey = -1;
    private int newRelics;
    private readonly Queue<(string title, string sub)> toasts = new Queue<(string, string)>();
    private bool toastRunning;
    private Camera cam;

    private void Awake()
    {
        Instance = this;
        cam = Camera.main;
        titlePanel.SetActive(true);
        shopPanel.SetActive(false); catalogPanel.SetActive(false);
        plaquePanel.SetActive(false); completionPanel.SetActive(false);
        catalogDot.SetActive(false); comboText.gameObject.SetActive(false);
        confirmPanel.SetActive(false); remoteShopButton.gameObject.SetActive(false);
        promptText.text = ""; hintText.text = "";
        toastPanel.anchoredPosition = new Vector2(0f, 400f);
        loadButton.onClick.AddListener(() => { titlePanel.SetActive(false); GameManager.Instance.StartGame(); });
        newGameButton.onClick.AddListener(OnNewGameClicked);
        confirmYesButton.onClick.AddListener(() => GameManager.Instance.NewGameAndStart());
        confirmNoButton.onClick.AddListener(() => confirmPanel.SetActive(false));
        remoteShopButton.onClick.AddListener(ToggleShop);
        achievementsTabButton.onClick.AddListener(() => ShowCatalogPage(true));
        relicsTabButton.onClick.AddListener(() => ShowCatalogPage(false));
        shopCloseButton.onClick.AddListener(() => shopPanel.SetActive(false));
        catalogCloseButton.onClick.AddListener(() => catalogPanel.SetActive(false));
        plaqueCloseButton.onClick.AddListener(() => plaquePanel.SetActive(false));
        completionContinueButton.onClick.AddListener(() => completionPanel.SetActive(false));
    }

    private void Start()
    {
        var gm = GameManager.Instance;
        gm.StateChanged += RefreshAll;
        gm.GameCompleted += OnGameCompleted;
        gm.RelicRestored += OnRelicRestored;
        gm.RelicDiscovered += OnRelicDiscovered;
        gm.WingUnlocked += OnWingUnlocked;
        gm.MilestoneReached += OnMilestone;
        gm.AchievementUnlocked += OnAchievement;
        gm.BagEmptied += OnBagEmptied;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    private void OnDestroy()
    {
        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.StateChanged -= RefreshAll; gm.GameCompleted -= OnGameCompleted; gm.RelicRestored -= OnRelicRestored;
            gm.RelicDiscovered -= OnRelicDiscovered; gm.WingUnlocked -= OnWingUnlocked; gm.MilestoneReached -= OnMilestone;
            gm.AchievementUnlocked -= OnAchievement; gm.BagEmptied -= OnBagEmptied;
        }
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void OnLocaleChanged(UnityEngine.Localization.Locale _) { StartCoroutine(ReloadStrings()); }

    private IEnumerator ReloadStrings()
    {
        yield return L.Load(); // recarrega os textos do novo idioma antes de redesenhar
        lastPromptKey = null; lastHint = -2; lastComboKey = -1;
        RefreshAll();
    }
    private void OnGameCompleted() { completionPanel.SetActive(true); }

    // ---------- Eventos do jogo → avisos e efeitos ----------
    private void OnRelicRestored(Relic r) { ShowToast(L.Get("toast_relic"), L.Get(r.NameKey)); newRelics++; catalogDot.SetActive(true); }
    private void OnRelicDiscovered(Relic r) { FloatingTextWorld(r.transform.position + Vector3.up, L.Get("float_discover"), new Color(0.6f, 1f, 0.9f)); }
    private void OnWingUnlocked(string id) { ShowToast(L.Get("toast_wing"), L.Get("room_" + id)); }
    private void OnMilestone(string roomId, int pct, int bonus) { ShowToast(L.Get("toast_milestone", pct), L.Get("toast_milestone_sub", bonus)); }
    private void OnAchievement(string id) { ShowToast(L.Get("toast_achievement"), L.Get(id)); }

    private void OnBagEmptied(int coins, bool byBot)
    {
        if (coins > 0) StartCoroutine(CoinFly(coins));
        if (byBot) FloatingTextScreen(bagGroup.position, L.Get("float_bot", coins), new Color(0.5f, 0.9f, 1f));
    }

    // ---------- Loop ----------
    private void Update()
    {
        var gm = GameManager.Instance;
        loadButton.interactable = gm.IsReady && gm.HasSave;
        newGameButton.interactable = gm.IsReady;
        if (!gm.IsReady) return;
        if (gm.IsPlaying && titlePanel.activeSelf) titlePanel.SetActive(false); // início automático após "New Game"
        if (skipMenuForNewPlayers && !gm.IsPlaying && !gm.HasSave) { titlePanel.SetActive(false); gm.StartGame(); }
        remoteShopButton.gameObject.SetActive(gm.IsPlaying && gm.HasRemoteShop);
        float dt = Time.unscaledDeltaTime;

        var r = dirtGrid.GetRoomAt(player.position);
        if (r != null && r != currentRoom) { currentRoom = r; RefreshHud(); }
        if (currentRoom != null) { roomFill.fillAmount = Mathf.Lerp(roomFill.fillAmount, currentRoom.PercentClean / 100f, 1f - Mathf.Exp(-10f * dt)); }

        AnimateCoins(gm, dt);
        AnimateBag(gm, dt);
        AnimateComboAndHint(gm);

        gm.UiOpen = shopPanel.activeSelf || catalogPanel.activeSelf || plaquePanel.activeSelf || completionPanel.activeSelf;

        var kb = Keyboard.current;
        if (kb == null || !gm.IsPlaying) return;
        if (kb.tabKey.wasPressedThisFrame)
        {
            bool open = !catalogPanel.activeSelf;
            if (open && gm.UiOpen) return;
            catalogPanel.SetActive(open);
            if (open) { newRelics = 0; catalogDot.SetActive(false); SfxManager.P(Sfx.Pop, 0.5f, 1.2f); ShowCatalogPage(false); }
            RefreshAll();
        }
        if (kb.bKey.wasPressedThisFrame) ToggleShop(); // loja remota (se o power-up foi comprado)
        if (kb.escapeKey.wasPressedThisFrame)
        {
            shopPanel.SetActive(false); catalogPanel.SetActive(false);
            plaquePanel.SetActive(false); completionPanel.SetActive(false);
        }
    }

    /// <summary>Contador de moedas que "conta" até o valor real, com tique crescente enquanto sobe.</summary>
    private void AnimateCoins(GameManager gm, float dt)
    {
        float target = gm.Coins;
        if (!coinsInit) { displayedCoins = target; coinsInit = true; coinsText.text = L.Get("hud_coins", gm.Coins); }
        if (Mathf.Approximately(displayedCoins, target)) return;
        float before = displayedCoins;
        displayedCoins = Mathf.MoveTowards(displayedCoins, target, Mathf.Max(30f, Mathf.Abs(target - displayedCoins) * 3f) * dt);
        coinsText.text = L.Get("hud_coins", Mathf.RoundToInt(displayedCoins));
        if (displayedCoins > before)
        {
            coinTickAcc += dt;
            if (coinTickAcc > 0.06f) { coinTickAcc = 0f; SfxManager.P(Sfx.Coin, 0.35f, 0.9f + 0.8f * Mathf.Clamp01(displayedCoins / Mathf.Max(1f, target))); }
        }
    }

    /// <summary>Mochila: barra verde→amarela→vermelha, pulinho ao coletar e tremida quando quase cheia.</summary>
    private void AnimateBag(GameManager gm, float dt)
    {
        float ratio = Mathf.Clamp01(gm.CarriedDirt / Mathf.Max(0.01f, gm.BagCapacity));
        bagFill.fillAmount = Mathf.Lerp(bagFill.fillAmount, ratio, 1f - Mathf.Exp(-12f * dt));
        var green = new Color(0.4f, 0.85f, 0.5f); var yellow = new Color(0.95f, 0.85f, 0.3f); var red = new Color(0.95f, 0.35f, 0.3f);
        bagFill.color = ratio < 0.7f ? Color.Lerp(green, yellow, ratio / 0.7f) : Color.Lerp(yellow, red, (ratio - 0.7f) / 0.3f);
        if (gm.CarriedDirt > lastCarried + 0.05f) bagPunch = 1f;
        lastCarried = gm.CarriedDirt;
        bagPunch = Mathf.MoveTowards(bagPunch, 0f, dt * 4f);
        bagGroup.localScale = Vector3.one * (1f + 0.08f * bagPunch);
        bagGroup.anchoredPosition = ratio >= 0.85f ? new Vector2(Mathf.Sin(Time.unscaledTime * 45f) * 3f, 0f) : Vector2.zero;
    }

    private void AnimateComboAndHint(GameManager gm)
    {
        float cm = gm.ComboMultiplier;
        bool show = cm > 1.01f;
        if (comboText.gameObject.activeSelf != show) comboText.gameObject.SetActive(show);
        int key = Mathf.RoundToInt(cm * 100f);
        if (show && key != lastComboKey)
        {
            lastComboKey = key;
            comboText.text = L.Get("hud_combo", cm);
            comboText.color = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.2f), (cm - 1f) / 0.5f);
        }
        if (gm.HintTool != lastHint)
        {
            lastHint = gm.HintTool;
            hintText.text = lastHint >= 0 ? L.Get("hint_wrong_tool", L.Get(ToolInfo.NameKey((ToolType)lastHint)), lastHint + 1) : "";
        }
    }

    public void SetPrompt(string actionKey)
    {
        if (actionKey == lastPromptKey) return;
        lastPromptKey = actionKey;
        promptText.text = actionKey == null ? "" : L.Get("prompt_interact", L.Get(actionKey));
    }

    /// <summary>"New Game": se já existe save, pede confirmação antes de apagar.</summary>
    private void OnNewGameClicked()
    {
        var gm = GameManager.Instance;
        if (gm.HasSave) confirmPanel.SetActive(true);
        else { titlePanel.SetActive(false); gm.StartGame(); } // sem save: o estado atual já é um jogo novo
    }

    /// <summary>Abre/fecha a loja de qualquer lugar (botão do HUD ou tecla B), só com o power-up.</summary>
    private void ToggleShop()
    {
        var gm = GameManager.Instance;
        if (!gm.IsPlaying || !gm.HasRemoteShop || gm.CinematicActive) return;
        if (shopPanel.activeSelf) { shopPanel.SetActive(false); return; }
        if (gm.UiOpen) return;
        OpenShop();
    }

    /// <summary>Alterna as abas do catálogo: relíquias ou conquistas.</summary>
    private void ShowCatalogPage(bool achievements)
    {
        relicsPage.SetActive(!achievements);
        achievementsPage.SetActive(achievements);
        RefreshAll();
    }

    public void OpenShop() { shopPanel.SetActive(true); SfxManager.P(Sfx.Pop, 0.5f, 1.2f); RefreshAll(); }

    public void ShowPlaque(Relic r)
    {
        plaqueTitleText.text = L.Get(r.NameKey);
        plaqueBodyText.text = L.Get(r.DescKey);
        plaquePanel.SetActive(true);
    }

    private void RefreshAll()
    {
        var gm = GameManager.Instance;
        if (!gm.IsReady) return;
        RefreshHud();
        if (shopPanel.activeSelf) foreach (var row in shopRows) row.Refresh();
        if (catalogPanel.activeSelf)
        {
            foreach (var e in catalogEntries) e.Refresh();
            foreach (var a in achievementEntries) a.Refresh();
            catalogStatsText.text = L.Get("catalog_stats", gm.RelicsRestored, gm.TotalRelics, gm.CompletedRooms,
                dirtGrid.Rooms.Count, gm.AchievementsUnlocked, GameManager.AchievementsTotal, gm.CoinMultiplier);
        }
    }

    private void RefreshHud()
    {
        var gm = GameManager.Instance;
        var t = gm.EquippedTool;
        toolText.text = L.Get("hud_tool", L.Get(ToolInfo.NameKey(t)), gm.GetToolLevel(t), gm.GetLevel(ShopItem.Radius), gm.ToolCoinBonus(t), gm.ToolSpeed(t));
        bagText.text = L.Get("hud_bag", gm.CarriedDirt, gm.BagCapacity, gm.PendingCoins)
                       + (gm.BagFull ? "\n" + L.Get("hud_bag_full") : "");
        bagText.color = gm.BagFull ? new Color(1f, 0.45f, 0.4f) : Color.white;
        if (currentRoom != null)
            roomText.text = L.Get("hud_room", L.Get("room_" + currentRoom.Id), Mathf.FloorToInt(currentRoom.PercentClean));
    }

    // ---------- Efeitos de UI ----------
    /// <summary>Fila de avisos: desliza do topo, fica ~2,2 s e sobe de volta.</summary>
    public void ShowToast(string title, string sub)
    {
        toasts.Enqueue((title, sub));
        if (!toastRunning) StartCoroutine(ToastRoutine());
    }

    private IEnumerator ToastRoutine()
    {
        toastRunning = true;
        while (toasts.Count > 0)
        {
            var (title, sub) = toasts.Dequeue();
            toastTitle.text = title; toastSub.text = sub;
            yield return SlideToast(400f, 0f, 0.35f);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return SlideToast(0f, 400f, 0.3f);
        }
        toastRunning = false;
    }

    private IEnumerator SlideToast(float from, float to, float dur)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / dur)
        {
            float e = 1f - (1f - t) * (1f - t);
            toastPanel.anchoredPosition = new Vector2(0f, Mathf.Lerp(from, to, e));
            yield return null;
        }
        toastPanel.anchoredPosition = new Vector2(0f, to);
    }

    /// <summary>Texto que sobe e some a partir de uma posição do mundo.</summary>
    public void FloatingTextWorld(Vector3 world, string text, Color color)
    {
        if (cam == null) cam = Camera.main;
        FloatingTextScreen(cam.WorldToScreenPoint(world), text, color);
    }

    public void FloatingTextScreen(Vector3 screenPos, string text, Color color) { StartCoroutine(FloatRoutine(screenPos, text, color)); }

    private IEnumerator FloatRoutine(Vector3 pos, string text, Color color)
    {
        var go = new GameObject("FloatingText", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = coinsText.font; tmp.fontSize = 42; tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color; tmp.text = text; tmp.raycastTarget = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(600f, 80f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.1f)
        {
            go.transform.position = pos + Vector3.up * 90f * t;
            color.a = 1f - t * t; tmp.color = color;
            go.transform.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(Mathf.Min(1f, t * 4f) * Mathf.PI));
            yield return null;
        }
        Destroy(go);
    }

    /// <summary>Posição do jogador na tela (em pixels): é de onde as moedas saem.</summary>
    private Vector3 PlayerScreenPos()
    {
        if (cam == null) cam = Camera.main;
        Vector3 p = cam.WorldToScreenPoint(player.position);
        p.z = 0f;
        return p;
    }

    /// <summary>Moedas saem da posição do jogador e voam em arco até o contador de moedas; cada chegada faz "tique" e pulsa o contador.</summary>
    private IEnumerator CoinFly(int coins)
    {
        int n = Mathf.Clamp(coins / 4, 5, 16);
        Vector3 to = coinsText.rectTransform.position;
        for (int i = 0; i < n; i++)
        {
            StartCoroutine(FlyOneCoin(to, i));
            yield return new WaitForSecondsRealtime(0.04f);
        }
    }

    private IEnumerator FlyOneCoin(Vector3 to, int index)
    {
        Vector3 from = PlayerScreenPos(); // cada moeda nasce onde o jogador está naquele instante
        var go = new GameObject("Coin", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        if (coinSprite != null) { img.sprite = coinSprite; img.color = Color.white; }
        else { img.sprite = PlaceholderSprites.Circle; img.color = new Color(1f, 0.85f, 0.25f); }
        img.raycastTarget = false;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 30f);
        Vector3 ctrl = (from + to) / 2f + Vector3.up * 140f + new Vector3(Random.Range(-80f, 80f), 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
        {
            float e = t * t;
            go.transform.position = (1f - e) * (1f - e) * from + 2f * (1f - e) * e * ctrl + e * e * to;
            go.transform.localScale = Vector3.one * (1f - 0.4f * t);
            yield return null;
        }
        Destroy(go);
        SfxManager.P(Sfx.Coin, 0.4f, 0.9f + index * 0.04f);
        UIPunch.Play(coinsText.transform, 0.18f);
    }
}

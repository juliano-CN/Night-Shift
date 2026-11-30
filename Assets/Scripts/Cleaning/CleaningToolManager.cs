using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Limpeza SÓ enquanto o botão esquerdo do mouse está pressionado, com área separada do jogador (círculo a distância fixa, na direção do mouse), troca de
/// ferramenta (Shift/scroll/1-4), combo, ímã, feedback do anel (pulsa ao limpar, avisa tipo errado), som em loop
/// e ferramenta visível na mão.
/// </summary>
public class CleaningToolManager : MonoBehaviour
{
    [SerializeField] private DirtGridManager dirtGrid;
    [SerializeField] private float tickInterval = 0.05f;
    [SerializeField] private SpriteRenderer radiusRing;
    /// <summary>Distância fixa entre o jogador e o centro do círculo de limpeza.</summary>
    [SerializeField] private float brushDistance = 1.8f;
    [SerializeField] private ToolVisual toolVisual;

    private Camera cam;
    private PlayerController player;
    private float accum;
    private float cleaningTimer;   // > 0 enquanto limpou recentemente (suaviza o feedback entre ticks)
    private float ringGlow = 0.55f;
    private float lastUsed;
    private Vector2 lastDir = Vector2.down;

    private void Awake() { cam = Camera.main; player = GetComponent<PlayerController>(); }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsReady) return;

        Vector2 center = ComputeBrushCenter();
        var tool = gm.EquippedTool;
        if (cleaningTimer > 0f) cleaningTimer -= Time.deltaTime;
        bool cleaning = cleaningTimer > 0f;
        // Só limpa com o botão esquerdo pressionado (e não quando o clique é numa UI, como o botão da loja).
        bool holding = !gm.InputBlocked && Mouse.current != null && Mouse.current.leftButton.isPressed
                       && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());

        UpdateRing(gm, center, cleaning, holding);
        if (toolVisual != null && gm.IsPlaying) toolVisual.Apply(transform.position, lastDir, tool, gm.GetToolLevel(tool), cleaning);

        if (gm.InputBlocked)
        {
            accum = 0f; cleaningTimer = 0f; gm.HintTool = -1;
            gm.TickCombo(false, Time.deltaTime);
            SfxManager.Instance?.SetLoop(tool, 0f);
            return;
        }

        HandleSwitching(gm);

        accum += Time.deltaTime;
        if (accum < tickInterval) return;
        float dt = accum; accum = 0f;

        float used = 0f;
        if (holding && gm.IsToolUnlocked(tool))
        {
            used = dirtGrid.CleanAt(center, tool, gm.CleanRadius, dt, 1f, true);
            // Ímã: círculo menor em volta do jogador, mais lento, para sujeira que passa por perto.
            float magnet = gm.MagnetRadius;
            if (magnet > 0f) used += dirtGrid.CleanAt(transform.position, tool, magnet, dt, 0.6f, false);
        }
        if (used > 0f) { cleaningTimer = 0.15f; gm.OnCleaned(); }
        gm.TickCombo(used > 0f, dt);
        lastUsed = Mathf.Lerp(lastUsed, used, 0.4f);

        // Som: o volume do loop acompanha a quantidade de sujeira saindo.
        int tl = gm.GetToolLevel(tool);
        SfxManager.Instance?.SetLoop(tool, used > 0f ? Mathf.Clamp01((0.3f + lastUsed / 15f) * (0.7f + 0.15f * (tl - 1))) : 0f, 1f + 0.08f * (tl - 1));
        // Dica: só há sujeira de outro tipo sob o círculo.
        gm.HintTool = (holding && used <= 0f && !gm.BagFull && dirtGrid.LastHadOther && !dirtGrid.LastHadTarget) ? (int)dirtGrid.LastNeededTool : -1;
    }

    private Vector2 ComputeBrushCenter()
    {
        Vector2 p = transform.position;
        Vector2 dir = lastDir;
        if (Mouse.current != null && cam != null)
        {
            Vector3 sp = Mouse.current.position.ReadValue();
            sp.z = -cam.transform.position.z;
            Vector2 toMouse = (Vector2)cam.ScreenToWorldPoint(sp) - p;
            if (toMouse.sqrMagnitude > 0.0004f) dir = toMouse.normalized;
        }
        else if (player != null && player.Facing.sqrMagnitude > 0.01f) dir = player.Facing;
        lastDir = dir;
        return p + dir * brushDistance;
    }

    /// <summary>
    /// Anel: pulsa e brilha ao limpar; fica discreto parado; pisca na cor da ferramenta necessária se o tipo estiver errado;
    /// vermelho com a mochila cheia.
    /// </summary>
    private void UpdateRing(GameManager gm, Vector2 center, bool cleaning, bool holding)
    {
        if (radiusRing == null) return;
        radiusRing.gameObject.SetActive(gm.IsPlaying);
        radiusRing.transform.position = new Vector3(center.x, center.y, 0f);
        int tl = gm.GetToolLevel(gm.EquippedTool); // mais nível = pulso maior e anel mais brilhante
        float pulse = cleaning ? 1f + (0.05f + 0.03f * (tl - 1)) * Mathf.Sin(Time.time * 22f) : 1f;
        float d = gm.CleanRadius * 2f * pulse;
        radiusRing.transform.localScale = new Vector3(d, d, 1f);

        var t = gm.EquippedTool;
        Color baseColor = ToolColor(t);
        float targetGlow = cleaning ? 1f : holding ? 0.8f : 0.5f;
        if (gm.HintTool >= 0)
        {
            baseColor = Color.Lerp(baseColor, ToolColor((ToolType)gm.HintTool), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
            targetGlow = 0.9f;
        }
        if (cleaning) baseColor = Color.Lerp(baseColor, Color.white, 0.18f * (tl - 1));
        if (gm.BagFull) baseColor = new Color(1f, 0.35f, 0.3f);
        ringGlow = Mathf.Lerp(ringGlow, targetGlow, 1f - Mathf.Exp(-12f * Time.deltaTime));
        baseColor.a = ringGlow;
        radiusRing.color = baseColor;
    }

    private static Color ToolColor(ToolType t) =>
        t == ToolType.Duster ? new Color(0.9f, 0.9f, 0.95f) : t == ToolType.Mop ? new Color(0.85f, 0.6f, 0.35f)
        : t == ToolType.Polisher ? new Color(1f, 0.8f, 0.3f) : new Color(0.5f, 0.85f, 1f);

    private void HandleSwitching(GameManager gm)
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb != null)
        {
            if (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame) Cycle(gm, 1);
            if (kb.digit1Key.wasPressedThisFrame) gm.SetEquipped(ToolType.Duster);
            if (kb.digit2Key.wasPressedThisFrame) gm.SetEquipped(ToolType.Mop);
            if (kb.digit3Key.wasPressedThisFrame) gm.SetEquipped(ToolType.Polisher);
            if (kb.digit4Key.wasPressedThisFrame) gm.SetEquipped(ToolType.Steamer);
        }
        if (mouse != null)
        {
            float s = mouse.scroll.ReadValue().y;
            if (s > 0.1f) Cycle(gm, -1); else if (s < -0.1f) Cycle(gm, 1);
        }
    }

    private void Cycle(GameManager gm, int dir)
    {
        int n = ToolInfo.All.Length, i = (int)gm.EquippedTool;
        for (int k = 0; k < n; k++)
        {
            i = (i + dir + n) % n;
            if (gm.IsToolUnlocked(ToolInfo.All[i])) { gm.SetEquipped(ToolInfo.All[i]); return; }
        }
    }
}

using UnityEngine;

/// <summary>Onde o texto está desenhado: sobre o jogo (HUD), sobre um painel, sobre uma linha/cartão ou dentro de um botão.</summary>
public enum UiSurface { Hud, Panel, Row, Button }

/// <summary>Papel do texto: normal, título, discreto (secundário) ou destaque.</summary>
public enum UiEmphasis { Normal, Title, Subtle, Accent }

/// <summary>Quatro cores de texto de uma superfície.</summary>
[System.Serializable]
public class SurfaceColors
{
    public Color normal = new Color(0.95f, 0.95f, 0.98f);
    public Color title = new Color(1f, 0.87f, 0.4f);
    public Color subtle = new Color(0.7f, 0.8f, 0.9f);
    public Color accent = new Color(1f, 0.7f, 0.3f);

    public Color Get(UiEmphasis e) => e == UiEmphasis.Title ? title : e == UiEmphasis.Subtle ? subtle : e == UiEmphasis.Accent ? accent : normal;

    /// <summary>Texto claro (para fundos escuros).</summary>
    public static SurfaceColors Light() => new SurfaceColors();

    /// <summary>Texto escuro marrom (para fundos claros, como o painel laranja).</summary>
    public static SurfaceColors Dark() => new SurfaceColors
    {
        normal = new Color(0.20f, 0.09f, 0.02f), title = new Color(0.14f, 0.05f, 0f),
        subtle = new Color(0.42f, 0.26f, 0.12f), accent = new Color(0.65f, 0.18f, 0.04f)
    };
}

/// <summary>
/// Cores de texto da UI por superfície (painel, linha, botão). Fica no Canvas. Cada texto de painel tem um ThemedText que
/// lê daqui. O menu Night Shift > Auto-Fit UI Text Colors escolhe texto claro/escuro conforme o brilho dos sprites
/// que estão na UI; você também pode editar as cores à mão neste componente (e então não rode o auto-ajuste de novo).
/// </summary>
public class UiTheme : MonoBehaviour
{
    public static UiTheme Instance { get; private set; }

    [SerializeField] private SurfaceColors panel = SurfaceColors.Light();
    [SerializeField] private SurfaceColors row = SurfaceColors.Light();
    [SerializeField] private SurfaceColors button = SurfaceColors.Light();
    /// <summary>Cores de raridade no catálogo: Comum, Rara, Épica, Lendária.</summary>
    [SerializeField] private Color[] rarity =
    {
        new Color(0.75f, 0.75f, 0.78f), new Color(0.4f, 0.65f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.8f, 0.25f)
    };

    private static readonly SurfaceColors FallbackColors = SurfaceColors.Light();
    private static readonly Color[] FallbackRarity =
    {
        new Color(0.75f, 0.75f, 0.78f), new Color(0.4f, 0.65f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.8f, 0.25f)
    };

    private void Awake() { Instance = this; }

    private static UiTheme Find()
    {
        if (Instance == null) Instance = FindFirstObjectByType<UiTheme>();
        return Instance;
    }

    /// <summary>Cor do texto para a superfície e o papel (sem tema na cena, usa texto claro).</summary>
    public static Color Text(UiSurface s, UiEmphasis e)
    {
        var t = Find();
        if (t == null) return FallbackColors.Get(e);
        switch (s)
        {
            case UiSurface.Panel: return t.panel.Get(e);
            case UiSurface.Row: return t.row.Get(e);
            case UiSurface.Button: return t.button.Get(e);
            default: return FallbackColors.Get(e);
        }
    }

    /// <summary>Cor da raridade (0 Comum ... 3 Lendária).</summary>
    public static Color Rarity(int index)
    {
        var t = Find();
        var arr = t != null && t.rarity != null && t.rarity.Length >= 4 ? t.rarity : FallbackRarity;
        return arr[Mathf.Clamp(index, 0, arr.Length - 1)];
    }
}

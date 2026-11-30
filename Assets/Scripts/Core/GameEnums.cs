/// <summary>Tipos de sujeira (0 = limpo). Cada tipo exige uma ferramenta.</summary>
public enum DirtType { None = 0, Dust = 1, Mud = 2, Rust = 3, Grease = 4 }

/// <summary>Ferramentas do zelador. O valor + 1 é o DirtType que ela remove.</summary>
public enum ToolType { Duster = 0, Mop = 1, Polisher = 2, Steamer = 3 }

/// <summary>Itens da loja: as 4 ferramentas (compra/melhoria) + os power-ups.</summary>
public enum ShopItem
{
    ToolDuster, ToolMop, ToolPolisher, ToolSteamer,
    Radius, Bag, CleanSpeed, MoveSpeed, CoinMult, Detector, Magnet, Bot,
    /// <summary>Desbloqueia o botão/tecla B para abrir a loja de qualquer lugar.</summary>
    RemoteShop
}

/// <summary>Utilidades estáticas sobre ferramentas (ids, chaves de localização, tipo de sujeira).</summary>
public static class ToolInfo
{
    /// <summary>Todas as ferramentas, na ordem dos atalhos 1, 2, 3, 4.</summary>
    public static readonly ToolType[] All = { ToolType.Duster, ToolType.Mop, ToolType.Polisher, ToolType.Steamer };

    /// <summary>Tipo de sujeira que a ferramenta remove.</summary>
    public static DirtType Cleans(ToolType t) => (DirtType)((int)t + 1);

    /// <summary>Id usado nas chaves de localização.</summary>
    public static string Id(ToolType t) =>
        t == ToolType.Duster ? "espanador" : t == ToolType.Mop ? "esfregao" : t == ToolType.Polisher ? "polidor" : "vapor";

    /// <summary>Chave da StringTable com o nome da ferramenta.</summary>
    public static string NameKey(ToolType t) => "tool_" + Id(t);

    /// <summary>Moedas por unidade² limpa (poeira 1, lama 2, oxidação 3, graxa 4).</summary>
    public static int Reward(DirtType d) => (int)d;
}

/// <summary>Chaves de texto dos itens da loja.</summary>
public static class ShopInfo
{
    public static bool IsTool(ShopItem i) => i <= ShopItem.ToolSteamer;
    public static ToolType ToTool(ShopItem i) => (ToolType)(int)i;

    private static string Suffix(ShopItem i)
    {
        switch (i)
        {
            case ShopItem.Radius: return "radius";
            case ShopItem.Bag: return "bag";
            case ShopItem.CleanSpeed: return "cleanspeed";
            case ShopItem.MoveSpeed: return "movespeed";
            case ShopItem.CoinMult: return "coinmult";
            case ShopItem.Detector: return "detector";
            case ShopItem.Magnet: return "magnet";
            case ShopItem.Bot: return "bot";
            default: return "remoteshop";
        }
    }

    public static string NameKey(ShopItem i) => IsTool(i) ? ToolInfo.NameKey(ToTool(i)) : "item_" + Suffix(i);
    public static string PreviewKey(ShopItem i) => IsTool(i) ? "preview_tool" : "preview_" + Suffix(i);
}

using System;
using System.Collections.Generic;

/// <summary>Níveis das ferramentas (0 = ainda não comprada; >= 1 = nível, que aumenta o bônus de moedas).</summary>
[Serializable]
public class ToolLevels
{
    public int espanador = 1;
    public int esfregao = 0;
    public int polidor = 0;
    public int vapor = 0;

    public int Get(ToolType t) => t == ToolType.Duster ? espanador : t == ToolType.Mop ? esfregao : t == ToolType.Polisher ? polidor : vapor;

    public void Set(ToolType t, int v)
    {
        if (t == ToolType.Duster) espanador = v; else if (t == ToolType.Mop) esfregao = v;
        else if (t == ToolType.Polisher) polidor = v; else vapor = v;
    }
}

/// <summary>Níveis dos power-ups da loja.</summary>
[Serializable]
public class UpgradeLevels
{
    public int raio, bolsa, velocidadeLimpeza, velocidadeJogador, bonusMoedas, detector, ima, robo, lojaRemota;
}

/// <summary>Par sala → string do grid (JsonUtility não serializa Dictionary, então usamos lista).</summary>
[Serializable]
public class RoomDirtEntry { public string sala; public string grid; }

/// <summary>Schema do JSON de save.</summary>
[Serializable]
public class SaveData
{
    public int moedas = 0;
    public int ferramentaEquipada = 0;
    public ToolLevels nivelFerramentas = new ToolLevels();
    public UpgradeLevels melhorias = new UpgradeLevels();
    public List<string> alasDesbloqueadas = new List<string> { "hall_principal" };
    public List<string> reliquiasRestauradas = new List<string>();
    public List<RoomDirtEntry> mapaSujeira = new List<RoomDirtEntry>();
    /// <summary>Sujeira na mochila (unidades²) e moedas pendentes (só entram no saldo na lixeira).</summary>
    public float sujeiraCarregada = 0f;
    public float moedasPendentes = 0f;
    /// <summary>Marcos de progresso já recebidos ("sala:25") e conquistas desbloqueadas.</summary>
    public List<string> marcos = new List<string>();
    public List<string> conquistas = new List<string>();
    /// <summary>Estatísticas para conquistas.</summary>
    public float totalLimpo = 0f;
    public int sacosEsvaziados = 0;
}

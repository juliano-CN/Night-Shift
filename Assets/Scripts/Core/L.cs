using System.Collections;
using System.Collections.Generic;
using UnityEngine.Localization.Settings;

/// <summary>
/// Acesso aos textos da StringTable "UI" SEM chamadas síncronas: o Localization usa WaitForCompletion nas versões síncronas
/// e isso NÃO funciona no WebGL. A tabela é carregada uma vez (L.Load, assíncrono) para um dicionário em memória e
/// L.Get lê dele. Os textos usam string.Format ({0}, {1:0.0}...) como antes.
/// </summary>
public static class L
{
    /// <summary>Nome da StringTable usada por todo o jogo.</summary>
    public const string Table = "UI";

    private static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

    /// <summary>Carrega (ou recarrega, ao trocar de idioma) todos os textos da tabela. Use com yield return.</summary>
    public static IEnumerator Load()
    {
        var op = LocalizationSettings.StringDatabase.GetTableAsync(Table);
        yield return op;
        cache.Clear();
        var table = op.Result;
        if (table == null) yield break;
        foreach (var entry in table.Values) cache[entry.Key] = entry.Value;
    }

    /// <summary>Texto localizado; com args aplica string.Format. Se a chave não existir, devolve a própria chave.</summary>
    public static string Get(string key, params object[] args)
    {
        if (!cache.TryGetValue(key, out var s)) s = key;
        if (args.Length == 0) return s;
        try { return string.Format(s, args); } catch (System.FormatException) { return s; }
    }
}

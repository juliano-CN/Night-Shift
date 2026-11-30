using TMPro;
using UnityEngine;
using UnityEngine.Localization;

/// <summary>Liga um TextMeshPro a uma LocalizedString (atualiza sozinho ao trocar de idioma).</summary>
public class LocalizedLabel : MonoBehaviour
{
    /// <summary>Texto TMP que recebe a tradução.</summary>
    [SerializeField] private TMP_Text target;
    /// <summary>Referência da string na tabela "UI".</summary>
    [SerializeField] private LocalizedString label = new LocalizedString();

    private void OnEnable() { label.StringChanged += Apply; }
    private void OnDisable() { label.StringChanged -= Apply; }

    /// <summary>Aplica o texto traduzido no componente TMP.</summary>
    private void Apply(string value) { if (target != null) target.text = value; }

    /// <summary>Configura alvo e chave (usado pelo builder de cena no Editor).</summary>
    public void Setup(TMP_Text t, string key) { target = t; label = new LocalizedString(L.Table, key); }
}

using TMPro;
using UnityEngine;

/// <summary>Faz o texto TMP usar a cor do UiTheme para a sua superfície e papel (ex.: título de painel, texto de botão).</summary>
[RequireComponent(typeof(TMP_Text))]
public class ThemedText : MonoBehaviour
{
    [SerializeField] private UiSurface surface = UiSurface.Panel;
    [SerializeField] private UiEmphasis emphasis = UiEmphasis.Normal;

    /// <summary>Define superfície e papel (usado pelas ferramentas do Editor).</summary>
    public void Configure(UiSurface s, UiEmphasis e) { surface = s; emphasis = e; }

    /// <summary>Aplica a cor do tema ao texto.</summary>
    public void Apply() { GetComponent<TMP_Text>().color = UiTheme.Text(surface, emphasis); }

    private void Start() { Apply(); } // depois de todos os Awake: o UiTheme já existe
}

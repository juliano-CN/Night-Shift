using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Entrada do Catálogo: "???" até a relíquia ser restaurada; depois mostra nome, raridade e curiosidades.</summary>
public class CatalogEntry : MonoBehaviour
{
    [SerializeField] private string relicId;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private TMP_Text rarityText;
    /// <summary>0 Comum, 1 Rara, 2 Épica, 3 Lendária (define a cor do texto de raridade).</summary>
    [SerializeField] private int rarityIndex;
    [SerializeField] private Image icon;
    /// <summary>Ícone da relíquia restaurada (pasta UI/Relics) e ícone "bloqueado".</summary>
    [SerializeField] private Sprite relicSprite;
    [SerializeField] private Sprite lockedSprite;

    public void Refresh()
    {
        bool done = GameManager.Instance.IsRelicRestored(relicId);
        nameText.text = done ? L.Get($"relic_{relicId}_name") : L.Get("catalog_locked");
        descText.text = done ? L.Get($"relic_{relicId}_desc") : L.Get("catalog_locked_desc");
        rarityText.text = done ? L.Get($"relic_{relicId}_rarity") : "";
        rarityText.color = UiTheme.Rarity(rarityIndex); // cor legível sobre o fundo atual (vem do UiTheme)
        if (relicSprite != null && lockedSprite != null)
        {
            icon.sprite = done ? relicSprite : lockedSprite; // arte própria: sem tingir
            icon.color = Color.white;
        }
        else icon.color = done ? UiTheme.Rarity(rarityIndex) : new Color(0.25f, 0.25f, 0.3f);
    }
}

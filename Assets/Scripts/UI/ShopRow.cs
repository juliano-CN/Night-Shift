using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Linha da loja (ferramenta ou power-up): nível, pré-visualização "antes → depois", preço e botão.</summary>
public class ShopRow : MonoBehaviour
{
    [SerializeField] private ShopItem item;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text previewText;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonLabel;

    private void Awake() { button.onClick.AddListener(OnClick); }

    private void OnClick()
    {
        if (GameManager.Instance.TryBuy(item)) UIPunch.Play(button.transform, 0.3f);
        else UIPunch.Play(button.transform, -0.1f); // "afunda" quando falta moeda
    }

    /// <summary>Atualiza nível, prévia e se o botão está habilitado.</summary>
    public void Refresh()
    {
        var gm = GameManager.Instance;
        int lvl = gm.GetLevel(item), max = GameManager.MaxLevel(item);
        levelText.text = L.Get("shop_level", lvl);
        float cur = gm.StatAt(item, lvl);
        float next = lvl < max ? gm.StatAt(item, lvl + 1) : cur;
        float sCur = 0f, sNext = 0f; // velocidade só existe para ferramentas
        if (ShopInfo.IsTool(item)) { sCur = gm.ToolSpeedAt(lvl); sNext = lvl < max ? gm.ToolSpeedAt(lvl + 1) : sCur; }
        previewText.text = L.Get(ShopInfo.PreviewKey(item), cur, next, sCur, sNext);
        if (lvl >= max) { buttonLabel.text = L.Get("shop_max"); button.interactable = false; return; }
        int cost = gm.GetCost(item);
        buttonLabel.text = L.Get(lvl == 0 ? "shop_buy" : "shop_upgrade", cost);
        button.interactable = gm.Coins >= cost;
    }
}

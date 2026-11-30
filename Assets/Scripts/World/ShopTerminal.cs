using UnityEngine;

/// <summary>Balcão da loja de equipamentos: E abre a interface de compra/melhoria.</summary>
public class ShopTerminal : MonoBehaviour, IInteractable
{
    public bool CanInteract => true;
    public string PromptKey => "action_shop";
    public void Interact() { UIManager.Instance.OpenShop(); }
}

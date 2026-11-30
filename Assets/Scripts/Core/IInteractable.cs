/// <summary>Contrato para objetos com os quais o jogador interage apertando E.</summary>
public interface IInteractable
{
    /// <summary>Se verdadeiro, o prompt aparece e E funciona.</summary>
    bool CanInteract { get; }
    /// <summary>Chave da StringTable com o texto da ação mostrado no prompt.</summary>
    string PromptKey { get; }
    /// <summary>Executa a interação.</summary>
    void Interact();
}

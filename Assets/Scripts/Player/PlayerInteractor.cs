using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Detecta o IInteractable mais próximo (loja, porta, placa de relíquia) e executa com a tecla E.</summary>
public class PlayerInteractor : MonoBehaviour
{
    /// <summary>Alcance de interação em unidades.</summary>
    [SerializeField] private float radius = 1.8f;

    private void Update()
    {
        var gm = GameManager.Instance;
        var ui = UIManager.Instance;
        if (gm == null || ui == null) return;
        if (gm.InputBlocked) { ui.SetPrompt(null); return; }

        IInteractable best = null;
        float bestDist = float.MaxValue;
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, radius))
        {
            var it = hit.GetComponentInParent<IInteractable>();
            if (it == null || !it.CanInteract) continue;
            // Distância até o ponto mais próximo do collider (funciona para objetos grandes).
            float d = ((Vector2)hit.ClosestPoint(transform.position) - (Vector2)transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = it; }
        }

        ui.SetPrompt(best?.PromptKey);
        if (best != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) best.Interact();
    }
}

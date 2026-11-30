using System.Collections;
using UnityEngine;

/// <summary>Lixeira: E esvazia a mochila e entrega as moedas pendentes. A tampa abre e sobe um "+N" flutuante.</summary>
public class TrashBin : MonoBehaviour, IInteractable
{
    /// <summary>Tampa (filho visual) animada ao esvaziar.</summary>
    [SerializeField] private Transform lid;

    public bool CanInteract => GameManager.Instance != null && GameManager.Instance.CarriedDirt > 0.01f;
    public string PromptKey => "action_trash";

    public void Interact()
    {
        int coins = GameManager.Instance.EmptyBag();
        SfxManager.P(Sfx.Whoosh, 0.8f);
        UIManager.Instance.FloatingTextWorld(transform.position + Vector3.up * 0.8f, "+" + coins, new Color(1f, 0.85f, 0.3f));
        StartCoroutine(LidRoutine());
    }

    private IEnumerator LidRoutine()
    {
        if (lid == null) yield break;
        Vector3 p0 = lid.localPosition;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.15f)
        {
            lid.localPosition = p0 + Vector3.up * 0.35f * t;
            lid.localRotation = Quaternion.Euler(0f, 0f, 35f * t);
            yield return null;
        }
        yield return new WaitForSeconds(0.35f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
        {
            lid.localPosition = p0 + Vector3.up * 0.35f * (1f - t);
            lid.localRotation = Quaternion.Euler(0f, 0f, 35f * (1f - t));
            yield return null;
        }
        lid.localPosition = p0; lid.localRotation = Quaternion.identity;
    }
}

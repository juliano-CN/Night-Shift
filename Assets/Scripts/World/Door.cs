using System.Collections;
using UnityEngine;

/// <summary>Porta de uma ala: abre (E) quando a sala anterior está 100% limpa; ao abrir, desliza com som.</summary>
public class Door : MonoBehaviour, IInteractable
{
    [SerializeField] private string wingId = "egito";
    [SerializeField] private Room requiredRoom;
    [SerializeField] private Collider2D blocker;
    [SerializeField] private SpriteRenderer visual;
    /// <summary>Porta numa parede horizontal (encolhe no eixo X ao abrir).</summary>
    [SerializeField] private bool horizontal;

    public string WingId => wingId;
    public bool IsOpen { get; private set; }

    /// <summary>Abre/fecha a porta; com animate=true a porta encolhe devagar e toca o som.</summary>
    public void SetOpen(bool open, bool animate)
    {
        IsOpen = open;
        if (blocker != null) blocker.enabled = !open;
        if (visual == null) return;
        if (open && animate) StartCoroutine(Slide());
        else visual.enabled = !open;
    }

    private IEnumerator Slide()
    {
        SfxManager.P(Sfx.Door);
        Vector3 s = visual.transform.localScale;
        float t = 0f;
        while (t < 0.9f)
        {
            t += Time.unscaledDeltaTime;
            float k = t / 0.9f;
            visual.transform.localScale = horizontal ? new Vector3(Mathf.Lerp(s.x, 0.05f, k), s.y, 1f) : new Vector3(s.x, Mathf.Lerp(s.y, 0.05f, k), 1f);
            yield return null;
        }
        visual.enabled = false;
        visual.transform.localScale = s;
    }

    public bool CanInteract => !IsOpen;
    public string PromptKey => requiredRoom != null && requiredRoom.IsComplete ? "action_door" : "action_door_locked";
    public void Interact()
    {
        if (requiredRoom != null && requiredRoom.IsComplete) GameManager.Instance.UnlockWing(wingId, this);
        else SfxManager.P(Sfx.Denied);
    }
}

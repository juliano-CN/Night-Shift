using System.Collections;
using UnityEngine;

/// <summary>
/// Relíquia sobre um pedestal (trigger, camuflada pela sujeira opaca). Possui uma sub-região 4x4 do grid; ao limpá-la
/// por completo é "Restaurada": cerimônia (feixe de luz, partículas), brilho dourado e placa. Também guarda se já foi
/// "descoberta" (primeiro vislumbre do pedestal).
/// </summary>
public class Relic : MonoBehaviour, IInteractable
{
    [SerializeField] private string relicId;
    [SerializeField] private Vector2Int regionMin;
    [SerializeField] private Vector2Int regionSize = new Vector2Int(4, 4);
    [SerializeField] private SpriteRenderer icon;
    /// <summary>Tom antes de restaurar (levemente escurecido) e depois (cor original da arte). A arte é a mesma do catálogo (UI/Relics).</summary>
    [SerializeField] private Color dullColor = new Color(0.7f, 0.7f, 0.75f);
    [SerializeField] private Color glowColor = Color.white;

    public string Id => relicId;
    public Vector2Int RegionMin => regionMin;
    public Vector2Int RegionSize => regionSize;
    private Vector3 iconBase = Vector3.one;

    public bool IsRestored { get; private set; }
    public bool IsDiscovered { get; private set; }
    public string NameKey => $"relic_{relicId}_name";
    public string DescKey => $"relic_{relicId}_desc";

    private void Awake() { if (icon != null) iconBase = icon.transform.localScale; } // o pulso é relativo ao tamanho da arte

    public void SetRestored(bool restored, bool animate)
    {
        IsRestored = restored;
        if (icon != null) icon.color = restored ? glowColor : dullColor;
    }

    public void SetDiscovered(bool d) { IsDiscovered = d; }

    /// <summary>Cerimônia visual de restauração: feixe de luz dourado que sobe, aparece e some.</summary>
    public void PlayCeremony() { StartCoroutine(CeremonyRoutine()); }

    private IEnumerator CeremonyRoutine()
    {
        var beam = new GameObject("Beam");
        beam.transform.SetParent(transform, false);
        beam.transform.localPosition = new Vector3(0f, 4f, 0f);
        var sr = beam.AddComponent<SpriteRenderer>();
        sr.sprite = PlaceholderSprites.Square; sr.sortingOrder = 8;
        float t = 0f;
        while (t < 2.4f)
        {
            t += Time.unscaledDeltaTime; // continua na câmera lenta
            float k = Mathf.Clamp01(t / 2.4f);
            sr.color = new Color(1f, 0.9f, 0.5f, Mathf.Sin(Mathf.PI * k) * 0.45f);
            beam.transform.localScale = new Vector3(1.2f * (1f - 0.5f * k), 9f, 1f);
            yield return null;
        }
        Destroy(beam);
    }

    private void Update()
    {
        if (IsRestored && icon != null)
        {
            float s = 1f + Mathf.Sin(Time.time * 2.5f) * 0.07f;
            icon.transform.localScale = iconBase * s;
        }
    }

    public bool CanInteract => IsRestored;
    public string PromptKey => "action_read";
    public void Interact() { UIManager.Instance.ShowPlaque(this); }
}

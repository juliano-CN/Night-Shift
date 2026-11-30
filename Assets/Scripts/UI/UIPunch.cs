using UnityEngine;

/// <summary>Efeito de "pulinho" (escala) em qualquer elemento de UI; use UIPunch.Play(transform).</summary>
public class UIPunch : MonoBehaviour
{
    private float t = -1f, strength;

    public static void Play(Transform tr, float strength = 0.25f)
    {
        var p = tr.GetComponent<UIPunch>();
        if (p == null) p = tr.gameObject.AddComponent<UIPunch>();
        p.t = 0f; p.strength = strength;
    }

    private void Update()
    {
        if (t < 0f) return;
        t += Time.unscaledDeltaTime / 0.3f;
        if (t >= 1f) { transform.localScale = Vector3.one; t = -1f; return; }
        transform.localScale = Vector3.one * (1f + strength * Mathf.Sin(t * Mathf.PI) * (1f - t));
    }
}

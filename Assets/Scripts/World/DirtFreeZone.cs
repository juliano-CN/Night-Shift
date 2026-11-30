using UnityEngine;

/// <summary>
/// Marca uma área do mundo SEM sujeira (a loja e as lixeiras usam). Se você arrastar o objeto no editor,
/// a área acompanha; o contorno vermelho aparece na Scene view. Evita sujeira escondida embaixo do objeto.
/// </summary>
public class DirtFreeZone : MonoBehaviour
{
    /// <summary>Tamanho da área, em unidades, centrada no objeto.</summary>
    [SerializeField] private Vector2 size = Vector2.one;

    public Rect WorldRect => new Rect((Vector2)transform.position - size / 2f, size);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
    }
}

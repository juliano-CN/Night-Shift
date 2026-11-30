using UnityEngine;

/// <summary>
/// Animação procedural do jogador (no filho "Visuals", junto do SpriteRenderer): o sprite é SEMPRE de frente e só vira
/// (flipX) quando anda para a direita/esquerda; balanço vertical, squash &amp; stretch e uma leve inclinação no eixo Z
/// (alterna a cada passo e se inclina para o lado em que anda). Não mexe em física nem em lógica.
/// </summary>
public class PlayerVisuals : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private float bobSpeed = 14f;
    [SerializeField] private float bobAmount = 0.07f;
    /// <summary>Inclinação (graus no eixo Z) que alterna esquerda/direita a cada passo.</summary>
    [SerializeField] private float waddleDegrees = 6f;
    /// <summary>Inclinação extra (graus) para o lado em que o jogador anda.</summary>
    [SerializeField] private float leanDegrees = 3f;
    /// <summary>O sprite original olha para a direita? Desmarque se a sua arte olha para a esquerda.</summary>
    [SerializeField] private bool artFacesRight = true;

    private Vector3 baseScale;
    private SpriteRenderer sr;
    private float phase, tilt;

    private void Awake() { baseScale = transform.localScale; sr = GetComponent<SpriteRenderer>(); }

    private void Update()
    {
        Vector2 v = body != null ? body.linearVelocity : Vector2.zero;
        float k = Mathf.Clamp01(v.magnitude / 5f); // 0 parado, 1 correndo

        // Vira o sprite só no sentido horizontal (andando só para cima/baixo, mantém o lado atual).
        if (sr != null && Mathf.Abs(v.x) > 0.3f) sr.flipX = artFacesRight ? v.x < 0f : v.x > 0f;

        phase += Time.deltaTime * bobSpeed * k;
        transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(phase)) * bobAmount * k, 0f);

        // Squash & stretch (mantido).
        float sq = Mathf.Sin(phase * 2f) * 0.08f * k;
        transform.localScale = new Vector3(baseScale.x * (1f + sq), baseScale.y * (1f - sq), 1f);

        // Inclinação em Z: balanço a cada passo + inclinação para o lado do movimento; suaviza ao parar.
        float target = Mathf.Sin(phase) * waddleDegrees * k - Mathf.Clamp(v.x / 5f, -1f, 1f) * leanDegrees;
        tilt = Mathf.Lerp(tilt, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
    }
}

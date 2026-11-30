using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimentação top-down (WASD/Setas) com aceleração/frenagem suaves. Fica no GameObject raiz "Player"
/// (Rigidbody2D + Collider2D); o SpriteRenderer fica no filho "Visuals". A velocidade soma o power-up "Move Speed".
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    /// <summary>Aceleração em unidades/s² (maior = mais responsivo).</summary>
    [SerializeField] private float acceleration = 45f;

    private Rigidbody2D rb;
    private Vector2 input;

    public Vector2 Facing { get; private set; } = Vector2.down;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    private void Update()
    {
        input = Vector2.zero;
        if (GameManager.Instance == null || GameManager.Instance.InputBlocked) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);
        if (input.sqrMagnitude > 0.01f) Facing = input.normalized;
    }

    private void FixedUpdate()
    {
        float speed = moveSpeed + (GameManager.Instance != null ? GameManager.Instance.MoveSpeedBonus : 0f);
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, input * speed, acceleration * Time.fixedDeltaTime);
    }
}

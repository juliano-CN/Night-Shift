using UnityEngine;

/// <summary>
/// Ferramenta visível na mão do jogador, apontando para o círculo de limpeza e balançando enquanto limpa.
/// Cada ferramenta tem o PRÓPRIO sprite (desenhe apontando para a DIREITA); ao trocar de ferramenta o sprite muda
/// com um "pulinho". Quando a ferramenta aponta para a esquerda o sprite é espelhado em Y (não fica de cabeça para baixo).
/// O SpriteRenderer fica no filho "Visuals".
/// </summary>
public class ToolVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sprite;
    /// <summary>Um sprite por ferramenta, na ordem: Duster/Vacuum, Mop, Polisher, Steamer. Vazio = mantém o sprite atual do filho Visuals.</summary>
    [SerializeField] private Sprite[] toolSprites = new Sprite[4];

    private ToolType? lastTool;
    private float punch;

    /// <summary>Atualiza sprite, posição, rotação, tamanho e cor da ferramenta.</summary>
    public void Apply(Vector2 playerPos, Vector2 dir, ToolType tool, int level, bool cleaning)
    {
        int idx = (int)tool;
        bool perTool = toolSprites != null && idx < toolSprites.Length && toolSprites[idx] != null;
        if (perTool && sprite.sprite != toolSprites[idx]) sprite.sprite = toolSprites[idx];
        if (lastTool.HasValue && lastTool.Value != tool) punch = 1f; // pulinho ao trocar de ferramenta
        lastTool = tool;
        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);

        float wave = Mathf.Sin(Time.time * 16f);
        transform.position = playerPos + dir * (0.55f + (cleaning ? wave * 0.08f : 0f));
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + (cleaning ? wave * (18f + 6f * (level - 1)) : 0f));
        sprite.flipY = dir.x < 0f; // apontando para a esquerda o sprite giraria de cabeça para baixo

        float grow = (1f + 0.2f * (level - 1)) * (1f + 0.35f * Mathf.Sin(punch * Mathf.PI));
        if (perTool)
        {
            sprite.transform.localScale = new Vector3(grow, grow, 1f);
            // Nível: leve brilho (nível 2 prateado, nível 3 dourado); a cor da arte é preservada.
            sprite.color = level >= 3 ? new Color(1f, 0.92f, 0.6f) : level == 2 ? new Color(0.82f, 0.9f, 1f) : Color.white;
        }
        else
        {
            // Compatibilidade (sem sprites por ferramenta): um sprite único, escalado e tingido por ferramenta.
            Vector2 size = tool == ToolType.Duster ? new Vector2(0.5f, 0.18f)
                         : tool == ToolType.Mop ? new Vector2(0.75f, 0.14f)
                         : tool == ToolType.Polisher ? new Vector2(0.28f, 0.28f) : new Vector2(0.45f, 0.3f);
            sprite.transform.localScale = new Vector3(size.x * grow, size.y * grow, 1f);
            Color tint = tool == ToolType.Duster ? new Color(0.95f, 0.95f, 1f) : tool == ToolType.Mop ? new Color(0.9f, 0.7f, 0.5f)
                       : tool == ToolType.Polisher ? new Color(1f, 0.9f, 0.5f) : new Color(0.6f, 0.85f, 1f);
            Color lvl = level >= 3 ? new Color(1f, 0.85f, 0.3f) : level == 2 ? new Color(0.8f, 0.88f, 1f) : new Color(0.6f, 0.6f, 0.62f);
            sprite.color = tint * lvl;
        }
    }
}

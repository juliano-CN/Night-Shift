using UnityEngine;

/// <summary>
/// Power-up "Relic Detector": quando há uma relíquia não restaurada dentro do alcance, emite pulsos (anel + bip)
/// cada vez mais rápidos e agudos quanto mais perto o jogador está. Não revela a posição exata.
/// </summary>
public class RelicDetector : MonoBehaviour
{
    [SerializeField] private DirtGridManager grid;
    private float timer;

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsReady || !gm.IsPlaying) return;
        float range = gm.DetectorRange;
        if (range <= 0f) return;

        float best = float.MaxValue;
        foreach (var r in grid.AllRelics)
        {
            if (r.IsRestored) continue;
            float d = Vector2.Distance(transform.position, r.transform.position);
            if (d < best) best = d;
        }
        if (best > range) { timer = 0f; return; }

        float ratio = best / range;                       // 0 = em cima, 1 = no limite do alcance
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Mathf.Lerp(0.3f, 1.6f, ratio);
        SfxManager.P(Sfx.Ping, 0.5f, Mathf.Lerp(1.7f, 0.8f, ratio));
        var go = new GameObject("PingRing");
        go.transform.position = transform.position;
        go.AddComponent<PingRing>().Init(Mathf.Lerp(1f, 0.45f, ratio));
    }
}

/// <summary>Anel que se expande e some (efeito visual do detector).</summary>
public class PingRing : MonoBehaviour
{
    private SpriteRenderer sr;
    private float t, strength;

    public void Init(float alpha)
    {
        strength = alpha;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = PlaceholderSprites.Ring; sr.sortingOrder = 8;
    }

    private void Update()
    {
        t += Time.deltaTime / 0.7f;
        if (t >= 1f) { Destroy(gameObject); return; }
        float s = Mathf.Lerp(0.8f, 5f, 1f - (1f - t) * (1f - t));
        transform.localScale = new Vector3(s, s, 1f);
        sr.color = new Color(0.4f, 1f, 0.9f, (1f - t) * strength);
    }
}

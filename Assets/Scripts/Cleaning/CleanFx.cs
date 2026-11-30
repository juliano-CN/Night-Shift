using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efeitos de limpeza: (1) explosão de partículas e (2) "lascas" de sujeira que voam até o jogador (a mochila),
/// reforçando a sensação de coletar. As lascas usam um pool de sprites (sem custo de alocação).
/// </summary>
public class CleanFx : MonoBehaviour
{
    public static CleanFx Instance { get; private set; }

    private ParticleSystem ps;

    private class Chip { public Transform t; public SpriteRenderer sr; public Vector3 p0, ctrl; public float time, dur; public Transform target; }
    private readonly List<Chip> active = new List<Chip>();
    private readonly Stack<Chip> pool = new Stack<Chip>();

    private void Awake()
    {
        Instance = this;
        ps = gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.playOnAwake = false; main.startLifetime = 0.5f;
        main.startSpeed = 1.5f; main.startSize = 0.12f; main.maxParticles = 800;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.2f;
        var r = GetComponent<ParticleSystemRenderer>();
        // Material padrão de sprites emprestado de um SpriteRenderer (Shader.Find pode falhar em builds/WebGL por stripping).
        var probe = new GameObject("MatProbe").AddComponent<SpriteRenderer>();
        r.sharedMaterial = probe.sharedMaterial;
        Destroy(probe.gameObject);
        r.sortingOrder = 20;
    }

    /// <summary>Emite "count" partículas na posição com a cor dada.</summary>
    public void Burst(Vector3 position, Color color, int count = 3)
    {
        var p = new ParticleSystem.EmitParams { position = position, startColor = color };
        ps.Emit(p, count);
    }

    /// <summary>Lança "count" lascas coloridas que fazem uma curva até o alvo (jogador/mochila).</summary>
    public void Fly(Vector3 from, Color color, int count, Transform target)
    {
        for (int n = 0; n < count && active.Count < 150; n++)
        {
            var c = pool.Count > 0 ? pool.Pop() : NewChip();
            c.p0 = from + (Vector3)(Random.insideUnitCircle * 0.4f);
            c.ctrl = c.p0 + (Vector3)(Random.insideUnitCircle * 1.2f) + Vector3.up * 0.8f;
            c.time = 0f; c.dur = Random.Range(0.35f, 0.6f); c.target = target;
            c.sr.color = color;
            c.t.gameObject.SetActive(true);
            active.Add(c);
        }
    }

    private Chip NewChip()
    {
        var go = new GameObject("Chip");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PlaceholderSprites.Circle; sr.sortingOrder = 15;
        return new Chip { t = go.transform, sr = sr };
    }

    private void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var c = active[i];
            c.time += Time.deltaTime;
            float k = c.time / c.dur;
            if (k >= 1f || c.target == null)
            {
                c.t.gameObject.SetActive(false);
                pool.Push(c);
                active[i] = active[active.Count - 1]; active.RemoveAt(active.Count - 1);
                continue;
            }
            float e = k * k; // acelera ao chegar no jogador
            Vector3 p1 = c.target.position;
            c.t.position = (1f - e) * (1f - e) * c.p0 + 2f * (1f - e) * e * c.ctrl + e * e * p1;
            c.t.localScale = Vector3.one * 0.16f * (1f - 0.6f * k);
        }
    }
}

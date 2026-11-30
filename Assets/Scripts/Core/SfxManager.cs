using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Efeitos sonoros disponíveis.</summary>
public enum Sfx { Plim, Coin, Pop, Discover, Door, Ping, Whoosh, Achievement, Buy, Denied, Milestone }

/// <summary>
/// ÁUDIO MINIMALISTA PARA TESTE: todos os sons são gerados por código (sem arquivos).
/// Para usar sons de verdade, substitua o AudioClip em <c>clips[...]</c>/<c>loops[...]</c> (ou atribua após o Awake).
/// Há um loop de limpeza por ferramenta (volume acompanha a quantidade de sujeira saindo) e um zumbido ambiente baixo.
/// </summary>
public class SfxManager : MonoBehaviour
{
    public static SfxManager Instance { get; private set; }

    /// <summary>Volume geral.</summary>
    [SerializeField, Range(0f, 1f)] private float master = 0.6f;

    private AudioSource oneShot, loopSrc, ambience;
    private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    private readonly AudioClip[] loops = new AudioClip[4];
    private readonly System.Random rng = new System.Random(7);
    private float loopTarget;
    private int loopIndex = -1;

    /// <summary>Atalho seguro: toca um efeito se o gerenciador existir.</summary>
    public static void P(Sfx s, float volume = 1f, float pitch = 1f) { if (Instance != null) Instance.Play(s, volume, pitch); }

    private float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
    private static float Note(float t, float start, float f, float decay, float amp) =>
        t < start ? 0f : Mathf.Sin(2f * Mathf.PI * f * (t - start)) * Mathf.Exp(-decay * (t - start)) * amp;

    private static AudioClip Make(string name, float seconds, Func<float, float> f)
    {
        const int rate = 22050;
        int len = (int)(rate * seconds);
        var data = new float[len];
        for (int i = 0; i < len; i++) data[i] = Mathf.Clamp(f(i / (float)rate), -1f, 1f);
        var c = AudioClip.Create(name, len, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    private void Awake()
    {
        Instance = this;
        oneShot = gameObject.AddComponent<AudioSource>();
        loopSrc = gameObject.AddComponent<AudioSource>(); loopSrc.loop = true; loopSrc.volume = 0f;
        ambience = gameObject.AddComponent<AudioSource>(); ambience.loop = true;
        BuildClips();
        ambience.clip = Make("ambience", 4f, t =>
            (Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 82.5f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 110f * t))
            * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.25f * t)) * 0.06f);
        ambience.volume = 0.5f * master;
        ambience.Play();
    }

    private void BuildClips()
    {
        float lp1 = 0f, lp2 = 0f, lp3 = 0f, lp4 = 0f, prev = 0f;
        // Loops de limpeza (2 s): espanador = chiado agudo, esfregão = swish grave, polidor = rangido, vapor = jato.
        loops[0] = Make("duster", 2f, t => { float n = N(); float hp = n - prev; prev = n; return hp * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 3f * t)) * 0.45f; });
        loops[1] = Make("mop", 2f, t => { lp1 += (N() - lp1) * 0.06f; return lp1 * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t)) * 2.5f; });
        loops[2] = Make("polisher", 2f, t => Mathf.Sin(2f * Mathf.PI * (1500f + 250f * Mathf.Sin(2f * Mathf.PI * 2f * t)) * t) * 0.12f
                                             + N() * 0.05f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 4f * t)));
        loops[3] = Make("steamer", 2f, t => { lp2 += (N() - lp2) * 0.35f; return lp2 * 0.5f * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 5f * t)); });

        clips[Sfx.Plim] = Make("plim", 0.9f, t => Note(t, 0f, 988f, 5f, 0.35f) + Note(t, 0f, 1318f, 5f, 0.2f) + Note(t, 0.12f, 1568f, 5f, 0.3f));
        clips[Sfx.Coin] = Make("coin", 0.2f, t => (Mathf.Sin(2f * Mathf.PI * 1760f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 2349f * t)) * Mathf.Exp(-22f * t) * 0.3f);
        clips[Sfx.Pop] = Make("pop", 0.15f, t => Mathf.Sin(2f * Mathf.PI * (500f * t - 1500f * t * t)) * Mathf.Exp(-18f * t) * 0.4f);
        clips[Sfx.Discover] = Make("discover", 0.7f, t => Note(t, 0f, 523f, 6f, 0.25f) + Note(t, 0.09f, 659f, 6f, 0.25f) + Note(t, 0.18f, 784f, 6f, 0.25f));
        clips[Sfx.Door] = Make("door", 1f, t => { lp3 += (N() - lp3) * 0.05f; return lp3 * Mathf.Exp(-3f * t) * 1.5f + Mathf.Sin(2f * Mathf.PI * 80f * t) * Mathf.Exp(-4f * t) * 0.4f; });
        clips[Sfx.Ping] = Make("ping", 0.4f, t => Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-9f * t) * 0.3f);
        clips[Sfx.Whoosh] = Make("whoosh", 0.4f, t => { float c = Mathf.Lerp(0.02f, 0.3f, Mathf.Sin(Mathf.PI * t / 0.4f)); lp4 += (N() - lp4) * c; return lp4 * Mathf.Sin(Mathf.PI * t / 0.4f) * 1.6f; });
        clips[Sfx.Achievement] = Make("achievement", 0.9f, t => Note(t, 0f, 659f, 5f, 0.25f) + Note(t, 0.1f, 784f, 5f, 0.25f) + Note(t, 0.2f, 988f, 5f, 0.25f) + Note(t, 0.3f, 1318f, 4f, 0.3f));
        clips[Sfx.Buy] = Make("buy", 0.4f, t => Note(t, 0f, 784f, 9f, 0.3f) + Note(t, 0.07f, 1175f, 9f, 0.3f));
        clips[Sfx.Denied] = Make("denied", 0.25f, t => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 150f * t)) * Mathf.Exp(-12f * t) * 0.2f);
        clips[Sfx.Milestone] = Make("milestone", 0.6f, t => Note(t, 0f, 659f, 6f, 0.25f) + Note(t, 0.08f, 880f, 6f, 0.25f) + Note(t, 0.16f, 1175f, 5f, 0.3f));
    }

    /// <summary>Toca um efeito (substitua o clip no dicionário para usar áudio real).</summary>
    public void Play(Sfx s, float volume = 1f, float pitch = 1f)
    {
        if (!clips.TryGetValue(s, out var c) || c == null) return;
        oneShot.pitch = pitch;
        oneShot.PlayOneShot(c, volume * master);
    }

    /// <summary>Define o loop de limpeza: ferramenta e volume alvo (0 = silêncio). O volume sobe/desce suavemente.</summary>
    public void SetLoop(ToolType t, float volume, float pitch = 1f)
    {
        loopTarget = volume;
        loopSrc.pitch = pitch; // ferramentas melhores soam mais agudas e cheias
        if (loopIndex != (int)t) { loopIndex = (int)t; loopSrc.clip = loops[loopIndex]; loopSrc.Play(); }
    }

    private void Update()
    {
        loopSrc.volume = Mathf.MoveTowards(loopSrc.volume, loopTarget * master, Time.unscaledDeltaTime * 4f);
        if (loopSrc.clip != null && !loopSrc.isPlaying) loopSrc.Play();
    }
}

using System;

/// <summary>
/// Ponte neutra com plataformas web (CrazyGames, etc.) sem depender de nenhum SDK. O jogo dispara os eventos; um adaptador
/// de ~10 linhas (veja WEBGL_GUIDE.md) liga cada um ao SDK escolhido.
/// GameplayStart/GameplayStop: alternam quando o jogador realmente está jogando (fora de menus, painéis e cenas de câmera).
/// Happytime: momento de comemoração (relíquia restaurada, conquista).
/// </summary>
public static class PlatformHooks
{
    public static event Action GameplayStart;
    public static event Action GameplayStop;
    public static event Action Happytime;

    private static bool gameplaying;

    /// <summary>Informa o estado atual; só dispara os eventos quando ele muda.</summary>
    public static void SetGameplay(bool playing)
    {
        if (playing == gameplaying) return;
        gameplaying = playing;
        if (playing) GameplayStart?.Invoke(); else GameplayStop?.Invoke();
    }

    public static void RaiseHappytime() { Happytime?.Invoke(); }
}

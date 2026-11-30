using System.IO;
using UnityEngine;

/// <summary>
/// Persistência em JSON: arquivo no PC/Editor e PlayerPrefs no WebGL (armazenado no IndexedDB do navegador).
/// Nunca grava a cada frame/célula: usa debounce de 2s, marcos e fechamento do app.
/// </summary>
public class SaveSystem : MonoBehaviour
{
    private const string PrefsKey = "NightShiftSave";
    /// <summary>Contagem regressiva do auto-save (negativa = nada agendado).</summary>
    private float pendingTimer = -1f;

    private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    /// <summary>Existe save salvo?</summary>
    public bool HasSave()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.HasKey(PrefsKey);
#else
        return File.Exists(FilePath);
#endif
    }

    /// <summary>Carrega o save (null se não existir ou estiver corrompido).</summary>
    public SaveData Load()
    {
        if (!HasSave()) return null;
        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string json = PlayerPrefs.GetString(PrefsKey);
#else
            string json = File.ReadAllText(FilePath);
#endif
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (System.Exception e) { Debug.LogWarning("Falha ao carregar save: " + e.Message); return null; }
    }

    /// <summary>Grava o save imediatamente.</summary>
    public void Save(SaveData data)
    {
        string json = JsonUtility.ToJson(data);
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();
#else
        File.WriteAllText(FilePath, json);
#endif
    }

    /// <summary>Apaga o save (Novo Jogo).</summary>
    public void Delete()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayerPrefs.DeleteKey(PrefsKey);
#else
        if (File.Exists(FilePath)) File.Delete(FilePath);
#endif
    }

    /// <summary>Agenda um save daqui a "delay" segundos (debounce: reagendar reinicia a contagem).</summary>
    public void ScheduleSave(float delay) { pendingTimer = delay; }

    /// <summary>Cancela o save agendado (jogador voltou a limpar).</summary>
    public void CancelScheduledSave() { pendingTimer = -1f; }

    /// <summary>Auto-save periódico (segundos) enquanto joga: no WebGL, fechar a aba não garante OnApplicationQuit.</summary>
    [SerializeField] private float periodicSeconds = 30f;
    private float periodic;

    private void Update()
    {
        periodic += Time.unscaledDeltaTime;
        if (periodic >= periodicSeconds) { periodic = 0f; if (GameManager.Instance != null) GameManager.Instance.SaveNow(); } // SaveNow só grava em jogo
        if (pendingTimer < 0f) return;
        pendingTimer -= Time.unscaledDeltaTime;
        if (pendingTimer <= 0f) { pendingTimer = -1f; GameManager.Instance.SaveNow(); }
    }

    // Gatilho de encerramento (no WebGL o fechamento da aba também dispara pause/focus).
    private void OnApplicationQuit() { if (GameManager.Instance != null) GameManager.Instance.SaveNow(); }
    // Aba/janela perdeu o foco (comum ao trocar de aba no navegador): salva.
    private void OnApplicationFocus(bool focus) { if (!focus && GameManager.Instance != null) GameManager.Instance.SaveNow(); }
    private void OnApplicationPause(bool paused) { if (paused && GameManager.Instance != null) GameManager.Instance.SaveNow(); }
}

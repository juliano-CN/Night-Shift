using System.Collections;
using UnityEngine;

/// <summary>
/// Câmera ortográfica: segue o jogador, com tremor (Shake), "soco" de zoom e cenas de foco (Focus)
/// usadas na restauração de relíquias e na abertura de portas. Usa tempo não escalado (funciona na câmera lenta).
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [SerializeField] private Transform target;
    [SerializeField] private float smooth = 8f;

    private Camera cam;
    private float baseSize;
    private float shakeMag, shakeDur, shakeTime;
    private float focusZoom;
    private bool focusing;
    private Vector3 focusPos;

    private void Awake() { Instance = this; cam = GetComponent<Camera>(); baseSize = cam.orthographicSize; }

    /// <summary>Tremor de câmera (a intensidade cai até zero no fim da duração).</summary>
    public void Shake(float magnitude, float duration)
    {
        if (magnitude < shakeMag * (shakeTime / Mathf.Max(0.01f, shakeDur))) return;
        shakeMag = magnitude; shakeDur = duration; shakeTime = duration;
    }

    /// <summary>
    /// Cena: a câmera vai até "pos" e fica "hold" segundos (tempo real), aproximando "zoom" unidades;
    /// durante os primeiros "slowSeconds" o tempo do jogo fica em "slowScale". Bloqueia o input do jogador.
    /// </summary>
    public void Focus(Vector3 pos, float hold, float zoom, float slowScale, float slowSeconds)
    {
        StopAllCoroutines();
        StartCoroutine(FocusRoutine(pos, hold, zoom, slowScale, slowSeconds));
    }

    private IEnumerator FocusRoutine(Vector3 pos, float hold, float zoom, float slowScale, float slowSeconds)
    {
        var gm = GameManager.Instance;
        gm.CinematicActive = true; focusing = true; focusPos = pos; focusZoom = zoom;
        if (slowSeconds > 0f) Time.timeScale = slowScale;
        yield return new WaitForSecondsRealtime(slowSeconds);
        Time.timeScale = 1f;
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, hold - slowSeconds));
        focusing = false; focusZoom = 0f; gm.CinematicActive = false;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        float dt = Time.unscaledDeltaTime;
        Vector3 goal = focusing ? focusPos : target.position;
        goal.z = -10f;
        Vector3 pos = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * dt));
        if (shakeTime > 0f)
        {
            shakeTime -= dt;
            Vector2 o = Random.insideUnitCircle * shakeMag * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur));
            pos += new Vector3(o.x, o.y, 0f);
        }
        transform.position = pos;
        float size = baseSize - focusZoom;
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, 1f - Mathf.Exp(-5f * dt));
    }
}

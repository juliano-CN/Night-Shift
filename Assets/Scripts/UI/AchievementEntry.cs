using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Linha da aba de conquistas do catálogo: descrição da meta e estado (desbloqueada / bloqueada).</summary>
public class AchievementEntry : MonoBehaviour
{
    [SerializeField] private string achievementId;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Image icon;
    [SerializeField] private Sprite doneSprite;
    [SerializeField] private Sprite lockedSprite;

    public void Refresh()
    {
        bool done = GameManager.Instance.IsAchievementUnlocked(achievementId);
        nameText.text = L.Get(achievementId);
        statusText.text = L.Get(done ? "ach_status_done" : "ach_status_locked");
        statusText.color = UiTheme.Text(UiSurface.Row, done ? UiEmphasis.Accent : UiEmphasis.Subtle); // legível sobre a linha
        if (doneSprite != null && lockedSprite != null) { icon.sprite = done ? doneSprite : lockedSprite; icon.color = Color.white; }
        else icon.color = done ? new Color(1f, 0.85f, 0.3f) : new Color(0.3f, 0.3f, 0.35f);
    }
}

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("References")]
    public PlayerController player;

    [Header("Fireball (Q) UI")]
    public Image fireballOverlay;
    public TextMeshProUGUI fireballText;

    [Header("Teleport (F) UI")]
    public Image teleportOverlay;
    public TextMeshProUGUI teleportText;

    [Header("Health Bar")]
    public Image healthBarOverlay;

    void Update()
    {
        if (player == null) return;

        UpdateCooldownUI(player.fireballTimer, player.fireballCooldown, fireballOverlay, fireballText);
        UpdateCooldownUI(player.teleportTimer, player.teleportCooldown, teleportOverlay, teleportText);
        UpdateHealthUI();
    }

    void UpdateHealthUI()
    {
        if (healthBarOverlay != null)
        {
            healthBarOverlay.fillAmount = player.currentHealth / player.maxHealth;
        }
    }

    void UpdateCooldownUI(float currentTimer, float maxCooldown, Image overlay, TextMeshProUGUI text)
    {
        if (currentTimer > 0)
        {
            // 쿨타임 오버레이 (진행도 표시: 1 -> 0)
            if (overlay != null)
            {
                overlay.fillAmount = currentTimer / maxCooldown;
            }

            // 쿨타임 텍스트 표시 (소수점 첫째자리까지)
            if (text != null)
            {
                text.text = currentTimer.ToString("F1");
            }
        }
        else
        {
            // 쿨타임이 끝났을 때
            if (overlay != null) overlay.fillAmount = 0;
            if (text != null) text.text = "";
        }
    }
}

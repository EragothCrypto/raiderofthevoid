using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UI_Manager : MonoBehaviour
{
    [Header("Health Bar")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private float healthLerpSpeed = 5f;

    [Header("Power-Up Display")]
    [SerializeField] private TMP_Text powerUpText;

    [Header("Alpha Pilot Badge")]
    [Tooltip("Shown when player owns Alpha Pilot NFT (20% score bonus).")]
    [SerializeField] private Image alphaPilotBadgeImage;

    [Header("PSG1 Low-Health Flicker")]
    [SerializeField] private Image healthBarFillImage;
    [SerializeField] private Color normalFillColor = new Color(0.2f, 0.8f, 0.2f);
    [SerializeField] private float lowHealthThreshold = 0.2f;
    [SerializeField] private float flickerSpeed = 8f;

    private float _displayedHealthNorm = 1f;
    private bool _healthInitialized;
    private PSG1_PlayerController _playerController;

    private void Start()
    {
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
        }
        if (healthSlider != null && playerHealth != null && playerHealth.MaxHealth > 0)
        {
            _displayedHealthNorm = (float)playerHealth.CurrentHealth / playerHealth.MaxHealth;
            _healthInitialized = true;
        }

        if (healthBarFillImage == null && healthSlider != null && healthSlider.fillRect != null)
            healthBarFillImage = healthSlider.fillRect.GetComponent<Image>();

        if (playerHealth != null)
            _playerController = playerHealth.GetComponent<PSG1_PlayerController>();

        RefreshAlphaPilotBadge();
    }

    private void Update()
    {
        if (healthSlider != null && playerHealth != null && playerHealth.MaxHealth > 0)
        {
            float targetNorm = (float)playerHealth.CurrentHealth / playerHealth.MaxHealth;
            targetNorm = Mathf.Clamp01(targetNorm);
            if (!_healthInitialized)
            {
                _displayedHealthNorm = targetNorm;
                _healthInitialized = true;
            }
            _displayedHealthNorm = Mathf.Lerp(_displayedHealthNorm, targetNorm, healthLerpSpeed * Time.deltaTime);
            healthSlider.value = _displayedHealthNorm;

            if (healthBarFillImage != null)
            {
                if (_displayedHealthNorm < lowHealthThreshold)
                {
                    float t = Mathf.PingPong(Time.time * flickerSpeed, 1f);
                    healthBarFillImage.color = Color.Lerp(normalFillColor, Color.red, t);
                }
                else
                {
                    healthBarFillImage.color = normalFillColor;
                }
            }
        }

        RefreshPowerUpText();
    }

    private void RefreshAlphaPilotBadge()
    {
        if (alphaPilotBadgeImage == null) return;
        bool show = AlphaPilotMintService.Instance != null && AlphaPilotMintService.Instance.CachedHasAlphaPilot;
        alphaPilotBadgeImage.gameObject.SetActive(show);
    }

    private void RefreshPowerUpText()
    {
        if (powerUpText == null) return;

        var labels = new List<string>();
        if (playerHealth != null && playerHealth.IsInvincible)
            labels.Add("Shield On");
        if (_playerController != null)
        {
            if (_playerController.HasSpeedBoost)
                labels.Add("Speed Accelerated");
            if (_playerController.HasRapidFire)
                labels.Add("Rapid Fire");
        }
        if (TacticalMinimap.Instance != null && TacticalMinimap.Instance.IsSonarEnhanced)
            labels.Add("Sonar Enhanced");

        if (labels.Count == 0)
        {
            powerUpText.gameObject.SetActive(false);
            return;
        }
        powerUpText.gameObject.SetActive(true);
        powerUpText.text = string.Join("  |  ", labels);
    }
}

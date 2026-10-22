using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text healthLabel;

    [Header("Colors")]
    [SerializeField] private Color healthyColor =
        new Color(0.15f, 0.08f, 0.35f);
    [SerializeField] private Color warningColor =
        new Color(1f, 0.65f, 0.1f);
    [SerializeField] private Color criticalColor =
        new Color(0.9f, 0.15f, 0.2f);
    
    private void Start()
    {
        if (playerHealth == null || healthSlider == null)
        {
            Debug.LogWarning("HealthBarUI needs PlayerHealth and Slider references.");
            enabled = false;
            return;
        };
        
        healthSlider.minValue = 0;
        healthSlider.maxValue = playerHealth.MaxHealth;
        healthSlider.interactable = false;

        UpdateHealthBar();
    }

    private void Update()
    {
        UpdateHealthBar();
    }

    private void UpdateHealthBar()
    {
        float current = playerHealth.CurrentHealth;
        float maximum = playerHealth.MaxHealth;

        healthSlider.value = current;

        float percent = maximum > 0 ? current / maximum : 0f;

        if (fillImage != null)
        {
            if (percent > 0.6f)
                fillImage.color = healthyColor;
            else if (percent > 0.3f)
                fillImage.color = warningColor;
            else
                fillImage.color = criticalColor;
        }

        if (healthLabel != null)
        {
            healthLabel.text = 
                Mathf.CeilToInt(current) + " / " + 
                Mathf.CeilToInt(maximum);
        }
    }
}

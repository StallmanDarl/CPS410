/*using UnityEngine;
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
}*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode; // Required for finding the local network player

public class HealthBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text healthLabel;

    [Header("Colors")]
    [SerializeField] private Color healthyColor = new Color(0.15f, 0.08f, 0.35f);
    [SerializeField] private Color warningColor = new Color(1f, 0.65f, 0.1f);
    [SerializeField] private Color criticalColor = new Color(0.9f, 0.15f, 0.2f);

    private void Start()
    {
        if (healthSlider == null)
        {
            Debug.LogWarning("HealthBarUI needs a Slider reference.");
            enabled = false;
            return;
        }

        healthSlider.minValue = 0;
        healthSlider.interactable = false;
    }

    private void Update()
    {
        if (playerHealth == null)
        {
            FindLocalPlayerHealth();
            return;
        }

        UpdateHealthBar();
    }

    private void FindLocalPlayerHealth()
    {
        PlayerHealth[] allHealths = FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None);
        foreach (var hp in allHealths)
        {
            NetworkBehaviour netBehaviour = hp.GetComponent<NetworkBehaviour>();
            if (netBehaviour == null || netBehaviour.IsOwner)
            {
                playerHealth = hp;
                healthSlider.maxValue = playerHealth.MaxHealth;
                break;
            }
        }
    }

    private void UpdateHealthBar()
    {
        if (playerHealth == null) return;

        float current = playerHealth.CurrentHealth;
        float maximum = playerHealth.MaxHealth;

        if (healthSlider.maxValue != maximum && maximum > 0)
        {
            healthSlider.maxValue = maximum;
        }

        healthSlider.value = current;

        float percent = maximum > 0 ? current / maximum : 0f;

        if (fillImage != null)
        {
            Color targetColor = healthyColor;

            if (percent <= 0.3f)
                targetColor = criticalColor;
            else if (percent <= 0.6f)
                targetColor = warningColor;

            fillImage.color = targetColor;
        }

        if (healthLabel != null)
        {
            healthLabel.text =
                Mathf.CeilToInt(current) + " / " +
                Mathf.CeilToInt(maximum);
        }
    }
}

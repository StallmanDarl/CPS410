using UnityEngine;
using System.Collections;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnDelay = 1f;
    [Tooltip("If on, dying shows the Game Over screen. If off, the player respawns at the start.")]
    [SerializeField] private bool gameOverOnDeath = true;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private DamageOverlayUI damageOverlay;

    private float currentHealth;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool respawning;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0f;
    public CameraShake cameraShake;
    public float shakeDuration = 0.2f;
    public float shakeMagnitude = 0.15f;

    private void Awake()
    {
        currentHealth = maxHealth;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        UpdateHealthUI();
    }

    public void TakeDamage(float damage)
    {
        if (IsDead || respawning || damage <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        StartCoroutine(cameraShake.Shake(shakeDuration, shakeMagnitude));
        UpdateHealthUI();

        Debug.Log("Player Health: " + currentHealth);

        if (damageOverlay != null)
        {
            damageOverlay.Flash();
        }

        if (IsDead)
        {
            if (gameOverOnDeath && GameManager.Instance != null)
                GameManager.Instance.Lose();
            else
                StartCoroutine(RespawnPlayer());
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(
            maxHealth, 
            currentHealth + amount
        );

        UpdateHealthUI();

        Debug.Log("Player Health: " + currentHealth);
    }

    private IEnumerator RespawnPlayer()
    {
        respawning = true;

        yield return new WaitForSeconds(respawnDelay);

        CharacterController controller =
            GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        transform.SetPositionAndRotation(
            spawnPosition,
            spawnRotation
        );

        if (controller != null)
            controller.enabled = true;

        currentHealth = maxHealth;
        UpdateHealthUI();
        respawning = false;

        Debug.Log("Player respawned.");
    }

    private void UpdateHealthUI()
    {
        if (healthText != null)
        {
            healthText.text =
                "Health: " + Mathf.CeilToInt(currentHealth) +
                " / " + Mathf.CeilToInt(maxHealth);
        }
    }
}
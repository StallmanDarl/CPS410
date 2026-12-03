using Unity.Netcode;
using UnityEngine;
using System.Collections;
using TMPro;
using System.Diagnostics;


public class PlayerHealth : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnDelay = 1f;
    [Tooltip("If on, dying shows the Game Over screen. If off, the player respawns at the start.")]
    [SerializeField] private bool gameOverOnDeath = true;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private DamageOverlayUI damageOverlay;

    // Use a NetworkVariable so health is synchronized across clients and server
    private NetworkVariable<float> currentHealth = new NetworkVariable<float>(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool respawning;

    public float CurrentHealth => currentHealth.Value;
    public float MaxHealth => maxHealth;
    public bool IsDead => currentHealth.Value <= 0f;

    public CameraShake cameraShake;
    public float shakeDuration = 0.2f;
    public float shakeMagnitude = 0.15f;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Server initializes the health value
        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }

        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        // Subscribe to changes so UI updates automatically for everyone
        currentHealth.OnValueChanged += OnHealthChanged;
        UpdateHealthUI(currentHealth.Value);
    }

    public override void OnNetworkDespawn()
    {
        currentHealth.OnValueChanged -= OnHealthChanged;
        base.OnNetworkDespawn();
    }

    private void OnHealthChanged(float oldVal, float newVal)
    {
        UpdateHealthUI(newVal);
    }

    public void TakeDamage(float damage)
    {
        if (!IsServer) return;

        if (IsDead || respawning || damage <= 0f)
            return;

        currentHealth.Value = Mathf.Max(0f, currentHealth.Value - damage);
        TriggerDamageEffectsClientRpc();

        UnityEngine.Debug.Log("Player Health: " + currentHealth.Value);

        if (IsDead)
        {
            if (gameOverOnDeath && GameManager.Instance != null)
            {
                HandleGameOverClientRpc();
            }
            else
            {
                StartCoroutine(RespawnPlayerRoutine());
            }
        }
    }

    [ClientRpc]
    private void TriggerDamageEffectsClientRpc()
    {
        if (!IsOwner) return;

        if (cameraShake != null)
            StartCoroutine(cameraShake.Shake(shakeDuration, shakeMagnitude));

        if (damageOverlay != null)
            damageOverlay.Flash();
    }

    [ClientRpc]
    private void HandleGameOverClientRpc()
    {
        if (!IsOwner) return;

        if (GameManager.Instance != null)
            GameManager.Instance.Lose();
    }
    public void Heal(float amount)
    {
        if (!IsServer) return;

        if (IsDead || amount <= 0f)
            return;

        currentHealth.Value = Mathf.Min(maxHealth, currentHealth.Value + amount);
        UnityEngine.Debug.Log("Player Health: " + currentHealth.Value);
    }

    private IEnumerator RespawnPlayerRoutine()
    {
        respawning = true;

        yield return new WaitForSeconds(respawnDelay);

        // Request server to reset position and health
        PerformRespawnClientRpc();

        respawning = false;
        UnityEngine.Debug.Log("Player respawned.");
    }

    [ClientRpc]
    private void PerformRespawnClientRpc()
    {
        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }

        if (!IsOwner) return;

        CharacterController controller = GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        transform.SetPositionAndRotation(spawnPosition, spawnRotation);

        if (controller != null)
            controller.enabled = true;
    }

    private void UpdateHealthUI(float healthValue)
    {
        if (!IsOwner) return;

        if (healthText != null)
        {
            healthText.text = "Health: " + Mathf.CeilToInt(healthValue) + " / " + Mathf.CeilToInt(maxHealth);
        }
    }
}
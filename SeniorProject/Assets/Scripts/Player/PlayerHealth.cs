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
        // Only the server should process damage calculations
        if (!IsServer) return;

        if (IsDead || respawning || damage <= 0f)
            return;

        currentHealth.Value = Mathf.Max(0f, currentHealth.Value - damage);

        // Trigger effects locally via ClientRpc or RPCs if needed
        TriggerDamageEffectsClientRpc();

        UnityEngine.Debug.Log("Player Health: " + currentHealth.Value);

        if (currentHealth.Value <= 0f)
        {
            StartCoroutine(RespawnPlayerRoutine());
        }
    }

    [ClientRpc]
    private void TriggerDamageEffectsClientRpc()
    {
        // Only trigger visual feedback/shake on the local owner's screen
        if (IsOwner)
        {
            if (cameraShake != null)
                StartCoroutine(cameraShake.Shake(shakeDuration, shakeMagnitude));

            if (damageOverlay != null)
                damageOverlay.Flash();
        }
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
        CharacterController controller = GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        transform.SetPositionAndRotation(spawnPosition, spawnRotation);

        if (controller != null)
            controller.enabled = true;

        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }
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
using System.Diagnostics;
using Unity.Netcode;
using UnityEngine;

public class EnemyHealth : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;

    private NetworkVariable<int> currentHealth = new NetworkVariable<int>(
        100,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private bool isDead;
    private EnemyRespawner respawner;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            currentHealth.Value = maxHealth;
            isDead = false;
        }
    }

    public void SetRespawner(EnemyRespawner owner)
    {
        respawner = owner;
    }

    public void TakeDamage(int damage)
    {
        if (!IsServer)
            return;

        if (isDead || damage <= 0)
            return;

        currentHealth.Value = Mathf.Max(0, currentHealth.Value - damage);

        UnityEngine.Debug.Log(
            "Enemy took " + damage +
            " damage. Health: " + currentHealth.Value
        );

        if (currentHealth.Value <= 0)
            Die();
    }

    private void Die()
    {
        if (!IsServer || isDead)
            return;

        isDead = true;

        if (GameManager.Instance != null)
            GameManager.Instance.AddKnowledge(5);

        if (respawner != null)
            respawner.NotifyEnemyDefeated(gameObject);

        NetworkObject netObj = GetComponent<NetworkObject>();
        if (netObj != null && netObj.IsSpawned)
        {
            netObj.Despawn(true);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public int GetCurrentHealth()
    {
        return currentHealth.Value;
    }

    public int GetMaxHealth()
    {
        return maxHealth;
    }

    public bool IsDead()
    {
        return isDead;
    }
}
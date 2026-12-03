using System.Diagnostics;
using Unity.Netcode;
using UnityEngine;

public class EnemyCombat : NetworkBehaviour
{
    [Header("Combat")]
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 1.5f;

    private float nextAttackTime = 0f;

    private void Update()
    {
        if (!IsServer)
            return;

        Transform closestPlayer = FindClosestPlayer();
        if (closestPlayer == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, closestPlayer.position);

        if (distanceToPlayer <= attackRange)
        {
            Attack(closestPlayer);
        }
    }

    private void Attack(Transform targetPlayer)
    {
        if (Time.time < nextAttackTime)
            return;

        PlayerHealth playerHealth = targetPlayer.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = targetPlayer.GetComponentInChildren<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
            UnityEngine.Debug.Log($"Enemy attacked {targetPlayer.name} for {attackDamage} damage.");
        }

        nextAttackTime = Time.time + attackCooldown;
    }

    private Transform FindClosestPlayer()
    {
        Transform closest = null;
        float bestDistSqr = float.MaxValue;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;

                Transform candidate = client.PlayerObject.transform;
                float distSqr = (candidate.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    closest = candidate;
                }
            }
        }

        if (closest == null && (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening))
        {
            GameObject[] taggedPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (GameObject obj in taggedPlayers)
            {
                if (obj == null) continue;
                float distSqr = (obj.transform.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    closest = obj.transform;
                }
            }
        }

        return closest;
    }
}
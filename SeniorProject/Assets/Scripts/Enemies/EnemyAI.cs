using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : NetworkBehaviour
{
    [Header("Targeting")]
    [SerializeField] private float retargetInterval = 0.25f;
    [SerializeField] private float maxDetectionRange = 50f;

    public NavMeshAgent agent;

    private Transform currentTarget;
    private float retargetTimer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer && agent != null)
        {
            agent.enabled = false;
        }
    }

    private void Update()
    {
        if (!IsServer)
            return;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        retargetTimer -= Time.deltaTime;
        if (retargetTimer <= 0f)
        {
            retargetTimer = retargetInterval;
            currentTarget = FindClosestPlayer();
        }

        if (currentTarget != null)
        {
            agent.SetDestination(currentTarget.position);
        }
    }

    private Transform FindClosestPlayer()
    {
        Transform closest = null;
        float bestDistSqr = float.IsPositiveInfinity(maxDetectionRange)
            ? float.MaxValue
            : maxDetectionRange * maxDetectionRange;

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
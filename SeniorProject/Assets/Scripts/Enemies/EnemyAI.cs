using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    private Transform player;

    public NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
        else
        {
            Debug.LogWarning(
                "EnemyAI: No GameObject tagged Player was found."
            );
        }
    }

    private void Update()
    {
        if (player == null || agent == null)
            return;

        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        agent.SetDestination(player.position);
    }
}
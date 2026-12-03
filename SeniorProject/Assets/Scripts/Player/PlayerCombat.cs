using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerCombat : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private QuestionUI questionUI;

    [Header("Attack")]
    [SerializeField] private float attackRange = 3f;
    [SerializeField] private int attackDamage = 25;

    private PlayerInputHandler inputHandler;

    private void Awake()
    {
        inputHandler = GetComponent<PlayerInputHandler>();
    }

    private void Update()
    {
        if (!IsOwner)
            return;

        if (GameManager.IsGameplayBlocked || (questionUI != null && questionUI.IsOpen))
        {
            inputHandler.ClearOneFrameInputs();
            return;
        }

        if (!inputHandler.AttackPressed)
            return;

        Attack();
        inputHandler.ClearOneFrameInputs();
    }

    private void Attack()
    {
        if (playerCamera == null)
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(ray, out RaycastHit hit, attackRange))
        {
            EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                NetworkObject enemyNetObj = enemy.GetComponent<NetworkObject>();
                if (IsServer)
                {
                    enemy.TakeDamage(attackDamage);
                }
                else if (enemyNetObj != null)
                {
                    RequestEnemyDamageServerRpc(enemyNetObj.NetworkObjectId, attackDamage);
                }
            }
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestEnemyDamageServerRpc(ulong enemyNetworkObjectId, int damage)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(enemyNetworkObjectId, out NetworkObject enemyObj))
            return;

        EnemyHealth enemy = enemyObj.GetComponent<EnemyHealth>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }
    }
}
using UnityEngine;
using Unity.Netcode;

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
        if (!IsOwner || !PlayerStateController.GameHasStarted)
            return;

        if (questionUI != null && questionUI.IsOpen)
            return;

        if (!inputHandler.AttackPressed)
            return;

        SubmitAttackServerRpc();
    }

    [ServerRpc]
    private void SubmitAttackServerRpc()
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
                enemy.TakeDamage(attackDamage);
            }
        }
    }
}
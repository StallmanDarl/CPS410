using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Unity.Netcode; // Required for NetworkBehaviour

public class PlayerInteraction : NetworkBehaviour // Changed from MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private QuestionUI questionUI;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 3f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private IInteractable currentInteractable;
    private MonoBehaviour currentInteractableBehaviour;

    private void Start()
    {
        if (playerTransform == null)
            playerTransform = transform;

        HidePrompt();
    }

    private void Update()
    {
        // CRITICAL: If this player object doesn't belong to us, OR if the game hasn't started yet, do nothing!
        if (!IsOwner || !PlayerStateController.GameHasStarted)
        {
            HidePrompt();
            return;
        }

        if (questionUI != null && questionUI.IsOpen)
        {
            currentInteractable = null;
            currentInteractableBehaviour = null;
            HidePrompt();
            return;
        }

        FindNearbyInteractable();

        if (currentInteractable != null &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentInteractable.Interact();
        }
    }

    private void FindNearbyInteractable()
    {
        currentInteractable = null;
        currentInteractableBehaviour = null;

        if (playerTransform == null)
        {
            HidePrompt();
            return;
        }

        Collider[] nearbyColliders = Physics.OverlapSphere(
            playerTransform.position,
            interactionRange,
            interactionLayers,
            QueryTriggerInteraction.Collide
        );

        float closestDistance = float.MaxValue;

        foreach (Collider nearbyCollider in nearbyColliders)
        {
            MonoBehaviour[] components =
                nearbyCollider.GetComponentsInParent<MonoBehaviour>();

            foreach (MonoBehaviour component in components)
            {
                if (component is not IInteractable interactable)
                    continue;

                float distance = Vector3.Distance(
                    playerTransform.position,
                    nearbyCollider.ClosestPoint(playerTransform.position)
                );

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    currentInteractable = interactable;
                    currentInteractableBehaviour = component;
                }
            }
        }

        if (currentInteractable != null)
            ShowPrompt(currentInteractable.InteractionPrompt);
        else
            HidePrompt();
    }

    private void ShowPrompt(string message)
    {
        if (promptText == null || promptPanel == null)
            return;

        promptText.text = message;
        promptPanel.SetActive(true);
        promptText.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptText != null)
            promptText.gameObject.SetActive(false);
        if (promptPanel != null)
            promptPanel.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Transform target = playerTransform != null
            ? playerTransform
            : transform;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(target.position, interactionRange);
    }
}

using UnityEngine;

namespace ArchivesBeneath
{
    public interface IArchivesInteractable
    {
        string GetPrompt();
        void Interact(ArchivesPlayer player);
    }

    [RequireComponent(typeof(ArchivesPlayerInput))]
    public class ArchivesInteraction : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float interactionDistance = 4f;
        [SerializeField] private LayerMask interactionLayers = ~0;

        private ArchivesPlayerInput playerInput;
        private IArchivesInteractable currentTarget;

        public IArchivesInteractable CurrentTarget => currentTarget;

        private void Awake()
        {
            playerInput = GetComponent<ArchivesPlayerInput>();
        }

        private void Update()
        {
            FindTarget();

            if (currentTarget != null && playerInput.InteractPressed)
            {
                ArchivesPlayer player = GetComponent<ArchivesPlayer>();
                currentTarget.Interact(player);
            }
        }

        private void FindTarget()
        {
            currentTarget = null;

            if (playerCamera == null)
                return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

            if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactionDistance,
                interactionLayers,
                QueryTriggerInteraction.Collide))
                return;

            MonoBehaviour[] components =
                hit.collider.GetComponentsInParent<MonoBehaviour>();

            foreach (MonoBehaviour component in components)
            {
                if (component is IArchivesInteractable interactable)
                {
                    currentTarget = interactable;
                    return;
                }
            }
        }

        private void OnGUI()
        {
            if (currentTarget == null)
                return;

            string prompt = currentTarget.GetPrompt();

            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.fontSize = 18;
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.textColor = Color.white;

            GUI.Box(
                new Rect(Screen.width / 2f - 160f, Screen.height - 100f, 320f, 45f),
                prompt,
                style
            );
        }

        public void SetCamera(Camera cameraReference)
        {
            playerCamera = cameraReference;
        }
    }
}


using UnityEngine;
using ArchivesBeneath.Layout;

namespace ArchivesBeneath
{
    [RequireComponent(typeof(LayoutConnection))]
    public class ArchivesPortalInteractable : MonoBehaviour, IArchivesInteractable
    {
        private LayoutConnection connection;
        private LayoutRoom destination;

        private void Awake()
        {
            connection = GetComponent<LayoutConnection>();
        }

        public string GetPrompt()
        {
            return "E - Enter " + connection.subject + " Dungeon";
        }

        public void Interact(ArchivesPlayer player)
        {
            if (player == null)
                return;

            destination = FindDestination();

            if (destination == null)
            {
                Debug.LogWarning(
                    "[Archives] No destination room found for " +
                    connection.subject
                );
                return;
            }

            Vector3 targetPosition =
                destination.transform.TransformPoint(destination.localCenter);

            CharacterController controller =
                player.GetComponent<CharacterController>();

            if (controller != null)
                controller.enabled = false;

            player.transform.SetPositionAndRotation(
                targetPosition + Vector3.up * 1.2f,
                destination.transform.rotation
            );

            if (controller != null)
                controller.enabled = true;
        }

        private LayoutRoom FindDestination()
        {
            LayoutRoom[] rooms =
                FindObjectsByType<LayoutRoom>(FindObjectsSortMode.None);

            foreach (LayoutRoom room in rooms)
            {
                if (room.kind == RoomKind.DungeonChamber &&
                    room.subject == connection.subject)
                {
                    return room;
                }
            }

            return null;
        }
    }
}

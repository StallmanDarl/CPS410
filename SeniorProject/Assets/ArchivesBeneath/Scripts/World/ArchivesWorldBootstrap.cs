
using UnityEngine;
using ArchivesBeneath.Layout;

namespace ArchivesBeneath
{
    public class ArchivesWorldBootstrap : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private bool spawnPlayerOnStart = true;

        [Header("Interaction Markers")]
        [SerializeField] private float markerColliderRadius = 1.5f;

        private void Start()
        {
            DisableDebugWalkers();

            if (spawnPlayerOnStart)
                SpawnPlayer();

            SetupInteractionMarkers();
            SetupDoors();
            SetupPortals();
        }

        private void DisableDebugWalkers()
        {
            LayoutDebugWalker[] walkers =
                FindObjectsByType<LayoutDebugWalker>(FindObjectsSortMode.None);

            foreach (LayoutDebugWalker walker in walkers)
                walker.enabled = false;
        }

        private void SpawnPlayer()
        {
            if (playerPrefab == null)
            {
                Debug.LogError("ArchivesWorldBootstrap: Player prefab is not assigned.");
                return;
            }

            LayoutSpawn[] spawns =
                FindObjectsByType<LayoutSpawn>(FindObjectsSortMode.None);

            LayoutSpawn playerSpawn = null;

            foreach (LayoutSpawn spawn in spawns)
            {
                if (spawn.kind == SpawnKind.Player)
                {
                    playerSpawn = spawn;
                    break;
                }
            }

            if (playerSpawn == null)
            {
                Debug.LogError("No LayoutSpawn with kind Player was found.");
                return;
            }

            Instantiate(
                playerPrefab,
                playerSpawn.transform.position,
                playerSpawn.transform.rotation
            );
        }

        private void SetupInteractionMarkers()
        {
            LayoutInteraction[] markers =
                FindObjectsByType<LayoutInteraction>(FindObjectsSortMode.None);

            foreach (LayoutInteraction marker in markers)
            {
                if (marker.GetComponent<ArchivesMarkerInteractable>() == null)
                    marker.gameObject.AddComponent<ArchivesMarkerInteractable>();

                SphereCollider trigger =
                    marker.GetComponent<SphereCollider>();

                if (trigger == null)
                    trigger = marker.gameObject.AddComponent<SphereCollider>();

                trigger.isTrigger = true;
                trigger.radius = markerColliderRadius;
            }
        }

        private void SetupDoors()
        {
            LayoutDoorMount[] mounts =
                FindObjectsByType<LayoutDoorMount>(FindObjectsSortMode.None);

            foreach (LayoutDoorMount mount in mounts)
            {
                if (mount.GetComponent<ArchivesDoorInteractable>() == null)
                    mount.gameObject.AddComponent<ArchivesDoorInteractable>();

                if (mount.GetComponent<Collider>() == null)
                {
                    BoxCollider collider = mount.gameObject.AddComponent<BoxCollider>();
                    collider.isTrigger = true;
                    collider.center = new Vector3(0f, 2f, 0f);
                    collider.size = new Vector3(5f, 4f, 2f);
                }
            }
        }

        private void SetupPortals()
        {
            LayoutConnection[] connections =
                FindObjectsByType<LayoutConnection>(FindObjectsSortMode.None);

            foreach (LayoutConnection connection in connections)
            {
                if (connection.kind != ConnectionKind.DungeonPortal)
                    continue;

                if (connection.GetComponent<ArchivesPortalInteractable>() == null)
                    connection.gameObject.AddComponent<ArchivesPortalInteractable>();

                if (connection.GetComponent<Collider>() == null)
                {
                    SphereCollider collider =
                        connection.gameObject.AddComponent<SphereCollider>();

                    collider.isTrigger = true;
                    collider.radius = 3f;
                }
            }
        }
    }
}

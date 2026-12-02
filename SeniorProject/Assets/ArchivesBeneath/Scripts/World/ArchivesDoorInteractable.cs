
using UnityEngine;
using ArchivesBeneath.Layout;

namespace ArchivesBeneath
{
    [RequireComponent(typeof(LayoutDoorMount))]
    public class ArchivesDoorInteractable : MonoBehaviour, IArchivesInteractable
    {
        [Header("Requirements")]
        [SerializeField] private int requiredKnowledge = 10;
        [SerializeField] private string requiredKey = "ArchiveKey";

        [Header("Door Animation")]
        [SerializeField] private float openAngle = 90f;
        [SerializeField] private float animationSpeed = 3f;

        private LayoutDoorMount mount;
        private bool unlocked;
        private bool open;
        private Quaternion[] closedRotations;
        private Quaternion[] openRotations;

        private void Awake()
        {
            mount = GetComponent<LayoutDoorMount>();

            if (mount.leaves == null || mount.leaves.Length == 0)
                return;

            closedRotations = new Quaternion[mount.leaves.Length];
            openRotations = new Quaternion[mount.leaves.Length];

            for (int i = 0; i < mount.leaves.Length; i++)
            {
                Transform leaf = mount.leaves[i];

                if (leaf == null)
                    continue;

                closedRotations[i] = leaf.localRotation;

                float direction = i == 0 ? -1f : 1f;

                openRotations[i] = closedRotations[i] *
                    Quaternion.Euler(0f, openAngle * direction, 0f);
            }

            unlocked = mount.kind == ConnectionKind.OpenArch;
            UpdateIndicator();
        }

        private void Update()
        {
            if (mount.leaves == null)
                return;

            Quaternion[] target = open ? openRotations : closedRotations;

            for (int i = 0; i < mount.leaves.Length; i++)
            {
                if (mount.leaves[i] == null || target == null)
                    continue;

                mount.leaves[i].localRotation = Quaternion.Slerp(
                    mount.leaves[i].localRotation,
                    target[i],
                    Time.deltaTime * animationSpeed
                );
            }
        }

        public string GetPrompt()
        {
            if (open)
                return "E - Close Door";

            if (unlocked)
                return "E - Open Door";

            switch (mount.kind)
            {
                case ConnectionKind.KeyDoor:
                    return "Locked - Requires " + requiredKey;

                case ConnectionKind.KnowledgeDoor:
                    return "Locked - Requires " + requiredKnowledge +
                        " " + mount.subject + " knowledge";

                case ConnectionKind.KeyAndKnowledgeDoor:
                    return "Locked - Requires key and subject knowledge";

                case ConnectionKind.SealedStairwell:
                    return "The stairwell is sealed";

                default:
                    return "E - Open Door";
            }
        }

        public void Interact(ArchivesPlayer player)
        {
            if (player == null)
                return;

            if (open)
            {
                open = false;
                return;
            }

            if (!unlocked && !CheckRequirements(player))
            {
                Debug.Log("[Archives] " + GetPrompt());
                return;
            }

            unlocked = true;
            open = true;
            UpdateIndicator();
        }

        private bool CheckRequirements(ArchivesPlayer player)
        {
            switch (mount.kind)
            {
                case ConnectionKind.OpenArch:
                    return true;

                case ConnectionKind.KeyDoor:
                    return player.HasItem(requiredKey);

                case ConnectionKind.KnowledgeDoor:
                    return player.GetKnowledge(mount.subject) >= requiredKnowledge;

                case ConnectionKind.KeyAndKnowledgeDoor:
                    return player.HasItem(requiredKey) &&
                        player.GetKnowledge(mount.subject) >= requiredKnowledge;

                case ConnectionKind.SealedStairwell:
                    return false;

                default:
                    return false;
            }
        }

        private void UpdateIndicator()
        {
            if (mount.lockIndicator == null)
                return;

            mount.lockIndicator.material.color =
                unlocked ? Color.green : Color.red;
        }
    }
}

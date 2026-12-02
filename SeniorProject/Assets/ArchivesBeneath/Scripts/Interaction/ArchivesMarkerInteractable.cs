
using UnityEngine;
using ArchivesBeneath.Layout;

namespace ArchivesBeneath
{
    [RequireComponent(typeof(LayoutInteraction))]
    public class ArchivesMarkerInteractable : MonoBehaviour, IArchivesInteractable
    {
        [Header("Rewards")]
        [SerializeField] private int knowledgeReward = 2;
        [SerializeField] private int currencyReward = 5;

        [Header("Collection")]
        [SerializeField] private string itemId;

        private LayoutInteraction marker;
        private bool used;
        private string message;

        private void Awake()
        {
            marker = GetComponent<LayoutInteraction>();

            if (string.IsNullOrWhiteSpace(itemId))
                itemId = marker.kind + "_" + marker.subject + "_" + gameObject.GetEntityId();
        }

        public string GetPrompt()
        {
            if (used)
                return "Already used";

            switch (marker.kind)
            {
                case InteractionKind.KnowledgeRepository:
                    return "E - Consult the Knowledge Repository";

                case InteractionKind.UpgradeStation:
                    return "E - Use the Upgrade Station";

                case InteractionKind.ObjectiveBoard:
                    return "E - View Objectives";

                case InteractionKind.SubjectStation:
                    return "E - Study " + marker.subject;

                case InteractionKind.ResearchNotes:
                    return "E - Collect Research Notes";

                case InteractionKind.QuestionStation:
                    return "E - Answer a Question";

                case InteractionKind.Collectible:
                    return "E - Collect Item";

                case InteractionKind.Reward:
                    return "E - Claim Reward";

                case InteractionKind.Objective:
                    return "E - Inspect Objective";

                case InteractionKind.PuzzleSwitch:
                    return "E - Activate Switch";

                case InteractionKind.PressurePlate:
                    return "E - Activate Pressure Plate";

                case InteractionKind.MovablePuzzleBlock:
                    return "E - Move Puzzle Block";

                case InteractionKind.SynthesisCore:
                    return "E - Interact with the Synthesis Core";

                case InteractionKind.ReadableTablet:
                    return "E - Read Tablet";

                case InteractionKind.DisplayPedestal:
                    return "E - Inspect Display";

                case InteractionKind.ReturnLift:
                    return "E - Use Return Lift";

                case InteractionKind.GuardianArenaCenter:
                    return "E - Begin Guardian Trial";

                default:
                    return "E - Interact";
            }
        }

        public void Interact(ArchivesPlayer player)
        {
            if (player == null || used)
                return;

            switch (marker.kind)
            {
                case InteractionKind.KnowledgeRepository:
                    message = "The repository records your subject knowledge.";
                    break;

                case InteractionKind.UpgradeStation:
                    if (player.SpendCurrency(10))
                        message = "Upgrade purchased. (Starter implementation)";
                    else
                        message = "You need 10 currency to purchase an upgrade.";
                    break;

                case InteractionKind.ObjectiveBoard:
                    message = "Explore the subject wings and complete their objectives.";
                    break;

                case InteractionKind.SubjectStation:
                    player.AddKnowledge(marker.subject, knowledgeReward);
                    message = marker.subject + " knowledge increased by " + knowledgeReward + ".";
                    break;

                case InteractionKind.ResearchNotes:
                case InteractionKind.Collectible:
                case InteractionKind.Reward:
                    if (player.CollectItem(itemId))
                    {
                        player.AddCurrency(currencyReward);
                        message = "Collected! +" + currencyReward + " currency.";
                        used = true;
                    }
                    else
                    {
                        message = "You have already collected this.";
                    }
                    break;

                case InteractionKind.QuestionStation:
                    player.AddKnowledge(marker.subject, knowledgeReward);
                    player.AddCurrency(currencyReward);
                    message = "Question station completed. +" +
                        knowledgeReward + " knowledge and +" +
                        currencyReward + " currency.";
                    used = true;
                    break;

                case InteractionKind.Objective:
                    message = "Objective inspected. Complete the associated challenge to progress.";
                    break;

                case InteractionKind.PuzzleSwitch:
                case InteractionKind.PressurePlate:
                    used = true;
                    message = "Mechanism activated.";
                    break;

                case InteractionKind.MovablePuzzleBlock:
                    transform.position += transform.forward * 1.5f;
                    message = "The block moved.";
                    break;

                case InteractionKind.SynthesisCore:
                    message = "The Synthesis Core is ready for its restoration sequence.";
                    break;

                case InteractionKind.ReadableTablet:
                    message = "The tablet contains an archived record.";
                    break;

                case InteractionKind.DisplayPedestal:
                    message = "An artifact from the archive.";
                    break;

                case InteractionKind.ReturnLift:
                    message = "Return lift activated.";
                    break;

                case InteractionKind.GuardianArenaCenter:
                    message = "The guardian trial is ready to begin.";
                    break;

                default:
                    message = "There is nothing to do here yet.";
                    break;
            }

            Debug.Log("[Archives] " + message);
        }
    }
}

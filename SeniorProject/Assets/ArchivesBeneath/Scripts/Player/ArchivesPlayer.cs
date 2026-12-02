
using System;
using System.Collections.Generic;
using UnityEngine;
using ArchivesBeneath.Layout;

namespace ArchivesBeneath
{
    public class ArchivesPlayer : MonoBehaviour
    {
        [Header("Spendable Currency")]
        [SerializeField] private int currency;

        [Header("Subject Knowledge")]
        [SerializeField] private int mathematicsKnowledge;
        [SerializeField] private int scienceKnowledge;
        [SerializeField] private int historyKnowledge;
        [SerializeField] private int englishKnowledge;

        private readonly HashSet<string> collectedItems = new HashSet<string>();

        public int Currency => currency;

        public event Action ProgressionChanged;

        public int GetKnowledge(SubjectArea subject)
        {
            switch (subject)
            {
                case SubjectArea.Mathematics: return mathematicsKnowledge;
                case SubjectArea.Science: return scienceKnowledge;
                case SubjectArea.History: return historyKnowledge;
                case SubjectArea.English: return englishKnowledge;
                default: return 0;
            }
        }

        public void AddKnowledge(SubjectArea subject, int amount)
        {
            if (amount <= 0)
                return;

            switch (subject)
            {
                case SubjectArea.Mathematics:
                    mathematicsKnowledge += amount;
                    break;

                case SubjectArea.Science:
                    scienceKnowledge += amount;
                    break;

                case SubjectArea.History:
                    historyKnowledge += amount;
                    break;

                case SubjectArea.English:
                    englishKnowledge += amount;
                    break;
            }

            ProgressionChanged?.Invoke();
        }

        public void AddCurrency(int amount)
        {
            if (amount <= 0)
                return;

            currency += amount;
            ProgressionChanged?.Invoke();
        }

        public bool SpendCurrency(int amount)
        {
            if (amount < 0 || currency < amount)
                return false;

            currency -= amount;
            ProgressionChanged?.Invoke();
            return true;
        }

        public bool HasItem(string itemId)
        {
            return collectedItems.Contains(itemId);
        }

        public bool CollectItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return false;

            bool added = collectedItems.Add(itemId);

            if (added)
                ProgressionChanged?.Invoke();

            return added;
        }
    }
}

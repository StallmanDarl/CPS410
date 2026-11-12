using System;
using UnityEngine;
using TMPro;

/// <summary>
/// Central game state for The Archives Beneath.
/// API used by other scripts (QuestionPedestal, EnemyHealth):
///   - GameManager.Instance
///   - Knowledge (read)
///   - AddKnowledge(int amount)
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TMP_Text knowledgeText;

    [Header("Progression")]
    [SerializeField, Min(0)] private int startingKnowledge = 0;

    [Header("Persistence (optional)")]
    [SerializeField] private bool saveProgress = false;
    [SerializeField] private string saveKey = "ArchivesBeneath_Knowledge";

    [Header("Options")]
    [SerializeField] private bool persistAcrossScenes = false;

    /// <summary>Total accumulated Knowledge. Used for target-grade selection and rewards.</summary>
    public int Knowledge { get; private set; }

    /// <summary>Raised whenever Knowledge changes. Argument is the new total.</summary>
    public event Action<int> OnKnowledgeChanged;

    private void Awake()
    {
        // Singleton: keep the first instance, destroy duplicates.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (persistAcrossScenes)
        {
            // DontDestroyOnLoad only works on root objects.
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        Knowledge = saveProgress ? PlayerPrefs.GetInt(saveKey, startingKnowledge) : startingKnowledge;
        UpdateKnowledgeUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Adds Knowledge (correct answers, enemy kills). Zero or negative amounts are ignored.</summary>
    public void AddKnowledge(int amount)
    {
        if (amount <= 0)
            return;

        // Guard against int overflow.
        Knowledge = (int)Math.Min((long)Knowledge + amount, int.MaxValue);
        NotifyChanged();

        if (saveProgress) Save();
    }

    /// <summary>Resets Knowledge to the starting value (testing / new game).</summary>
    public void ResetProgress()
    {
        Knowledge = startingKnowledge;
        NotifyChanged();

        if (saveProgress)
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }
    }

    private void NotifyChanged()
    {
        UpdateKnowledgeUI();
        OnKnowledgeChanged?.Invoke(Knowledge);
    }

    private void UpdateKnowledgeUI()
    {
        if (knowledgeText != null)
            knowledgeText.text = Knowledge.ToString();
    }

    private void Save()
    {
        PlayerPrefs.SetInt(saveKey, Knowledge);
        PlayerPrefs.Save();
    }
}

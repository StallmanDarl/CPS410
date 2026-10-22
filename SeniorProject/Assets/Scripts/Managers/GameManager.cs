using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TMP_Text knowledgeText;

    public int Knowledge { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        UpdateKnowledgeUI();
    }

    public void AddKnowledge(int amount)
    {
        if (amount <= 0)
            return;

        Knowledge += amount;
        UpdateKnowledgeUI();
    }

    private void UpdateKnowledgeUI()
    {
        if (knowledgeText != null)
            knowledgeText.text = Knowledge.ToString();
    }
}
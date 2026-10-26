using UnityEngine;

public enum PedestalQuestionMode
{
    FixedSubject,       // Random question from the chosen subject at the player's target grade
    RandomSubject,      // Random subject and question at the player's target grade
    SpecificQuestion    // Exact question ID; ignores adaptive grade selection
}

public class QuestionPedestal : MonoBehaviour, IInteractable
{
    [Header("Question System")]
    [SerializeField] private QuestionBank questionBank;
    [SerializeField] private QuestionUI questionUI;

    [Header("Question Selection")]
    [SerializeField] private PedestalQuestionMode selectionMode =
        PedestalQuestionMode.FixedSubject;

    [SerializeField] private QuestionSubject fixedSubject = QuestionSubject.Mathematics;

    [Tooltip("Used only when Selection Mode is Specific Question, e.g. MATH-01.")]
    [SerializeField] private string specificQuestionId = "MATH-01";

    [Header("Reward")]
    [Min(0)]
    [SerializeField] private int knowledgeReward = 10;

    public string InteractionPrompt
    {
        get
        {
            switch (selectionMode)
            {
                case PedestalQuestionMode.RandomSubject:
                    return "Study the Knowledge Pedestal";
                case PedestalQuestionMode.SpecificQuestion:
                    return "Answer the stored question";
                default:
                    return $"Study the {fixedSubject} pedestal";
            }
        }
    }

    private void Awake()
    {
        if (questionBank == null)
            questionBank = FindAnyObjectByType<QuestionBank>();

        if (questionUI == null)
            questionUI = FindAnyObjectByType<QuestionUI>();
    }

    public void Interact()
    {
        if (questionUI == null || questionBank == null)
        {
            Debug.LogError("QuestionPedestal needs QuestionBank and QuestionUI references.", this);
            return;
        }

        if (questionUI.IsOpen)
            return;

        int knowledge = GameManager.Instance != null
            ? GameManager.Instance.Knowledge
            : 0;

        QuestionData selectedQuestion = null;

        switch (selectionMode)
        {
            case PedestalQuestionMode.FixedSubject:
                selectedQuestion = questionBank.GetQuestionForSubject(fixedSubject, knowledge);
                break;

            case PedestalQuestionMode.RandomSubject:
                selectedQuestion = questionBank.GetRandomQuestion(knowledge);
                break;

            case PedestalQuestionMode.SpecificQuestion:
                selectedQuestion = questionBank.GetSpecificQuestion(specificQuestionId);
                break;
        }

        if (selectedQuestion == null)
        {
            Debug.LogWarning("QuestionPedestal could not find a suitable question.", this);
            return;
        }

        questionUI.ShowQuestion(selectedQuestion, correct =>
        {
            if (correct && GameManager.Instance != null)
                GameManager.Instance.AddKnowledge(knowledgeReward);
        });
    }
}

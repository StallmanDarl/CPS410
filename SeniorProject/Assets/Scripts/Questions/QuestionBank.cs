using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads the four subject JSON files and selects questions based on the player's
/// accumulated Knowledge. Assign the JSON files to the TextAsset fields in Inspector.
/// </summary>
public class QuestionBank : MonoBehaviour
{
    [Header("Subject datasets (JSON TextAssets)")]
    [SerializeField] private TextAsset mathematicsDataset;
    [SerializeField] private TextAsset englishDataset;
    [SerializeField] private TextAsset scienceDataset;
    [SerializeField] private TextAsset historyDataset;

    [Header("Progression")]
    [Tooltip("Every this many Knowledge points advances the target grade by one. 0 = Kindergarten.")]
    [Min(1)]
    [SerializeField] private int knowledgePerGrade = 100;

    private readonly Dictionary<string, List<QuestionData>> questionsBySubject =
        new Dictionary<string, List<QuestionData>>();

    private readonly List<QuestionData> allQuestions = new List<QuestionData>();

    public int QuestionCount => allQuestions.Count;

    private void Awake()
    {
        LoadDataset(mathematicsDataset, "Mathematics");
        LoadDataset(englishDataset, "English");
        LoadDataset(scienceDataset, "Science");
        LoadDataset(historyDataset, "History");

        Debug.Log($"QuestionBank loaded {allQuestions.Count} questions.");
    }

    private void LoadDataset(TextAsset jsonAsset, string expectedSubject)
    {
        if (jsonAsset == null)
        {
            Debug.LogWarning($"QuestionBank: No JSON file assigned for {expectedSubject}.", this);
            return;
        }

        QuestionDataCollection collection;
        try
        {
            collection = JsonUtility.FromJson<QuestionDataCollection>(jsonAsset.text);
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"QuestionBank: Could not parse {jsonAsset.name}: {exception.Message}", this);
            return;
        }

        if (collection == null || collection.questions == null)
        {
            Debug.LogError($"QuestionBank: {jsonAsset.name} must contain a top-level 'questions' array.", this);
            return;
        }

        if (!questionsBySubject.ContainsKey(expectedSubject))
            questionsBySubject[expectedSubject] = new List<QuestionData>();

        foreach (QuestionData question in collection.questions)
        {
            if (question == null || string.IsNullOrWhiteSpace(question.id))
            {
                Debug.LogWarning($"QuestionBank: Skipped an invalid entry in {jsonAsset.name}.", this);
                continue;
            }

            if (question.subject != expectedSubject)
            {
                Debug.LogWarning(
                    $"QuestionBank: {question.id} says subject '{question.subject}', expected '{expectedSubject}'.",
                    this);
            }

            questionsBySubject[expectedSubject].Add(question);
            allQuestions.Add(question);
        }
    }

    /// <summary>
    /// Knowledge 0-99 maps to Kindergarten, 100-199 to Grade 1, ... 1200+ to Grade 12.
    /// Change knowledgePerGrade in the Inspector to tune progression speed.
    /// </summary>
    public int GetTargetGrade(int knowledgeAmount)
    {
        int step = Mathf.Max(1, knowledgePerGrade);
        return Mathf.Clamp(knowledgeAmount / step, 0, 12);
    }

    public QuestionData GetQuestionForSubject(QuestionSubject subject, int knowledgeAmount)
    {
        string subjectName = subject.ToString();

        if (!questionsBySubject.TryGetValue(subjectName, out List<QuestionData> subjectQuestions))
        {
            Debug.LogWarning($"QuestionBank: No questions loaded for {subjectName}.", this);
            return null;
        }

        return PickAtTargetGrade(subjectQuestions, knowledgeAmount);
    }

    public QuestionData GetRandomQuestion(int knowledgeAmount)
    {
        return PickAtTargetGrade(allQuestions, knowledgeAmount);
    }

    public QuestionData GetSpecificQuestion(string questionId)
    {
        if (string.IsNullOrWhiteSpace(questionId))
            return null;

        foreach (QuestionData question in allQuestions)
        {
            if (question.id == questionId)
                return question;
        }

        Debug.LogWarning($"QuestionBank: No question with ID '{questionId}' was found.", this);
        return null;
    }

    private QuestionData PickAtTargetGrade(List<QuestionData> pool, int knowledgeAmount)
    {
        if (pool == null || pool.Count == 0)
            return null;

        int targetGrade = GetTargetGrade(knowledgeAmount);

        // Prefer an exact grade match.
        List<QuestionData> candidates = pool.FindAll(q => q.gradeLevel == targetGrade);

        // If a dataset has no exact grade, use the nearest lower grade available.
        if (candidates.Count == 0)
        {
            int fallbackGrade = -1;
            foreach (QuestionData question in pool)
            {
                if (question.gradeLevel <= targetGrade && question.gradeLevel > fallbackGrade)
                    fallbackGrade = question.gradeLevel;
            }

            // If no lower grade exists, use the nearest higher grade.
            if (fallbackGrade < 0)
            {
                int higherGrade = 13;
                foreach (QuestionData question in pool)
                {
                    if (question.gradeLevel > targetGrade && question.gradeLevel < higherGrade)
                        higherGrade = question.gradeLevel;
                }

                if (higherGrade <= 12)
                    fallbackGrade = higherGrade;
            }

            if (fallbackGrade < 0)
                return null;

            candidates = pool.FindAll(q => q.gradeLevel == fallbackGrade);
        }

        if (candidates.Count == 0)
            return null;

        return candidates[Random.Range(0, candidates.Count)];
    }
}

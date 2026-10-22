
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuestionUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button[] answerButtons;
    [SerializeField] private Button continueButton;

    public bool IsOpen =>
        questionPanel != null && questionPanel.activeSelf;

    private Action<bool> answerCallback;
    private bool hasAnswered;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockMode;

    private void Awake()
    {
        if (questionPanel == null)
        {
            Debug.LogError("QuestionUI: Assign Question Panel.", this);
            enabled = false;
            return;
        }

        questionPanel.SetActive(false);

        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(CloseQuestion);
            continueButton.onClick.AddListener(CloseQuestion);
            continueButton.gameObject.SetActive(false);
        }

        if (answerButtons == null || answerButtons.Length != 4)
        {
            Debug.LogError(
                "QuestionUI: Assign exactly four answer buttons.", this);
        }
    }

    public void ShowQuestion(QuestionData data, Action<bool> onAnswered)
    {
        if (!enabled || data == null)
        {
            Debug.LogWarning("QuestionUI: Missing question data.", this);
            return;
        }

        if (questionText == null || feedbackText == null ||
            answerButtons == null || answerButtons.Length != 4 ||
            continueButton == null)
        {
            Debug.LogError("QuestionUI: One or more UI references are missing.", this);
            return;
        }

        if (data.answers == null || data.answers.Length != 4 ||
            data.correctAnswerIndex < 0 ||
            data.correctAnswerIndex >= data.answers.Length)
        {
            Debug.LogError("QuestionUI: Question needs four answers and a valid correct index.", this);
            return;
        }

        answerCallback = onAnswered;
        hasAnswered = false;

        previousCursorVisible = Cursor.visible;
        previousCursorLockMode = Cursor.lockState;

        questionPanel.SetActive(true);
        continueButton.gameObject.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        questionText.text = data.question;
        feedbackText.text = "";

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int answerIndex = i;
            Button button = answerButtons[i];

            if (button == null)
            {
                Debug.LogError("QuestionUI: An answer button is missing.", this);
                continue;
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();

            if (label != null)
                label.text = data.answers[i];

            button.onClick.RemoveAllListeners();
            button.interactable = true;
            button.onClick.AddListener(
                () => SelectAnswer(data, answerIndex));
        }
    }

    private void SelectAnswer(QuestionData data, int answerIndex)
    {
        if (hasAnswered)
            return;

        hasAnswered = true;

        bool correct = answerIndex == data.correctAnswerIndex;

        feedbackText.text = correct
            ? "Correct! Well done."
            : "Not quite. Try again next time.";

        foreach (Button button in answerButtons)
        {
            if (button != null)
                button.interactable = false;
        }

        answerCallback?.Invoke(correct);
        answerCallback = null;

        continueButton.gameObject.SetActive(true);
        continueButton.interactable = true;
    }

    public void CloseQuestion()
    {
        if (questionPanel == null || !questionPanel.activeSelf)
            return;

        questionPanel.SetActive(false);
        answerCallback = null;

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockMode;
    }

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(CloseQuestion);
    }
}

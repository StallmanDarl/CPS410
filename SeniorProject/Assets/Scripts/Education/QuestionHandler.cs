using UnityEngine;
using System;

using UnityEngine.UI;

using TMPro;

public class QuestionHandler : MonoBehaviour
{
    private string currentQuestion;
    private string[] answers = new string[4];
    private int correctAnswer;
    private bool IsQuestionAnswered = true;

    [SerializeField] private GameObject QuestionCanvas, ResultCanvas, PlayerObject;
    [SerializeField] private Button ButtonA, ButtonB, ButtonC, ButtonD;
    [SerializeField] private TMP_Text QuestionText, ResultText;

    //Initializes variables upon start
    //Will update in the future to read questions/answers from the question database or text document
    void Start()
    {
        CloseQuestionUI();
        CloseQuestionResult();
        GetNewQuestion();

        if (ButtonA)
            ButtonA.onClick.AddListener(CheckAnswerA);
        if (ButtonB)
            ButtonB.onClick.AddListener(CheckAnswerB);
        if (ButtonC)
            ButtonC.onClick.AddListener(CheckAnswerC);
        if (ButtonD)
            ButtonD.onClick.AddListener(CheckAnswerD);
    }

    private void InitializeQuestion()
    {
        Debug.Log("Initializing question.");
        QuestionText.text = currentQuestion;

        ButtonA.GetComponentInChildren<TMP_Text>().text = "A. " + answers[0];
        ButtonB.GetComponentInChildren<TMP_Text>().text = "B. " + answers[1];
        ButtonC.GetComponentInChildren<TMP_Text>().text = "C. " + answers[2];
        ButtonD.GetComponentInChildren<TMP_Text>().text = "D. " + answers[3];

    }

    private void GetNewQuestion()
    {
        Debug.Log("Getting new question.");
        if (IsQuestionAnswered)
        {
            correctAnswer = 0;
            currentQuestion = "What is 9 - 4?";
            answers[0] = "5";
            answers[1] = "6";
            answers[2] = "4";
            answers[3] = "3";

            InitializeQuestion();
            IsQuestionAnswered = false;
        }
    }

    public void OpenQuestionUI()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
        QuestionCanvas.SetActive(true);
    }

    public void OpenQuestionResult()
    {
        ResultCanvas.SetActive(true);
        Invoke("CloseQuestionResult", 2f);
    }

    public void CloseQuestionUI()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        QuestionCanvas.SetActive(false);
    }

    public void CloseQuestionResult()
    {
        ResultCanvas.SetActive(false);
    }

    void CheckAnswer(int answer) {
        Debug.Log("Checking answer...");
        if (!IsQuestionAnswered)
        {
            if (answer == correctAnswer)
            {
                PlayerObject.GetComponent<PlayerScore>().UpdateScore(10);
                ResultText.text = "Correct!";
                IsQuestionAnswered = true;
                GetNewQuestion();
                Debug.Log("Player answers correctly.");
            }
            else
            {
                ResultText.text = "Incorrect.";
                Debug.Log("Player answers incorrectly.");
            }

            CloseQuestionUI();
            OpenQuestionResult();
        }

    }

    void CheckAnswerA()
    {
        CheckAnswer(0);
    }

    void CheckAnswerB()
    {
        CheckAnswer(1);
    }

    void CheckAnswerC()
    {
        CheckAnswer(2);
    }

    void CheckAnswerD()
    {
        CheckAnswer(3);
    }

    public void OnTriggerEnter(Collider other) {

        if (other.tag == "Player") {
            OpenQuestionUI();        
        }
    }


    public void OnTriggerExit(Collider other)
    {

        if (other.tag == "Player")
        {
            CloseQuestionUI();
        }
    }

}